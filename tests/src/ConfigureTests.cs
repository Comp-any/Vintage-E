using System;
using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;

namespace VintageE
{
    /// <summary>/emc configure and the settings window: every kind of setting can be changed, then put back.</summary>
    public sealed class ConfigureTests : VeTest
    {
        ConfigureTests(Ctx c) : base(c) { }

        [QuickTest] static void ConfigureNumber(Ctx c) => new ConfigureTests(c).CheckConfigureNumber();
        [QuickTest] static void ConfigureListEntry(Ctx c) => new ConfigureTests(c).CheckConfigureListEntry();
        [QuickTest] static void ConfigureContentsMode(Ctx c) => new ConfigureTests(c).CheckConfigureContentsMode();
        [QuickTest] static void ConfigureRefusesAndLists(Ctx c) => new ConfigureTests(c).CheckConfigureRefusesAndLists();
        [QuickTest] static void SettingsWindowTexts(Ctx c) => new ConfigureTests(c).CheckSettingsWindowTexts();
        [QuickTest] static void BrokenSettingsMended(Ctx c) => new ConfigureTests(c).CheckBrokenSettingsMended();
        [QuickTest] static void MachinesRefuseNaN(Ctx c) => new ConfigureTests(c).CheckMachinesRefuseNaN();
        [QuickTest] static void MultipliersReachPlayers(Ctx c) => new ConfigureTests(c).CheckMultipliersReachPlayers();
        [QuickTest] static void CraftingMethodsWords(Ctx c) => new ConfigureTests(c).CheckCraftingMethodsWords();

        /// <summary>A number, by the command.</summary>
        void CheckConfigureNumber()
        {
            double range = mod.Config.TableUseRange;
            try
            {
                string answer = RunCommand("/emc configure tableuserange 9.5");
                Line("  /emc configure tableuserange 9.5 -> " + answer.Replace("\n", " | "));
                Check(Math.Abs(mod.Config.TableUseRange - 9.5) < 1e-9, "/emc configure changes a number setting");
            }
            finally { RunCommand("/emc configure TableUseRange " + range.ToString(System.Globalization.CultureInfo.InvariantCulture)); }
        }

        void CheckConfigureListEntry()
        {
            RunCommand("/emc configure HostileCreatures add game:fox-*");
            bool added = mod.Config.HostileCreatures.Contains("game:fox-*");
            RunCommand("/emc configure HostileCreatures remove game:fox-*");
            Check(added && !mod.Config.HostileCreatures.Contains("game:fox-*"), "/emc configure adds and removes list entries");
        }

        void CheckConfigureContentsMode()
        {
            Block bucket = sapi.World.GetBlock(new AssetLocation("game:woodbucket"));
            RunCommand("/emc configure StackDataModes set block:game:woodbucket item");
            bool item = bucket != null && mod.Emc.StackData.ModeOf(bucket) == StackDataMode.Item;
            RunCommand("/emc configure StackDataModes remove block:game:woodbucket");
            Check(item && mod.Emc.StackData.ModeOf(bucket) == StackDataMode.Full, "/emc configure sets a contents mode and puts it back (liquid containers default to full)");
        }

        void CheckConfigureRefusesAndLists()
        {
            string bad = RunCommand("/emc configure WatchSpeedUp lots");
            Check(bad.Contains("Error"), "/emc configure refuses a bad value (" + bad + ")");
            string list = RunCommand("/emc configure list");
            Check(list.Contains("RepairTalismanClothingPercentPerMinute"), "/emc configure list shows the settings");
        }

        void CheckSettingsWindowTexts()
        {
            // The settings window sends whole values as text.
            var (names, values) = ConfigureCommand.Snapshot(mod.Config);
            string hostile = values[Array.IndexOf(names, "HostileCreatures")];
            ConfigureCommand.SetFromText(mod, "HostileCreatures", hostile + "\ngame:fox-*", "en");
            bool viaWindow = mod.Config.HostileCreatures.Contains("game:fox-*");
            ConfigureCommand.SetFromText(mod, "HostileCreatures", hostile, "en");
            Check(viaWindow && !mod.Config.HostileCreatures.Contains("game:fox-*"), "the settings window replaces a list");

            bool refused = false;
            try { ConfigureCommand.SetFromText(mod, "TransitionEmcPerDay", "dry = lots", "en"); }
            catch (FormatException) { refused = true; }
            Check(refused && mod.Config.TransitionEmcPerDay.TryGetValue("dry", out double dry) && dry == 64, "the settings window refuses a bad table line and keeps the old value");

            double adminSpeed = mod.Config.WatchSpeedUp;
            ConfigureCommand.SetFromText(mod, "WatchSpeedUp", "12", "en");
            bool number = Math.Abs(mod.Config.WatchSpeedUp - 12) < 1e-9;
            ConfigureCommand.SetFromText(mod, "WatchSpeedUp", adminSpeed.ToString(System.Globalization.CultureInfo.InvariantCulture), "en");
            Check(number, "the settings window changes a number");
        }

        void CheckBrokenSettingsMended()
        {
            // Settings a hand edit can break: NaN and infinities go back to something usable.
            var broken = new VintageEConfig
            {
                CollectorDarkFactor = double.NaN, FallbackValue = double.NegativeInfinity, TableUseRange = double.NaN,
                RepairTalismanClothingPercentPerMinute = double.NaN, RepairTalismanClothingMinCondition = double.NaN, RepairTalismanClothingMaxCondition = double.PositiveInfinity
            };
            broken.Normalize();
            Check(broken.CollectorDarkFactor == 0 && broken.FallbackValue == 0 && broken.TableUseRange == 8 && broken.RepairTalismanClothingPercentPerMinute == 1
                && broken.RepairTalismanClothingMinCondition == 0 && broken.RepairTalismanClothingMaxCondition == 100,
                $"NaN and infinite settings go back to usable values (dark factor {broken.CollectorDarkFactor}, fallback {broken.FallbackValue}, table range {broken.TableUseRange}, clothing {broken.RepairTalismanClothingPercentPerMinute}/{broken.RepairTalismanClothingMinCondition}/{broken.RepairTalismanClothingMaxCondition})");
        }

        void CheckMachinesRefuseNaN()
        {
            // Machines neither take a NaN nor keep one from a save. Since 1.27.0 their stores are decimal, which can't
            // hold one: a NaN or an infinity from a setting becomes 0 where a rate turns into EMC (EmcTransfer.PerTick).
            decimal relayTook = new BEAntimatterRelay().AcceptEmc(-5), condenserTook = new BEEnergyCondenser().AcceptEmc(0);
            var brokenStore = new TreeAttribute();
            brokenStore.SetDouble("emc", double.NaN);
            Check(relayTook == 0 && condenserTook == 0 && EmcTransfer.PerTick(double.NaN) == 0 && EmcTransfer.PerTick(double.PositiveInfinity) == 0 && EmcTransfer.PerTick(-5) == 0
                && EmcTransfer.PerTick(12.5) == 12.5m && EmcTransfer.Clean(double.NaN) == 0 && EmcAmount.Read(brokenStore, "emc") == 0,
                $"machines take no EMC that isn't a positive number (relay took {relayTook}, condenser {condenserTook}), a NaN rate adds nothing, and a broken store reads back as 0");
        }

        void CheckMultipliersReachPlayers()
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            // /emc configure: the multipliers tooltips quote reach players' games at once (they travel with the table).
            double cost = mod.Config.TrinketCostMultiplier, speed = mod.Config.MachineSpeedMultiplier, slow = mod.Config.WatchSlowDown;
            EmcTablePacket sent;
            bool mirrored;
            try
            {
                ConfigureCommand.SetFromText(mod, "TrinketCostMultiplier", "2.5", "en");
                ConfigureCommand.SetFromText(mod, "MachineSpeedMultiplier", "3", "en");
                ConfigureCommand.SetFromText(mod, "WatchSlowDown", "4", "en");
                sent = mod.Emc.ToPacket();
                mirrored = Math.Abs(sent.TrinketCostMultiplier - 2.5) < 1e-9 && Math.Abs(sent.MachineSpeedMultiplier - 3) < 1e-9 && Math.Abs(sent.WatchSlowDown - 4) < 1e-9;
            }
            finally
            {
                ConfigureCommand.SetFromText(mod, "TrinketCostMultiplier", cost.ToString(inv), "en");
                ConfigureCommand.SetFromText(mod, "MachineSpeedMultiplier", speed.ToString(inv), "en");
                ConfigureCommand.SetFromText(mod, "WatchSlowDown", slow.ToString(inv), "en");
            }
            sent = mod.Emc.ToPacket();
            Check(mirrored && Math.Abs(sent.TrinketCostMultiplier - cost) < 1e-9 && Math.Abs(sent.MachineSpeedMultiplier - speed) < 1e-9 && Math.Abs(sent.WatchSlowDown - slow) < 1e-9,
                $"/emc configure sends changed cost, machine speed and watch settings to players with the table (changed: {mirrored})");
        }

        void CheckCraftingMethodsWords()
        {
            // CraftingMethods is one of three words; anything else is refused instead of quietly becoming Both.
            string methods = mod.Config.CraftingMethods;
            string refusedWord = RunCommand("/emc configure CraftingMethods banana");
            string restart = RunCommand("/emc configure CraftingMethods " + methods);
            Check(ConfigureCommand.KindOf(ConfigureCommand.Field("CraftingMethods")) == "choice" && refusedWord.Contains("Error") && mod.Config.CraftingMethods == methods && restart.Contains("next time the server starts"),
                $"CraftingMethods takes only its three words and says it needs a restart ({refusedWord.Replace("\n", " | ")} / {restart.Replace("\n", " | ")})");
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
    }
}
