using System;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace VintageE
{
    /// <summary>
    /// Dark and Red Matter arrows (1.29.15). A player asked: "we have red matter bows....what with the arrows from
    /// matter". The user picked two things for them: a plain upgrade (more damage than a steel arrow, and they never
    /// break), and that they come back, "a moment after landing they come back to your inventory for a little EMC
    /// each", as matter tools never wear out.
    ///
    /// The items are the game's own kind of arrow (class ItemArrow, code vintagee:arrow-dark / arrow-red: the game's
    /// bow finds arrows by a code that starts "arrow-"), so every bow that shoots the game's arrows shoots them. The
    /// flying arrow is the game's own EntityProjectile too, named by the item's arrowEntityCode. All that is
    /// Vintage-E's is this behaviour on that entity, which hands the arrow back.
    /// </summary>
    public static class MatterArrows
    {
        /// <summary>The behaviour's name in the entity's file.</summary>
        public const string BehaviorCode = "vintageereturningarrow";
        /// <summary>How long an arrow lies still before it comes back.</summary>
        public const float RestSeconds = 1f;
        /// <summary>An arrow that never comes to rest (it fell out of the world, it is carried off by water) comes back after this long anyway.</summary>
        public const float MaxSeconds = 8f;

        public enum Outcome
        {
            /// <summary>Handed back and paid for.</summary>
            Returned,
            /// <summary>The setting MatterArrowsReturn is off.</summary>
            Off,
            /// <summary>Nobody to give it to: not shot by a player, or they have left.</summary>
            NoShooter,
            /// <summary>Not an arrow to pick up: whatever shot it marked it so (an extra arrow that was never in an inventory).</summary>
            NotToPickUp,
            /// <summary>The shooter can't pay for it.</summary>
            CantPay,
            /// <summary>No room in the shooter's inventory.</summary>
            NoRoom
        }

        /// <summary>
        /// Hands one landed arrow back: checks the setting, takes <see cref="VintageEConfig.MatterArrowReturnCost"/>
        /// EMC, gives the arrow. Room is checked before anything is paid, and when the arrow can't be given after all
        /// the EMC goes back. The wallet and the inventory are handed in, so the server test can run it with no player.
        /// </summary>
        public static Outcome TryReturn(VintageEConfig config, bool hasShooter, bool toPickUp, System.Func<bool> hasRoom, System.Func<double, bool> pay, System.Func<bool> give, System.Action<double> refund)
        {
            if (config == null || !config.MatterArrowsReturn) return Outcome.Off;
            if (!hasShooter) return Outcome.NoShooter;
            // Only an arrow that could be picked up comes back. The game's bow marks its arrow so (PreInitialize); a bow
            // of another mod that shoots extra arrows it never took from the inventory marks them not to be, and
            // handing those back would make arrows out of nothing (1.29.16).
            if (!toPickUp) return Outcome.NotToPickUp;
            if (!hasRoom()) return Outcome.NoRoom;
            double cost = Math.Max(0, config.MatterArrowReturnCost);
            if (cost > 0 && !pay(cost)) return Outcome.CantPay;
            if (give()) return Outcome.Returned;
            if (cost > 0) refund(cost);
            return Outcome.NoRoom;
        }

        /// <summary>Whether an arrow that has flown for <paramref name="age"/> seconds and lain still for <paramref name="rested"/> should come back now.</summary>
        public static bool Due(float age, float rested) => rested >= RestSeconds || age >= MaxSeconds;

        /// <summary>The flying arrow an arrow item turns into, found the way the game's bow finds it (ItemBow: arrowEntityCode, else arrow-‹material›).</summary>
        public static EntityProperties FlyingArrowOf(IWorldAccessor world, CollectibleObject arrow)
        {
            if (world == null || arrow == null) return null;
            string material = arrow.Variant?["material"];
            string code = arrow.Attributes?["arrowEntityCode"].AsString(null) ?? "arrow-" + material;
            return world.GetEntityType(new AssetLocation(code));
        }
    }

    /// <summary>
    /// On a flying matter arrow (entities/matterarrow.json, server side): once the arrow has lain still for
    /// <see cref="MatterArrows.RestSeconds"/>, or <see cref="MatterArrows.MaxSeconds"/> after it was shot, it goes back
    /// to whoever shot it, for a little EMC. It tries once. An arrow that can't go back (nobody to give it to, no EMC,
    /// no room, the setting off) stays where it is, to be picked up like any arrow; it never breaks either way.
    /// </summary>
    public class EntityBehaviorReturningArrow : EntityBehavior
    {
        float age, rested;
        bool tried;

        public EntityBehaviorReturningArrow(Entity entity) : base(entity) { }

        public override string PropertyName() => MatterArrows.BehaviorCode;

        /// <summary>What happened when it tried, for the server test; null until it has.</summary>
        public MatterArrows.Outcome? Tried { get; private set; }

        public override void OnGameTick(float deltaTime)
        {
            if (tried || entity?.Api == null || entity.Api.Side != EnumAppSide.Server || !entity.Alive) return;
            age += deltaTime;
            // At rest: stuck in a block (the game marks its arrows "stuck"), lying on something, or simply not moving.
            // (entity.Pos, as the game's own arrow reads it on the server.)
            bool still = entity.Collided || entity.WatchedAttributes.GetBool("stuck") || entity.Pos.Motion.LengthSq() < 1e-6;
            rested = still ? rested + deltaTime : 0;
            if (!MatterArrows.Due(age, rested)) return;
            tried = true;
            try { Tried = GoBack(); }
            catch (Exception e)
            {
                entity.Api.Logger.Warning("Vintage-E: a matter arrow couldn't come back to who shot it ({0}: {1}). It stays where it landed.", e.GetType().Name, e.Message);
            }
        }

        MatterArrows.Outcome GoBack()
        {
            var arrow = entity as EntityProjectile;
            ItemStack stack = arrow?.ProjectileStack;
            IServerPlayer shooter = (arrow?.FiredBy as EntityPlayer)?.Player as IServerPlayer;
            VintageEModSystem mod = VintageEModSystem.Of(entity.Api);
            bool online = shooter != null && stack != null && shooter.ConnectionState == EnumClientState.Playing && shooter.Entity?.Alive == true;
            ItemStack back = stack?.Clone();
            // Shot from a quiver that is kept stocked: the quiver has already made the arrow that replaced this one, so
            // this one goes back into EMC for what it is worth (1.29.17). Otherwise every shot would cost a whole
            // arrow, and the arrows would pile up in the inventory.
            double worth = online && mod?.Emc != null ? mod.Emc.GetValue(back) * back.StackSize : 0;
            bool restocked = worth > 0 && mod?.Quivers?.HoldsFull(shooter, back) == true;
            MatterArrows.Outcome outcome = MatterArrows.TryReturn(mod?.Config, online, arrow?.Collectible == true,
                hasRoom: () => restocked || HasRoomFor(shooter, back),
                pay: cost => EmcWallet.TryPay(shooter, cost),
                give: () =>
                {
                    if (!restocked) return shooter.InventoryManager.TryGiveItemstack(back, true);
                    PlayerEmc.AddEmc(shooter, worth);
                    return true;
                },
                refund: cost => PlayerEmc.AddEmc(shooter, cost));
            if (outcome == MatterArrows.Outcome.Returned)
            {
                // Gone from the world without dropping anything: the arrow is in the shooter's inventory now. (Its
                // own stack is left on it: the game writes that stack out whenever it sends the entity.)
                entity.Die(EnumDespawnReason.PickedUp);
                entity.World.PlaySoundAt(new AssetLocation("game:sounds/player/collect"), shooter.Entity, null, true, 8, 0.6f);
            }
            else if (outcome == MatterArrows.Outcome.CantPay)
            {
                shooter.SendIngameError("vintagee-arrowcost", Lang.GetL(shooter.LanguageCode, "vintagee:arrow-cantpay", EmcFormat.Format(mod.Config.MatterArrowReturnCost)));
            }
            return outcome;
        }

        /// <summary>
        /// Whether <paramref name="stack"/> would fit in the player's hotbar or bags (a quiver included), without
        /// putting it there: an empty slot that takes it, or a stack of the same arrows that isn't full.
        /// </summary>
        static bool HasRoomFor(IServerPlayer player, ItemStack stack)
        {
            if (player?.InventoryManager == null || stack == null) return false;
            var source = new DummySlot(stack);
            foreach (string name in new[] { GlobalConstants.hotBarInvClassName, GlobalConstants.backpackInvClassName })
            {
                IInventory inv = player.InventoryManager.GetOwnInventory(name);
                if (inv == null) continue;
                foreach (ItemSlot slot in inv)
                {
                    if (slot == null || slot is ItemSlotCreative) continue;
                    if (slot.Empty) { if (slot.CanHold(source)) return true; }
                    else if (slot.Itemstack.Collectible == stack.Collectible && slot.Itemstack.StackSize < slot.Itemstack.Collectible.MaxStackSize) return true;
                }
            }
            return false;
        }
    }
}
