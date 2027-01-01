using System;
using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace VintageE
{
    /// <summary>
    /// Dark and Red Matter arrows. The server test has no player to shoot one, so it checks what a shot goes
    /// through: the items as the game's bow reads them, the flying arrow found the way the bow finds it, and the
    /// coming back with a stand-in for the shooter's wallet and inventory, plus a real flying arrow with nobody behind it.
    /// </summary>
    public sealed class MatterArrowTests : VeTest
    {
        MatterArrowTests(Ctx c) : base(c) { }

        Item dark => c.Item("vintagee:arrow-dark");
        Item red => c.Item("vintagee:arrow-red");
        Item steel => c.Item("game:arrow-steel");

        [QuickTest]
        static void MatterArrowsAreBowArrows(Ctx c) => new MatterArrowTests(c).CheckMatterArrowsAreBowArrows();

        void CheckMatterArrowsAreBowArrows()
        {
            if (dark == null || red == null) { Check(false, "the Dark and Red Matter arrows exist"); return; }
            // As the game's bow reads an arrow: found by a code starting "arrow-", its damage added, its chance to break.
            float Damage(Item i) => i?.Attributes?["damage"].AsFloat(0) ?? 0;
            float Breaks(Item i) => i?.Attributes?["breakChanceOnImpact"].AsFloat(0.5f) ?? 0.5f;
            bool InTab(Item i) => i.CreativeInventoryTabs != null && i.CreativeInventoryTabs.Contains("vintagee");
            bool items = dark is ItemArrow && red is ItemArrow && dark.Code.PathStartsWith("arrow-") && red.Code.PathStartsWith("arrow-")
                && Damage(dark) == 3.5f && Damage(red) == 4.5f && Breaks(dark) == 0 && Breaks(red) == 0
                && dark.MaxStackSize == 64 && red.MaxStackSize == 64 && InTab(dark) && InTab(red)
                && (steel == null || (Damage(steel) < Damage(dark) && dark.StorageFlags == steel.StorageFlags && dark.MaxStackSize == steel.MaxStackSize));
            Check(items, $"they are the game's kind of arrow, found by its bow, in Vintage-E's creative tab: +{Damage(dark)} and +{Damage(red)} damage (steel: +{Damage(steel)}), "
                + $"break chance {Breaks(dark):0.##} and {Breaks(red):0.##} (steel: {Breaks(steel):0.##}), stored like the game's arrows");
        }

        [QuickTest]
        static void MatterArrowsFly(Ctx c) => new MatterArrowTests(c).CheckMatterArrowsFly();

        void CheckMatterArrowsFly()
        {
            if (dark == null || red == null) { Check(false, "the Dark and Red Matter arrows exist"); return; }
            // The flying arrow, found the way the bow finds it.
            EntityProperties flyDark = MatterArrows.FlyingArrowOf(sapi.World, dark), flyRed = MatterArrows.FlyingArrowOf(sapi.World, red);
            bool Comes(EntityProperties p) => p?.Server?.BehaviorsAsJsonObj != null && p.Server.BehaviorsAsJsonObj.Any(b => b?["code"].AsString(null) == MatterArrows.BehaviorCode);
            bool flying = flyDark?.Code?.ToString() == "vintagee:matterarrow-dark" && flyRed?.Code?.ToString() == "vintagee:matterarrow-red"
                && flyDark.Class == "EntityProjectile" && flyRed.Class == "EntityProjectile" && Comes(flyDark) && Comes(flyRed)
                && (steel == null || MatterArrows.FlyingArrowOf(sapi.World, steel)?.Code?.ToString() == "game:arrow-steel");
            Check(flying, $"shot, each becomes its own flying arrow, the game's projectile with the coming back on it ({flyDark?.Code?.ToString() ?? "none"}, {flyRed?.Code?.ToString() ?? "none"})");
        }

        [QuickTest]
        static void MatterArrowsWorth(Ctx c) => new MatterArrowTests(c).CheckMatterArrowsWorth();

        void CheckMatterArrowsWorth()
        {
            if (dark == null || red == null) { Check(false, "the Dark and Red Matter arrows exist"); return; }
            // Worth what they are made of: eight from one dark matter, a stick and a feather; eight red from those and one red matter.
            double V(string code) => mod.Emc.GetValue(new ItemStack(sapi.World.GetItem(new AssetLocation(code))));
            double vDark = mod.Emc.GetValue(new ItemStack(dark)), vRed = mod.Emc.GetValue(new ItemStack(red));
            double wantDark = (V("vintagee:matter-dark") + V("game:stick") + V("game:feather")) / 8, wantRed = (V("vintagee:matter-red") + 8 * wantDark) / 8;
            bool Made(Item i) => sapi.World.GridRecipes.Any(r => r.Output?.Code?.ToString() == i.Code.ToString() && r.ResolvedIngredients != null && r.Output.StackSize == 8);
            Check(Made(dark) && Made(red) && Math.Abs(vDark - wantDark) < 0.01 && Math.Abs(vRed - wantRed) < 0.01,
                $"each recipe makes eight, and an arrow is worth an eighth of what went in ({vDark:0.##} EMC, expected {wantDark:0.##}; {vRed:0.##}, expected {wantRed:0.##})");
        }

        [QuickTest]
        static void MatterArrowsReturnForEmc(Ctx c) => new MatterArrowTests(c).CheckMatterArrowsReturnForEmc();

        void CheckMatterArrowsReturnForEmc()
        {
            // Coming back, with a stand-in wallet and inventory.
            VintageEConfig cfg = mod.Config;
            bool onBefore = cfg.MatterArrowsReturn;
            double costBefore = cfg.MatterArrowReturnCost;
            try
            {
                cfg.MatterArrowsReturn = true;
                cfg.MatterArrowReturnCost = 8;
                double paid = 0, refunded = 0;
                int given = 0;
                bool room = true, rich = true, fits = true;
                MatterArrows.Outcome Try(bool shooter = true, bool toPickUp = true) => MatterArrows.TryReturn(cfg, shooter, toPickUp, () => room, c => { if (!rich) return false; paid += c; return true; },
                    () => { if (!fits) return false; given++; return true; }, c => refunded += c);

                bool back = Try() == MatterArrows.Outcome.Returned && paid == 8 && given == 1 && refunded == 0;
                bool nobody = Try(shooter: false) == MatterArrows.Outcome.NoShooter && paid == 8 && given == 1;
                // 1.29.16: an arrow marked not to be picked up (another mod's extra arrow) never comes back.
                bool extra = Try(toPickUp: false) == MatterArrows.Outcome.NotToPickUp && paid == 8 && given == 1;
                room = false;
                bool full = Try() == MatterArrows.Outcome.NoRoom && paid == 8 && given == 1;
                room = true;
                rich = false;
                bool poor = Try() == MatterArrows.Outcome.CantPay && paid == 8 && given == 1;
                rich = true;
                fits = false;
                bool givenBack = Try() == MatterArrows.Outcome.NoRoom && paid == 16 && refunded == 8 && given == 1;
                fits = true;
                cfg.MatterArrowsReturn = false;
                bool off = Try() == MatterArrows.Outcome.Off && paid == 16 && given == 1;
                cfg.MatterArrowsReturn = true;
                cfg.MatterArrowReturnCost = 0;
                rich = false;
                bool free = Try() == MatterArrows.Outcome.Returned && paid == 16 && given == 2;
                rich = true;
                cfg.MatterArrowReturnCost = 8;
                Check(extra, "an arrow that isn't one to pick up (an extra arrow another mod's bow made out of nothing) doesn't come back, and nothing is paid");
                Check(back && nobody && full && poor && givenBack && off && free,
                    "a landed arrow goes back to its shooter for MatterArrowReturnCost EMC; with nobody to give it to, no room, too little EMC or the setting off it stays and nothing is paid; "
                    + "EMC taken for an arrow that couldn't be given is handed back; a cost of 0 is free"
                    + (back && nobody && full && poor && givenBack && off && free ? "" : $" (back {back}, nobody {nobody}, full {full}, poor {poor}, refund {givenBack}, off {off}, free {free})"));
            }
            finally
            {
                cfg.MatterArrowsReturn = onBefore;
                cfg.MatterArrowReturnCost = costBefore;
            }
        }

        [QuickTest]
        static void MatterArrowsReturnTiming(Ctx c) => new MatterArrowTests(c).CheckMatterArrowsReturnTiming();

        void CheckMatterArrowsReturnTiming()
        {
            bool timing = !MatterArrows.Due(0.5f, 0.5f) && MatterArrows.Due(1.2f, MatterArrows.RestSeconds) && !MatterArrows.Due(MatterArrows.MaxSeconds - 0.1f, 0) && MatterArrows.Due(MatterArrows.MaxSeconds, 0);
            Check(timing, $"it comes back {MatterArrows.RestSeconds:0.#} s after it comes to rest, or {MatterArrows.MaxSeconds:0.#} s after the shot if it never does");
        }

        [LiveTest("MatterArrowTests: a flying matter arrow with nobody behind it stays")]
        static void MatterArrowStays(Ctx c, BlockPos at) => new MatterArrowTests(c).CheckMatterArrowStays(at);

        void CheckMatterArrowStays(BlockPos at)
        {
            if (dark == null || red == null) { Check(false, "the Dark and Red Matter arrows exist"); return; }
            EntityProperties flyDark = MatterArrows.FlyingArrowOf(sapi.World, dark);
            VintageEConfig cfg = mod.Config;
            bool onBefore = cfg.MatterArrowsReturn;
            double costBefore = cfg.MatterArrowReturnCost;
            Entity live = null;
            try
            {
                cfg.MatterArrowsReturn = true;
                cfg.MatterArrowReturnCost = 8;
                // A real flying arrow with nobody behind it: the behaviour is on it, tries once when it is due, and the
                // arrow stays in the world, still an arrow to pick up.
                live = sapi.World.ClassRegistry.CreateEntity(flyDark);
                if (live is EntityProjectile arrow)
                {
                    arrow.ProjectileStack = new ItemStack(dark);
                    arrow.DropOnImpactChance = 1;
                    arrow.ServerPos.SetPos(at.ToVec3d().Add(0.5, 0, 0.5));
                    arrow.Pos.SetFrom(arrow.ServerPos);
                    sapi.World.SpawnEntity(arrow);
                    var behaviour = arrow.GetBehavior<EntityBehaviorReturningArrow>();
                    bool early = behaviour != null && behaviour.Tried == null;
                    behaviour?.OnGameTick(MatterArrows.MaxSeconds + 1);
                    Check(early && behaviour.Tried == MatterArrows.Outcome.NoShooter && arrow.Alive && arrow.ProjectileStack?.Collectible == dark,
                        $"a flying matter arrow has the behaviour, and with nobody to go back to it stays in the world as an arrow ({(behaviour == null ? "no behaviour" : behaviour.Tried?.ToString() ?? "not tried")})");
                }
                else Check(false, "a flying matter arrow could be made (" + (live?.GetType().Name ?? "nothing") + ")");
            }
            finally
            {
                cfg.MatterArrowsReturn = onBefore;
                cfg.MatterArrowReturnCost = costBefore;
                try { live?.Die(EnumDespawnReason.Removed); } catch (Exception) { }
            }
        }

        [QuickTest]
        static void MatterArrowTexts(Ctx c) => new MatterArrowTests(c).CheckMatterArrowTexts();

        void CheckMatterArrowTexts()
        {
            bool texts = new[] { "item-arrow-dark", "item-arrow-red", "itemdesc-arrow-dark", "itemdesc-arrow-red", "arrow-cantpay" }.All(k => Lang.HasTranslation("vintagee:" + k, false, false));
            Check(texts, "the arrows have their names, descriptions and the notice for too little EMC");
        }
    }
}
