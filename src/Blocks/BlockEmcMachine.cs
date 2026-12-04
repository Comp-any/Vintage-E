using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace VintageE
{
    /// <summary>Anything that can take EMC pushed into it (condensers accept power from collectors).</summary>
    public interface IEmcAcceptor
    {
        /// <summary>Offers <paramref name="amount"/> EMC; returns how much was taken.</summary>
        decimal AcceptEmc(decimal amount);
    }

    public interface IEmcInteractable
    {
        bool OnInteract(IPlayer byPlayer, BlockSelection blockSel);
    }

    /// <summary>Block class for collectors and condensers: forwards right-clicks to the block entity.</summary>
    public class BlockEmcMachine : Block
    {
        public override void OnBlockBroken(IWorldAccessor world, Vintagestory.API.MathTools.BlockPos pos, IPlayer byPlayer, float dropQuantityMultiplier = 1)
        {
            // A Klein star inside a collector or relay comes out with it (the block entity drops it too, for the
            // ways a block goes that never come through here: explosions).
            if (world.Side == EnumAppSide.Server && world.BlockAccessor.GetBlockEntity(pos) is IStarHolder holder) holder.Star.Drop(world, pos);
            base.OnBlockBroken(world, pos, byPlayer, dropQuantityMultiplier);
        }

        /// <summary>
        /// The Alchemical Chest turns a lock toward whoever places it (1.29.10); until then it always stood the same
        /// way round. It is the one block of Vintage-E's with a front: every other model looks the same from all four
        /// sides (checked for 1.29.10), so nothing else is turned.
        /// </summary>
        public override bool DoPlaceBlock(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, ItemStack byItemStack)
        {
            bool placed = base.DoPlaceBlock(world, byPlayer, blockSel, byItemStack);
            if (placed && byPlayer?.Entity != null && world.BlockAccessor.GetBlockEntity(blockSel.Position) is BEAlchemicalChest chest)
            {
                double dx = byPlayer.Entity.Pos.X - (blockSel.Position.X + 0.5);
                double dz = byPlayer.Entity.Pos.Z - (blockSel.Position.Z + 0.5);
                chest.SetTurned(BEAlchemicalChest.TurnedFor(dx, dz));
            }
            return placed;
        }

        /// <summary>A turned chest's selection box is turned with it (the New look's is a little narrower one way).</summary>
        public override Vintagestory.API.MathTools.Cuboidf[] GetSelectionBoxes(IBlockAccessor blockAccessor, Vintagestory.API.MathTools.BlockPos pos)
        {
            Vintagestory.API.MathTools.Cuboidf[] boxes = base.GetSelectionBoxes(blockAccessor, pos);
            if (boxes == null || boxes.Length == 0 || !(blockAccessor.GetBlockEntity(pos) is BEAlchemicalChest chest) || !chest.Turned) return boxes;
            return TurnedBoxes(boxes);
        }

        /// <summary>Boxes a quarter round about the block's middle.</summary>
        public static Vintagestory.API.MathTools.Cuboidf[] TurnedBoxes(Vintagestory.API.MathTools.Cuboidf[] boxes)
        {
            var turned = new Vintagestory.API.MathTools.Cuboidf[boxes.Length];
            var middle = new Vintagestory.API.MathTools.Vec3d(0.5, 0.5, 0.5);
            for (int i = 0; i < boxes.Length; i++) turned[i] = boxes[i].RotatedCopy(0, 90, 0, middle);
            return turned;
        }

        public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
        {
            // The Matter Upgrader works on the machine itself (1.29.2): the click goes to the item, not the machine's own use.
            if (byPlayer?.InventoryManager?.ActiveHotbarSlot?.Itemstack?.Collectible is ItemMatterUpgrader && ItemMatterUpgrader.Upgradable(this)) return false;
            if (world.BlockAccessor.GetBlockEntity(blockSel.Position) is IEmcInteractable machine)
            {
                return machine.OnInteract(byPlayer, blockSel);
            }
            return base.OnBlockInteractStart(world, byPlayer, blockSel);
        }

        public override void GetHeldItemInfo(ItemSlot inSlot, System.Text.StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
        {
            base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
            bool machine = Attributes?["emcPerSecond"].Exists == true || Attributes?["itemsPerSecond"].Exists == true || Attributes?["transferPerSecond"].Exists == true;
            if (machine) VintageEModSystem.AppendServerScaling(world, dsc, costs: false, machine: true);
        }

        public override WorldInteraction[] GetPlacedBlockInteractionHelp(IWorldAccessor world, BlockSelection selection, IPlayer forPlayer)
        {
            var help = new System.Collections.Generic.List<WorldInteraction>(base.GetPlacedBlockInteractionHelp(world, selection, forPlayer) ?? System.Array.Empty<WorldInteraction>());
            string code = Attributes?["interactionHelp"].AsString(null);
            if (code != null) help.Add(new WorldInteraction { ActionLangCode = code, MouseButton = EnumMouseButton.Right });
            string sneakCode = Attributes?["sneakInteractionHelp"].AsString(null);
            if (sneakCode != null)
            {
                help.Add(new WorldInteraction { ActionLangCode = sneakCode, HotKeyCode = "sneak", MouseButton = EnumMouseButton.Right });
            }
            // Turned with the game's wrench (the Alchemical Chest, 1.29.10): a left-click, since a right-click opens it.
            string turnCode = Attributes?["turnInteractionHelp"].AsString(null);
            if (turnCode != null) help.Add(new WorldInteraction { ActionLangCode = turnCode, MouseButton = EnumMouseButton.Left, Itemstacks = WrenchStacks(world) });
            // Lit like the game's bombs: hold right-click with a torch or firestarter.
            string igniteCode = Attributes?["igniteInteractionHelp"].AsString(null);
            if (igniteCode != null && !(world.BlockAccessor.GetBlockEntity(selection.Position) is BENovaExplosive nova && nova.IsLit))
            {
                help.Add(new WorldInteraction { ActionLangCode = igniteCode, MouseButton = EnumMouseButton.Right, Itemstacks = IgniteStacks(world) });
            }
            return help.ToArray();
        }

        /// <summary>The game's wrenches, for the help line.</summary>
        ItemStack[] WrenchStacks(IWorldAccessor world) => Vintagestory.API.Util.ObjectCacheUtil.GetOrCreate(api, "vintageeWrenchStacks", () =>
            System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(
                System.Linq.Enumerable.Where(world.Items, i => i?.Code != null && i.GetType().Name == "ItemWrench"),
                i => new ItemStack(i))));

        /// <summary>Everything that lights things: blocks with the game's CanIgnite behaviour (torches) and its firestarters.</summary>
        ItemStack[] IgniteStacks(IWorldAccessor world) => Vintagestory.API.Util.ObjectCacheUtil.GetOrCreate(api, "vintageeIgniteStacks", () =>
            System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(
                System.Linq.Enumerable.Where(world.Collectibles, c => c?.Code != null &&
                    ((c is Block b && b.BlockBehaviors != null && System.Array.Exists(b.BlockBehaviors, bh => bh.GetType().Name == "BlockBehaviorCanIgnite"))
                     || c.GetType().Name == "ItemFirestarter")),
                c => new ItemStack(c))));
    }
}
