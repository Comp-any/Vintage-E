using System;
using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace VintageE
{
    /// <summary>
    /// The ProjectE parity batch: rings and amulets, gadgets, tool actions, collector fuel, relay burning, pedestals. What can
    /// run without a player in the world is run for real. The shots that change the weather are in WeatherTests.
    /// </summary>
    public sealed class ParityTests : VeTest
    {
        ParityTests(Ctx c) : base(c) { }

        const int AntimatterBurn = BEAntimatterRelay.BurnPerSecond;

        [QuickTest]
        static void EvertideAmuletHoldsWater(Ctx c) => new ParityTests(c).CheckEvertideAmuletHoldsWater();

        void CheckEvertideAmuletHoldsWater()
        {
            // --- Evertide Amulet: an endless water container.
            Item amulet = sapi.World.GetItem(new AssetLocation("vintagee:trinket-evertideamulet"));
            if (amulet is ItemEvertideAmulet ev)
            {
                var stack = new ItemStack(amulet);
                ItemStack water = ev.GetContent(stack);
                ItemStack taken = ev.TryTakeContent(stack, 250);
                Check(ev.AllowHeldLiquidTransfer && water?.Collectible?.Code?.Path == "waterportion" && water.StackSize == 1000 && taken?.StackSize == 250 && ev.GetCurrentLitres(stack) == 10,
                    $"the Evertide Amulet holds 10 L of water that never runs out ({water?.Collectible?.Code} x{water?.StackSize}, took {taken?.StackSize})");
            }
            else Check(false, $"the Evertide Amulet is ItemEvertideAmulet ({amulet?.GetType().Name})");
            Check(sapi.World.GetItem(new AssetLocation("vintagee:trinket-volcaniteamulet"))?.GetType() == typeof(ItemEmcTrinket), "the Volcanite Amulet stays a plain trinket (no lava portion to hold)");
        }

        [LiveTest("ParityTests: the Evertide Amulet fills a barrel")]
        static void EvertideAmuletFillsBarrel(Ctx c, BlockPos at) => new ParityTests(c).CheckEvertideAmuletFillsBarrel(at);

        void CheckEvertideAmuletFillsBarrel(BlockPos at)
        {
            IBlockAccessor ba = sapi.World.BlockAccessor;
            Item amulet = sapi.World.GetItem(new AssetLocation("vintagee:trinket-evertideamulet"));
            if (!(amulet is ItemEvertideAmulet ev)) { Check(false, $"the Evertide Amulet is ItemEvertideAmulet ({amulet?.GetType().Name})"); return; }
            var stack = new ItemStack(amulet);
            BlockPos bp = Pad(at, 2, 3);
            Block barrel = sapi.World.GetBlock(new AssetLocation("game:barrel"));
            if (barrel is BlockLiquidContainerBase lc)
            {
                c.Set(barrel, bp);
                int moved = lc.TryPutLiquid(bp, ev.GetContent(stack), ev.CapacityLitres);
                Check(moved > 0 && Math.Abs(lc.GetCurrentLitres(bp) - 10) < 0.01, $"the Evertide Amulet fills a barrel with a bucket of water ({moved} portions, {lc.GetCurrentLitres(bp):0.##} L)");
            }
            else Check(false, $"game:barrel is a liquid container ({barrel?.GetType().Name})");
        }

        [QuickTest]
        static void ArcanaShotsTakeTurns(Ctx c) => new ParityTests(c).CheckArcanaShotsTakeTurns();

        void CheckArcanaShotsTakeTurns()
        {
            // --- Ring of Arcana: its shots take turns.
            Item arcana = sapi.World.GetItem(new AssetLocation("vintagee:trinket-ringofarcana"));
            if (arcana != null)
            {
                var ring = new ItemStack(arcana);
                int first = ItemEmcTrinket.NextArcanaShot(ring);
                ring.Attributes.SetInt(ItemEmcTrinket.ArcanaOffKey, 1); // Zero off
                int noZero = ItemEmcTrinket.NextArcanaShot(ring);
                ring.Attributes.SetInt(ItemEmcTrinket.ArcanaOffKey, 1 | 2 | 8); // only Harvest on: no shot
                int none = ItemEmcTrinket.NextArcanaShot(ring);
                Check(first == 0 && noZero == 1 && none == -1, $"the Ring of Arcana's shots follow its switched-on effects (all: {first}, no Zero: {noZero}, only Harvest: {none})");
            }
            Check(sapi.World.GetEntityType(new AssetLocation("vintagee:projectile-snow")) != null, "the Ring of Arcana's snowball has its entity");
        }

        [LiveTest("ParityTests: lighting a log, putting it out, and the Ring of Arcana's fire wall", Big = true)]
        static void FirestarterAndFireWall(Ctx c, BlockPos at) => new ParityTests(c).CheckFirestarterAndFireWall(at);

        void CheckFirestarterAndFireWall(BlockPos at)
        {
            IBlockAccessor ba = sapi.World.BlockAccessor;
            BlockPos fp = Pad(at.DownCopy(20), 3, 4); // the fire wall reaches 30 blocks across and 5 up and down: below where other tests with a big place build
            Block log = sapi.World.GetBlock(new AssetLocation("game:log-placed-oak-ud"));
            if (log != null)
            {
                c.Set(log, fp);
                bool lit = FireUtil.TryLight(sapi.World, new BlockSelection { Position = fp.Copy(), Face = BlockFacing.UP, HitPosition = new Vec3d(0.5, 1, 0.5) }, null, null, _ => true);
                Block above = ba.GetBlock(fp.UpCopy());
                Check(lit && above?.Code?.Path == "fire", $"lighting a log like a firestarter puts the game's fire on it ({lit}, {above?.Code})");
                int out1 = FireUtil.PutOut(sapi.World, fp.AddCopy(-1, 0, -1), fp.AddCopy(1, 2, 1), _ => true);
                Check(out1 == 1 && ba.GetBlock(fp.UpCopy()).Id == 0, $"an Ignition Ring that is off puts the fire out ({out1})");
                // The fire wall, around a spot 2 blocks from the log: it catches.
                int wall = mod.Trinkets?.FireWallAt(fp.ToVec3d().Add(2.5, 0.5, 0.5), true, null, null) ?? 0;
                Check(wall >= 1 && ba.GetBlock(fp.UpCopy())?.Code?.Path == "fire", $"the Ring of Arcana's fire wall sets burnable blocks in it alight ({wall}, {ba.GetBlock(fp.UpCopy())?.Code})");
                FireUtil.PutOut(sapi.World, fp.AddCopy(-1, 0, -1), fp.AddCopy(1, 2, 1), _ => true);
                ba.SetBlock(0, fp);
            }
            else Check(false, "game:log-placed-oak-ud exists");
        }

        [QuickTest]
        static void StoneShapes(Ctx c) => new ParityTests(c).CheckStoneShapes();

        void CheckStoneShapes()
        {
            BlockPos c = new BlockPos(0, 100, 0);
            int cube = ItemPhilosophersStone.Positions(c, BlockFacing.UP, 0, 2, BlockFacing.NORTH).Count();
            int panel = ItemPhilosophersStone.Positions(c, BlockFacing.UP, 1, 4, BlockFacing.NORTH).Count();
            var line = ItemPhilosophersStone.Positions(c, BlockFacing.UP, 2, 3, BlockFacing.EAST).ToList();
            Check(cube == 125 && panel == 81 && line.Count == 7 && line.All(p => p.Y == 100 && p.Z == 0),
                $"Philosopher's Stone shapes: a 5-wide cube is 125 blocks ({cube}), a 9-wide panel 81 ({panel}), a 7-long line runs where you face ({line.Count})");
        }

        [LiveTest("ParityTests: the Philosopher's Stone transmutes a cube of granite")]
        static void StoneTransmutesCube(Ctx c, BlockPos at) => new ParityTests(c).CheckStoneTransmutesCube(at);

        void CheckStoneTransmutesCube(BlockPos at)
        {
            IBlockAccessor ba = sapi.World.BlockAccessor;
            BlockPos sp = Pad(at, 3, 4);
            Block granite = sapi.World.GetBlock(new AssetLocation("game:rock-granite"));
            Block target = mod.WorldTransmutation?.GetTarget(granite, false);
            if (granite != null && target != null)
            {
                BlockPos mid = sp.AddCopy(1, 1, 1);
                foreach (BlockPos p in ItemPhilosophersStone.Positions(mid, BlockFacing.UP, 0, 1, BlockFacing.NORTH)) c.Set(granite, p);
                int changed = ItemPhilosophersStone.Transmute(sapi.World, mod, null, new BlockSelection { Position = mid, Face = BlockFacing.UP }, false, 0, 1, BlockFacing.NORTH);
                int nowTarget = ItemPhilosophersStone.Positions(mid, BlockFacing.UP, 0, 1, BlockFacing.NORTH).Count(p => ba.GetBlock(p).Id == target.Id);
                Check(changed == 27 && nowTarget == 27, $"the Philosopher's Stone transmutes a 3x3x3 cube of granite ({changed} changed into {target.Code})");
                foreach (BlockPos p in ItemPhilosophersStone.Positions(mid, BlockFacing.UP, 0, 1, BlockFacing.NORTH)) ba.SetBlock(0, p);
            }
            else Check(false, $"granite has a transmutation ({target?.Code})");
        }

        [QuickTest]
        static void GadgetModes(Ctx c) => new ParityTests(c).CheckGadgetModes();

        void CheckGadgetModes()
        {
            // --- Gadgets: lens radius, divining depths, the eye's and smite's modes.
            Check(ItemEmcGadget.LensRadius.SequenceEqual(new float[] { 4, 8, 12, 16 }), "the Hyperkinetic Lens explodes radius 4/8/12/16, as ProjectE's");
            var rod = new ItemStack(sapi.World.GetItem(new AssetLocation("vintagee:gadget-diviningrodhigh")));
            int deep = ItemEmcGadget.DiviningDepth("diviningrodhigh", rod);
            rod.Attributes.SetInt(ItemEmcTrinket.ModeKey, 0);
            int shallow = ItemEmcGadget.DiviningDepth("diviningrodhigh", rod);
            Check(deep == 128 && shallow == 16 && ItemEmcGadget.DiviningDepths("diviningrodmedium").SequenceEqual(new[] { 16, 32 }),
                $"the better divining rods can look less deep ({deep} by default, {shallow} picked)");
            var groups = new ModeGroups(ItemEmcGadget.EyeModes.Length, ItemEmcGadget.EyeMaxRadius + 1);
            var eye = new ItemStack(sapi.World.GetItem(new AssetLocation("vintagee:gadget-mercurialeye")));
            Check(ItemEmcGadget.EyeMode(eye) == ItemEmcGadget.EyeTransmutation && groups.Split(5) == (1, 0) && groups.Split(4) == (0, 4) && groups.Split(10) == (-1, -1),
                "the Mercurial Eye starts in transmutation (as before) and its tool modes are its five modes, then its five sizes");
            var smite = new DummySlot(new ItemStack(sapi.World.GetItem(new AssetLocation("vintagee:gadget-archangelssmite"))));
            smite.Itemstack.Collectible.SetToolMode(smite, null, null, 1);
            bool on = ItemEmcTrinket.IsActive(smite.Itemstack);
            smite.Itemstack.Collectible.SetToolMode(smite, null, null, 0);
            Check(on && !ItemEmcTrinket.IsActive(smite.Itemstack), "Archangel's Smite switches on and off in its tool modes");
        }

        [QuickTest]
        static void ChargeAndFunctionKeys(Ctx c) => new ParityTests(c).CheckChargeAndFunctionKeys();

        void CheckChargeAndFunctionKeys()
        {
            // --- Charge key: lenses, stone, eye and matter tools step their charge.
            var lens = new DummySlot(new ItemStack(sapi.World.GetItem(new AssetLocation("vintagee:gadget-hyperkineticlens"))));
            var stone = new DummySlot(new ItemStack(sapi.World.GetItem(new AssetLocation("vintagee:philosophersstone"))));
            Item pick = sapi.World.GetItem(new AssetLocation("vintagee:mattertool-red-pickaxe"));
            var pickSlot = new DummySlot(new ItemStack(pick));
            var lensC = lens.Itemstack?.Collectible as IChargeableItem;
            var stoneC = stone.Itemstack?.Collectible as IChargeableItem;
            var pickC = pick?.CollectibleBehaviors.OfType<IChargeableItem>().FirstOrDefault();
            lensC?.SetCharge(lens, 9);
            stoneC?.SetCharge(stone, 3);
            pickC?.SetCharge(pickSlot, 2);
            Check(lensC?.GetCharge(lens) == 3 && stoneC?.GetCharge(stone) == 3 && stoneC?.MaxCharge(stone) == 4 && pickC?.GetCharge(pickSlot) == 2 && pickC?.MaxCharge(pickSlot) == 2,
                $"the charge key's items keep their charge in range (lens {lensC?.GetCharge(lens)}, stone {stoneC?.GetCharge(stone)}/{stoneC?.MaxCharge(stone)}, red pickaxe {pickC?.GetCharge(pickSlot)}/{pickC?.MaxCharge(pickSlot)})");
            Check(sapi.World.GetItem(new AssetLocation("vintagee:philosophersstone")) is IExtraFunctionItem
                && sapi.World.GetItem(new AssetLocation("vintagee:mattertool-dark-sword"))?.CollectibleBehaviors.OfType<IExtraFunctionItem>().Any() == true
                && sapi.World.GetItem(new AssetLocation("vintagee:trinket-ringofarcana")) is IExtraFunctionItem, "the extra-function key reaches the stone, the swords and the rings");
        }

        [LiveTest("ParityTests: the matter pickaxe mines a whole vein")]
        static void PickaxeMinesVein(Ctx c, BlockPos at) => new ParityTests(c).CheckPickaxeMinesVein(at);

        void CheckPickaxeMinesVein(BlockPos at)
        {
            IBlockAccessor ba = sapi.World.BlockAccessor;
            Item pick = sapi.World.GetItem(new AssetLocation("vintagee:mattertool-dark-pickaxe"));
            Block ore = sapi.World.GetBlock(new AssetLocation("game:ore-medium-nativecopper-granite"));
            Block granite = sapi.World.GetBlock(new AssetLocation("game:rock-granite"));
            BlockPos vp = Pad(at, 5, 5);
            if (pick != null && ore != null && granite != null)
            {
                // Five ore blocks joined corner to corner, one apart from them, in granite.
                BlockPos o = vp.AddCopy(1, 1, 1);
                var vein = new[] { o, o.AddCopy(1, 0, 0), o.AddCopy(1, 1, 0), o.AddCopy(2, 2, 1), o.AddCopy(2, 2, 2) };
                BlockPos apart = o.AddCopy(0, 3, 3);
                foreach (BlockPos p in vein) c.Set(ore, p);
                c.Set(ore, apart);
                int mined = AreaTools.VeinMine(sapi.World, null, pick, o, BlockFacing.UP, 0);
                Check(mined == 5 && vein.All(p => ba.GetBlock(p).Id == 0) && ba.GetBlock(apart).Id == ore.Id,
                    $"the matter pickaxe mines a whole ore vein and nothing apart from it ({mined} of 5)");
                ba.SetBlock(0, apart);
            }
            else Check(false, "dark pickaxe, native copper ore and granite exist");
        }

        [LiveTest("ParityTests: the matter shovel digs a flat square")]
        static void ShovelDigsFlat(Ctx c, BlockPos at) => new ParityTests(c).CheckShovelDigsFlat(at);

        void CheckShovelDigsFlat(BlockPos at)
        {
            Item shovel = sapi.World.GetItem(new AssetLocation("vintagee:mattertool-dark-shovel"));
            Block soil = sapi.World.GetBlock(new AssetLocation("game:soil-medium-none"));
            if (shovel != null && soil != null)
            {
                BlockPos d = Pad(at, 5, 5).AddCopy(2, 0, 2);
                foreach (BlockPos p in AreaToolModes.Plane(d, BlockFacing.UP, 1)) c.Set(soil, p);
                int dug0 = AreaTools.DigFlat(sapi.World, null, shovel, d, 0);
                int dug = AreaTools.DigFlat(sapi.World, null, shovel, d, 1);
                Check(dug0 == 0 && dug == 9, $"the matter shovel digs a flat 3x3 (none at 1x1, as ProjectE's at charge 0): {dug0}, {dug}");
            }
            else Check(false, "dark shovel and soil exist");
        }

        [LiveTest("ParityTests: the matter axe clears the logs around", Big = true)]
        static void AxeClearsLogs(Ctx c, BlockPos at) => new ParityTests(c).CheckAxeClearsLogs(at);

        void CheckAxeClearsLogs(BlockPos at)
        {
            IBlockAccessor ba = sapi.World.BlockAccessor;
            Block log = sapi.World.GetBlock(new AssetLocation("game:log-placed-oak-ud"));
            BlockPos lp = Pad(at, 5, 4); // a big place: logs up to 10 blocks off would be cleared too, and those are other tests'
            if (log != null)
            {
                var logs = new[] { lp.AddCopy(1, 0, 1), lp.AddCopy(1, 1, 1), lp.AddCopy(3, 0, 3), lp.AddCopy(4, 2, 0) };
                foreach (BlockPos p in logs) c.Set(log, p);
                Entity marker = sapi.World.SpawnItemEntity(new ItemStack(sapi.World.GetItem(new AssetLocation("game:stick"))), lp.ToVec3d().Add(2.5, 0.2, 2.5));
                int none = AreaTools.ClearAround(sapi.World, null, marker, AreaTools.IsLog, 0);
                int cleared = AreaTools.ClearAround(sapi.World, null, marker, AreaTools.IsLog, 1);
                Check(none == 0 && cleared == 4 && logs.All(p => ba.GetBlock(p).Id == 0), $"the matter axe clears the logs around (none at 1x1): {none}, {cleared} of 4");
            }
        }

        [QuickTest]
        static void OresAndLeavesKnown(Ctx c) => new ParityTests(c).CheckOresAndLeavesKnown();

        void CheckOresAndLeavesKnown()
        {
            Block ore = sapi.World.GetBlock(new AssetLocation("game:ore-medium-nativecopper-granite"));
            Check(AreaTools.IsOre(ore) && AreaTools.IsShovelVein(sapi.World.GetBlock(new AssetLocation("game:gravel-granite"))) && AreaTools.IsLeaves(sapi.World.GetBlock(new AssetLocation("game:leaves-placed-oak"))),
                "ores, gravel and leaves are recognised for the tool actions");
        }

        [QuickTest]
        static void ShearableCreaturesSetting(Ctx c) => new ParityTests(c).CheckShearableCreaturesSetting();

        void CheckShearableCreaturesSetting()
        {
            // --- Shears: the creature list.
            if (mod.Trinkets != null)
            {
                var before = mod.Config.ShearableCreatures;
                string drop, none;
                ItemStack parsed;
                try
                {
                    mod.Config.ShearableCreatures = new Dictionary<string, string> { ["game:chicken-*"] = "game:feather*2" };
                    drop = mod.Trinkets.ShearDropFor(new AssetLocation("game:chicken-rooster"));
                    parsed = drop == null ? null : mod.Trinkets.ParseDrop(drop);
                    none = mod.Trinkets.ShearDropFor(new AssetLocation("game:wolf-male"));
                }
                finally { mod.Config.ShearableCreatures = before; }
                Check(parsed?.StackSize == 2 && none == null, $"ShearableCreatures names what shearing a creature gives ({drop} -> {parsed?.Collectible?.Code} x{parsed?.StackSize})");
            }
        }

        [LiveTest("ParityTests: the shears see what another mod made shearable")]
        static void ShearsSeeModdedCreatures(Ctx c, BlockPos at) => new ParityTests(c).CheckShearsSeeModdedCreatures(at);

        void CheckShearsSeeModdedCreatures(BlockPos at)
        {
            // Creatures a mod made shearable (ShearLib): named, so a run with such mods shows what the shears will meet.
            var shearable = sapi.World.EntityTypes.Where(t => t?.Server?.BehaviorsAsJsonObj != null && t.Server.BehaviorsAsJsonObj.Any(b => (b?["code"].AsString("") ?? "").IndexOf("shear", StringComparison.OrdinalIgnoreCase) >= 0))
                .Select(t => t.Code.ToString()).Take(8).ToList();
            Line("  creatures a mod made shearable: " + (shearable.Count == 0 ? "none" : string.Join(", ", shearable)));
            if (shearable.Count > 0)
            {
                // What that mod's shearing looks like from the code (its behaviour's own methods), for checking how the
                // shears reach it: they call the creature's OnInteract as a player's click would.
                try
                {
                    EntityProperties t = sapi.World.GetEntityType(new AssetLocation(shearable[0]));
                    Entity sheep = sapi.World.ClassRegistry.CreateEntity(t);
                    sheep.Code = t.Code;
                    sheep.Pos.SetPos(at.ToVec3d().Add(0.5, 0, 0.5));
                    sapi.World.SpawnEntity(sheep);
                    foreach (var b in sheep.SidedProperties.Behaviors.Where(TrinketEffects.IsShearBehavior))
                    {
                        var methods = b.GetType().GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly)
                            .Select(m => m.Name + "(" + string.Join(",", m.GetParameters().Select(pr => pr.ParameterType.Name)) + ")").Distinct();
                        Line($"  {b.GetType().FullName} ({b.PropertyName()}): {string.Join(", ", methods)}");
                    }
                    Check(TrinketEffects.HasShearBehavior(sheep), $"the shears see {sheep.Code} as shearable");
                    sheep.Die(EnumDespawnReason.Removed);
                }
                catch (Exception e) { Line("  could not look at a shearable creature: " + e.Message); }
            }
        }

        [LiveTest("ParityTests: a collector upgrades the fuel in it")]
        static void CollectorUpgradesFuel(Ctx c, BlockPos at) => new ParityTests(c).CheckCollectorUpgradesFuel(at);

        void CheckCollectorUpgradesFuel(BlockPos at)
        {
            BlockPos mp = Pad(at, 4, 2);
            var collector = Place<BEEnergyCollector>(mp.Copy(), "vintagee:energycollector-mk1");
            Item charcoal = sapi.World.GetItem(new AssetLocation("game:charcoal"));
            var chain = FuelUpgrader.Chain(mod, sapi.World);
            Line("  collector fuels by value: " + string.Join(", ", chain.Select(c => c.Code.Path + "=" + EmcFormat.Format(mod.Emc.GetValue(c)))));
            if (collector != null && charcoal != null && chain.Count >= 2)
            {
                collector.Fuel.Input = new ItemStack(charcoal, 4);
                decimal spent = collector.Fuel.Upgrade(mod, sapi.World, 1_000_000_000_000m);
                ItemStack top = collector.Fuel.Output;
                Check(collector.Fuel.Input == null && top?.Collectible == chain[chain.Count - 1] && top.StackSize == 4 && spent > 0,
                    $"the collector upgrades fuel to the best fuel ({top?.Collectible?.Code} x{top?.StackSize} for {EmcFormat.Total(spent)} EMC)");
                collector.Fuel.Output = null;
                collector.Fuel.Lock = chain[1].Code.ToString();
                collector.Fuel.Input = new ItemStack(charcoal, 2);
                collector.Fuel.Upgrade(mod, sapi.World, 1_000_000_000_000m);
                Check(collector.Fuel.Output?.Collectible == chain[1], $"a locked collector stops at its lock ({collector.Fuel.Output?.Collectible?.Code})");
                collector.Fuel.Output = null;
                collector.Fuel.Input = new ItemStack(charcoal, 1);
                collector.Fuel.Lock = null;
                decimal few = collector.Fuel.Upgrade(mod, sapi.World, 0.5m);
                Check(few == 0 && collector.Fuel.Input?.StackSize == 1, "a collector without the EMC for it waits");
                collector.Fuel.Input = null;
            }
            else Check(false, $"collector, charcoal and two fuels with values ({chain.Count})");
        }

        [LiveTest("ParityTests: a relay burns what is in its slot")]
        static void RelayBurnsItems(Ctx c, BlockPos at) => new ParityTests(c).CheckRelayBurnsItems(at);

        void CheckRelayBurnsItems(BlockPos at)
        {
            var relay = Place<BEAntimatterRelay>(Pad(at, 4, 2), "vintagee:antimatterrelay-mk1");
            Item stick = sapi.World.GetItem(new AssetLocation("game:stick"));
            if (relay != null && stick != null)
            {
                decimal each = EmcAmount.From(mod.Emc.GetValue(new ItemStack(stick)));
                relay.Stored = 0;
                relay.Burn = new ItemStack(stick, 5);
                int burned = relay.BurnSome(AntimatterBurn);
                Check(burned == 5 && relay.Burn == null && relay.Stored == 5 * each, $"the relay burns what's in its burn slot into its store, exactly ({burned}, {EmcFormat.Total(relay.Stored)} EMC)");
            }
        }

        [LiveTest("ParityTests: pedestals with Swiftwolf and the Archangel's Smite", Big = true)]
        static void PedestalsStrike(Ctx c, BlockPos at) => new ParityTests(c).CheckPedestalsStrike(at);

        void CheckPedestalsStrike(BlockPos at)
        {
            BlockPos pp = Pad(at, 4, 3); // a big place: lightning hurts what is within 8 blocks and can start fires
            var pedestal = Place<BEPedestal>(pp.AddCopy(1, 0, 1), "vintagee:pedestal-empty");
            Entity hen = SpawnCreature(sapi, "chicken-", pp.ToVec3d().Add(3.5, 0.1, 3.5));
            Entity wolf = SpawnCreature(sapi, "wolf-", pp.ToVec3d().Add(0.5, 0.1, 3.5));
            if (pedestal != null && mod.Trinkets != null)
            {
                Vec3d center = pedestal.Pos.ToVec3d().Add(0.5, 0.5, 0.5);
                int struck = pedestal.StrikeAround(mod.Trinkets, center);
                int arrows = pedestal.SmiteVolley(mod.Trinkets, center);
                Check(struck >= 1, $"Swiftwolf on a pedestal calls lightning on the creatures around ({struck})");
                Check(wolf == null || arrows == 3, $"Archangel's Smite on a pedestal fires 3 arrows at a hostile creature ({arrows})");
                Check(BEPedestal.IsPedestalItem(new ItemStack(sapi.World.GetItem(new AssetLocation("vintagee:gadget-archangelssmite")))), "a pedestal takes the Archangel's Smite");
            }
            hen?.Die(EnumDespawnReason.Removed);
            wolf?.Die(EnumDespawnReason.Removed);
            // The arrows look for hostile creatures up to 24 blocks off: those of other tests are none of theirs.
            foreach (Entity arrow in sapi.World.GetEntitiesAround(pp.ToVec3d(), 12, 12, e => e is EntityVintageEProjectile)) arrow.Die(EnumDespawnReason.Removed);
        }

        /// <summary>The first of the game's creatures whose code begins so, or null. (ThirstTests uses it too.)</summary>
        internal static Entity SpawnCreature(ICoreServerAPI sapi, string pathStart, Vec3d at)
        {
            EntityProperties type = sapi.World.EntityTypes.FirstOrDefault(t => t?.Code != null && t.Code.Domain == "game" && t.Code.Path.StartsWith(pathStart, StringComparison.Ordinal));
            if (type == null) return null;
            Entity e = sapi.World.ClassRegistry.CreateEntity(type);
            e.Code = type.Code;
            e.Pos.SetPos(at);
            sapi.World.SpawnEntity(e);
            return e;
        }
    }
}
