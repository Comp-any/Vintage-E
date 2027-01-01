using System;
using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace VintageE
{
    /// <summary>A collector beside a condenser, a relay that is blown up, a hopper on the table, and the trinkets that work from a chest or a pedestal.</summary>
    public sealed class MachineTests : VeTest
    {
        MachineTests(Ctx c) : base(c) { }

        [LiveTest("MachineTests: a collector feeds a condenser", Seconds = 10)]
        static void CollectorFeedsCondenser(Ctx c, BlockPos at) => new MachineTests(c).CheckCollector(at);
        [LiveTest("MachineTests: a Klein star in a blown-up relay", Seconds = 10)]
        static void KleinStarInBlownUpRelay(Ctx c, BlockPos at) => new MachineTests(c).CheckBlownUpRelay(at);
        [LiveTest("MachineTests: a hopper on the transmutation table", Seconds = 10)]
        static void HopperFeedsTransmutationTable(Ctx c, BlockPos at) => new MachineTests(c).CheckHopperOnTable(at);
        [LiveTest("MachineTests: the Repair Talisman in containers", Seconds = 10)]
        static void RepairTalismanInContainers(Ctx c, BlockPos at) => new MachineTests(c).CheckTalismanInContainers(at);
        [QuickTest] static void EvertidePedestalRain(Ctx c) => new MachineTests(c).CheckPedestalWeather();

        void CheckCollector(BlockPos at)
        {
            Action done = Hold("a collector feeding a condenser");
            Pad(at, 2, 3);
            // A collector feeding a condenser next to it (the condenser shows and keeps what it's given).
            BEEnergyCollector collector = Place<BEEnergyCollector>(at.Copy(), "vintagee:energycollector-mk1");
            BEEnergyCondenser condenser = Place<BEEnergyCondenser>(at.AddCopy(1, 0, 0), "vintagee:energycondenser-mk1");
            if (collector != null) collector.Stored = 500;
            Until(40, () => condenser != null && condenser.Stored >= 400, "a collector feeding a condenser", done, () =>
            {
                // The rate is only what came in over the last few seconds (none at night), so it's shown, not checked.
                Check(condenser != null && collector != null && condenser.Stored >= 400,
                    $"condenser took the collector's EMC: {EmcFormat.Total(condenser?.Stored ?? 0)} stored, {EmcFormat.Format(condenser?.IncomingPerSecond ?? 0)} a second coming in");
                done();
            });
        }

        void CheckBlownUpRelay(BlockPos at)
        {
            IBlockAccessor ba = sapi.World.BlockAccessor;
            Pad(at, 1, 3);
            // A Klein star in a relay comes out when the relay is blown up. The game's explosions call the
            // block's OnBlockExploded, which tells the block entity and never the block's own OnBlockBroken.
            BEAntimatterRelay starRelay = Place<BEAntimatterRelay>(at.Copy(), "vintagee:antimatterrelay-mk1");
            Item kleinStar = sapi.World.GetItem(new AssetLocation("vintagee:kleinstar-ein"));
            Check(kleinStar != null, "vintagee:kleinstar-ein exists");
            if (starRelay != null && kleinStar != null)
            {
                starRelay.Star.Star = new ItemStack(kleinStar);
                starRelay.Block.OnBlockExploded(sapi.World, starRelay.Pos, starRelay.Pos, EnumBlastType.RockBlast, null);
                sapi.World.BulkBlockAccessor.Commit();
                Check(starRelay.Star.Star == null && ba.GetBlock(at.Copy()).Id == 0, "a Klein star in a relay comes out when the relay is blown up");
            }
        }

        void CheckHopperOnTable(BlockPos at)
        {
            Action done = Hold("a hopper on the table");
            Pad(at, 1, 3);
            // A hopper on top of a transmutation table feeds it (the owner isn't online, so it waits in the table).
            BETransmutationTable table = Place<BETransmutationTable>(at.Copy(), "vintagee:transmutationtable");
            Block hopperBlock = ChuteTests.Hoppers(sapi);
            BlockEntityContainer hopper = hopperBlock == null ? null : Place<BlockEntityContainer>(at.AddCopy(0, 1, 0), hopperBlock.Code.ToString());
            Item stickItem = sapi.World.GetItem(new AssetLocation("game:stick"));
            if (table != null) table.SetOwner("selftest-nobody", "Nobody");
            if (hopper != null && stickItem != null)
            {
                hopper.Inventory[0].Itemstack = new ItemStack(stickItem, 6);
                hopper.Inventory[0].MarkDirty();
            }
            Until(40, () => table?.Inventory[0].Itemstack?.Collectible == stickItem, "a hopper on the table", done, () =>
            {
                ItemStack fed = table?.Inventory[0].Itemstack;
                Check(table != null && hopper != null && fed?.Collectible == stickItem && fed.StackSize > 0,
                    $"a hopper on the table fed it sticks to burn ({fed?.StackSize ?? 0} waiting for its owner to come online, {hopper?.Inventory[0].StackSize ?? -1} left in the hopper)");
                done();
            });
        }

        string RunCommand(string line)
        {
            string answer = null;
            var args = new TextCommandCallingArgs
            {
                Caller = new Caller { Type = EnumCallerType.Console, CallerRole = "admin", CallerPrivileges = new[] { "*" }, FromChatGroupId = GlobalConstants.ConsoleGroup }
            };
            sapi.ChatCommands.ExecuteUnparsed(line, args, r => answer = r.StatusMessage + " [" + r.Status + "]");
            return answer ?? "(no answer)";
        }

        /// <summary>The Repair Talisman in ordinary containers, only those the RepairTalismanContainers setting names.</summary>
        void CheckTalismanInContainers(BlockPos at)
        {
            ContainerRepair repair = mod.ContainerRepair;
            Item talismanItem = sapi.World.GetItem(new AssetLocation("vintagee:trinket-repairtalisman"));
            CollectibleObject pick = sapi.World.GetItem(new AssetLocation("game:pickaxe-copper"));
            var chest = Place<BlockEntity>(at, "game:chest-east") as IBlockEntityContainer;
            Check(repair != null && talismanItem != null && pick != null && chest?.Inventory != null && chest.Inventory.Count >= 2,
                "a game chest, a copper pickaxe and the Repair Talisman to test with");
            if (repair == null || talismanItem == null || pick == null || chest?.Inventory == null || chest.Inventory.Count < 2) return;

            var tool = new ItemStack(pick);
            int max = pick.GetMaxDurability(tool);
            pick.SetDurability(tool, max - 50);
            chest.Inventory[0].Itemstack = new ItemStack(talismanItem);
            chest.Inventory[1].Itemstack = tool;
            int Left() => pick.GetRemainingDurability(chest.Inventory[1].Itemstack);
            List<string> before = mod.Config.RepairTalismanContainers;
            try
            {
                mod.Config.RepairTalismanContainers = new List<string>();
                repair.Reset();
                repair.TickOnce();
                Check(Left() == max - 50 && repair.TrackedCount == 0, $"by default a Repair Talisman in a game chest repairs nothing ({Left()} of {max})");

                mod.Config.RepairTalismanContainers = new List<string> { "game:storagevessel-*" };
                repair.TickOnce();
                Check(Left() == max - 50, "nor in a chest when only storage vessels are named");

                mod.Config.RepairTalismanContainers = new List<string> { "game:chest-*" };
                repair.TickOnce();
                Check(Left() == max - 49 && repair.TrackedCount >= 1, $"named, a game chest with the talisman repairs the pickaxe in it by 1 a second ({Left()} of {max})");
                repair.TickOnce();
                Check(Left() == max - 48, "and again the next second, without searching the chunks again");

                mod.Config.RepairTalismanContainers = new List<string> { "*" };
                repair.TickOnce();
                Check(Left() == max - 47, "\"*\" names every container");

                chest.Inventory[0].Itemstack = null;
                repair.TickOnce();
                Check(Left() == max - 47 && repair.TrackedCount == 0, "with the talisman taken out the chest is repaired no more and forgotten");

                Block alchemical = sapi.World.GetBlock(new AssetLocation("vintagee:alchemicalchest"));
                Check(alchemical != null && !repair.Allows(alchemical), "the Alchemical Chest keeps its own rules (\"*\" doesn't add it twice)");

                RunCommand("/emc configure RepairTalismanContainers add game:chest-*");
                bool added = mod.Config.RepairTalismanContainers.Contains("game:chest-*");
                RunCommand("/emc configure RepairTalismanContainers remove game:chest-*");
                Check(added && !mod.Config.RepairTalismanContainers.Contains("game:chest-*"), "/emc configure adds and removes the containers the talisman works in");
            }
            finally
            {
                mod.Config.RepairTalismanContainers = before;
                repair.Reset();
                sapi.World.BlockAccessor.SetBlock(0, at);
            }
        }

        /// <summary>
        /// Evertide Amulet on a pedestal: rain, then the game's weather back. Set and put back in one tick, so the rain can't put out the
        /// furnaces being tested.
        /// </summary>
        void CheckPedestalWeather()
        {
            TrinketEffects fx = mod.Trinkets;
            ModSystem weather = sapi.ModLoader.Systems.FirstOrDefault(m => m.GetType().Name == "WeatherSystemServer");
            var prop = weather?.GetType().GetProperty("OverridePrecipitation");
            if (fx != null && prop != null)
            {
                object before = prop.GetValue(weather);
                var at = new BlockPos(0, 1, 0);
                fx.SetPedestalWeather(at, "evertideamulet");
                object raining = prop.GetValue(weather);
                fx.SetPedestalWeather(at, null);
                object after = prop.GetValue(weather);
                Check(raining is float f && f >= 1 && after == null, $"Evertide Amulet on a pedestal sets rain ({raining ?? "null"}) and taking it off gives the weather back ({after ?? "null"}, was {before ?? "null"})");
            }
            else Check(false, "found the game's weather system");
        }
    }
}
