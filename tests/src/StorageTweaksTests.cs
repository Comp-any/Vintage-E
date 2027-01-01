using System;
using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Server;
using Vintagestory.API.Util;

namespace VintageE
{
    /// <summary>
    /// A stand-in with the shape of the parts of Storage Tweaks 1.4.2 that <see cref="StorageTweaksLink"/> uses (read
    /// from that mod's source): the settings with their two lists, the list built from them, and the question "is
    /// this block on it". The self-test puts the link through its paces against this on every run; a run with the
    /// real mod installed (<c>-f extraMods=storagetweaks</c>) checks the real one too.
    /// </summary>
    public static class StorageTweaksStandIn
    {
        public class ServerConfig
        {
            public List<string> AdditionalContainerWhitelist { get; set; } = new List<string>();
            public List<string> ContainerBlacklist { get; set; } = new List<string>();
        }

        public static class ModSystem
        {
            static ServerConfig config = new ServerConfig();
            public static ServerConfig GetServerConfig() => config;
            public static void Reset() => config = new ServerConfig();
        }

        public static class Whitelist
        {
            static readonly HashSet<AssetLocation> list = new HashSet<AssetLocation>();
            public static int Builds;

            /// <summary>As the mod builds it: containers that aren't blacklisted and that a whitelist entry matches.</summary>
            public static void InitWhitelist(ICoreServerAPI api)
            {
                Builds++;
                list.Clear();
                ServerConfig config = ModSystem.GetServerConfig();
                AssetLocation[] black = config.ContainerBlacklist.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => new AssetLocation(n)).ToArray();
                AssetLocation[] white = config.AdditionalContainerWhitelist.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => new AssetLocation(n)).ToArray();
                foreach (Block block in api.World.Blocks)
                {
                    if (block?.Code == null || string.IsNullOrEmpty(block.EntityClass)) continue;
                    if (black.Any(n => WildcardUtil.Match(n, block.Code))) continue;
                    if (white.Any(n => WildcardUtil.Match(n, block.Code))) list.Add(block.Code);
                }
            }

            public static bool IsAllowed(AssetLocation code) => code != null && list.Contains(code);
        }

        /// <summary>A version of the mod whose list can't be built again from outside.</summary>
        public static class WhitelistWithoutRebuild
        {
            public static bool IsAllowed(AssetLocation code) => Whitelist.IsAllowed(code);
        }
    }

    /// <summary>
    /// 1.29.9: the mod Storage Tweaks and the Alchemical Chest. Asked for by the owner after a player found that
    /// mod's "store nearby" button working with every storage but the chest: ask an admin in chat, add the chest
    /// on /emc yes, never ask again on /emc no, and say whether a restart is needed.
    /// </summary>
    public sealed class StorageTweaksTests : VeTest
    {
        StorageTweaksTests(Ctx c) : base(c) { }

        [QuickTest] static void OnlyTheChestIsOfferedAsStorage(Ctx c) => new StorageTweaksTests(c).CheckContainers();
        [QuickTest] static void ChestIsAddedToTheModsList(Ctx c) => new StorageTweaksTests(c).CheckAdding();
        [QuickTest] static void YesAndNoAreRemembered(Ctx c) => new StorageTweaksTests(c).CheckAnswers();
        [QuickTest] static void StorageQuestionSaysWhatToDo(Ctx c) => new StorageTweaksTests(c).CheckWording();
        [QuickTest] static void RealStorageTweaksWhenInstalled(Ctx c) => new StorageTweaksTests(c).CheckRealMod();

        static readonly AssetLocation chest = new AssetLocation("vintagee:alchemicalchest");

        /// <summary>A Storage Tweaks as it starts: nothing added, nothing blacklisted, its list built.</summary>
        StorageTweaksLink.Handle StandIn()
        {
            StorageTweaksStandIn.ModSystem.Reset();
            StorageTweaksStandIn.Whitelist.InitWhitelist(sapi);
            StorageTweaksLink.Handle h = StorageTweaksLink.From(typeof(StorageTweaksStandIn.ModSystem), typeof(StorageTweaksStandIn.Whitelist), "stand-in");
            h.SavesFile = false;
            return h;
        }

        /// <summary>A version of it built differently.</summary>
        static StorageTweaksLink.Handle Other() => StorageTweaksLink.From(typeof(string), typeof(string), "another shape");

        void CheckContainers()
        {
            List<AssetLocation> containers = StorageTweaksLink.Containers(sapi.World);
            Check(containers.Count == 1 && containers[0].Equals(chest),
                $"only the Alchemical Chest is offered as storage, not the table, condensers, link or furnaces, where things put in are used up ({string.Join(", ", containers)})");
        }

        void CheckAdding()
        {
            // The mod's side, by the stand-in.
            StorageTweaksLink.Handle h = StandIn();
            int builds = StorageTweaksStandIn.Whitelist.Builds;
            int missingBefore = StorageTweaksLink.Missing(h, sapi.World).Count;
            Check(h.Reachable && h.CanRebuild && missingBefore == 1 && StorageTweaksLink.ShouldAsk("Ask", h, missingBefore),
                $"a Storage Tweaks whose list lacks the chest is found, and there is something to ask ({h.Problem ?? "reachable"}, {missingBefore} missing)");

            StorageTweaksLink.Outcome added = StorageTweaksLink.Add(sapi, h, out string addedDetail);
            List<string> theirs = StorageTweaksStandIn.ModSystem.GetServerConfig().AdditionalContainerWhitelist;
            Check(added == StorageTweaksLink.Outcome.Added && theirs.Count == 1 && theirs[0] == StorageTweaksLink.Patterns[0] && StorageTweaksStandIn.Whitelist.IsAllowed(chest)
                  && StorageTweaksStandIn.Whitelist.Builds == builds + 1 && StorageTweaksLink.Missing(h, sapi.World).Count == 0,
                $"yes: the chest goes into the mod's settings, the mod builds its list again, and the chest is on it without a restart ({added}{(addedDetail == null ? "" : ", " + addedDetail)}; settings: {string.Join(", ", theirs)})");
            StorageTweaksLink.Outcome again = StorageTweaksLink.Add(sapi, h, out _);
            Check(again == StorageTweaksLink.Outcome.AlreadyThere && theirs.Count == 1 && StorageTweaksStandIn.Whitelist.Builds == builds + 1 && !StorageTweaksLink.ShouldAsk("Ask", h, 0),
                $"a chest that is on the list already is left alone, and nothing is asked ({again})");

            StorageTweaksStandIn.ModSystem.Reset();
            StorageTweaksStandIn.ModSystem.GetServerConfig().ContainerBlacklist.Add("vintagee:*");
            StorageTweaksStandIn.Whitelist.InitWhitelist(sapi);
            StorageTweaksLink.Outcome blacklisted = StorageTweaksLink.Add(sapi, h, out _);
            Check(blacklisted == StorageTweaksLink.Outcome.Blacklisted, $"a chest the mod's own blacklist excludes is said to be blacklisted ({blacklisted})");

            StorageTweaksStandIn.ModSystem.Reset();
            StorageTweaksStandIn.Whitelist.InitWhitelist(sapi);
            StorageTweaksLink.Handle noRebuild = StorageTweaksLink.From(typeof(StorageTweaksStandIn.ModSystem), typeof(StorageTweaksStandIn.WhitelistWithoutRebuild), "stand-in");
            noRebuild.SavesFile = false;
            StorageTweaksLink.Outcome restart = StorageTweaksLink.Add(sapi, noRebuild, out _);
            Check(noRebuild.Reachable && !noRebuild.CanRebuild && restart == StorageTweaksLink.Outcome.AddedNeedsRestart
                  && StorageTweaksStandIn.ModSystem.GetServerConfig().AdditionalContainerWhitelist.Contains(StorageTweaksLink.Patterns[0]),
                $"a version whose list can't be built again from here gets the chest in its settings and the admin is told to restart ({restart})");
            StorageTweaksLink.Handle other = Other();
            StorageTweaksLink.Outcome unreachable = StorageTweaksLink.Add(sapi, other, out string why);
            Check(!other.Reachable && unreachable == StorageTweaksLink.Outcome.Unreachable && !string.IsNullOrEmpty(why) && StorageTweaksLink.ShouldAsk("Ask", other, 0)
                  && StorageTweaksLink.Add(sapi, null, out _) == StorageTweaksLink.Outcome.NotInstalled && !StorageTweaksLink.ShouldAsk("Ask", null, 1),
                $"a version built differently is not touched, and the admin is told how to add the chest by hand ({why}); without the mod nothing is asked");
        }

        void CheckAnswers()
        {
            StorageTweaksLink.Handle h = StandIn();
            // The answer is kept: asked only on Ask.
            Check(StorageTweaksLink.Normalize("yes") == "Yes" && StorageTweaksLink.Normalize(" NO ") == "No" && StorageTweaksLink.Normalize("maybe") == "Ask" && StorageTweaksLink.Normalize(null) == "Ask"
                  && !StorageTweaksLink.ShouldAsk("No", h, 1) && !StorageTweaksLink.ShouldAsk("Yes", h, 1) && StorageTweaksLink.ShouldAsk("ask", h, 1)
                  && ConfigureCommand.ChoicesOf("StorageTweaksContainers")?.Length == 3 && ConfigureCommand.KindOf(ConfigureCommand.Field("StorageTweaksContainers")) == "choice",
                "the setting is Ask, Yes or No (anything else is Ask), a drop-down in the settings window, and only Ask asks");

            // /emc no and /emc yes, as the commands call them (against the stand-in; the server's own setting is put back).
            StorageTweaksLink.Handle found = mod.StorageTweaks;
            string settingBefore = mod.Config.StorageTweaksContainers;
            try
            {
                StorageTweaksStandIn.ModSystem.Reset();
                StorageTweaksStandIn.Whitelist.InitWhitelist(sapi);
                mod.StorageTweaks = null;
                string nothing = mod.AnswerStorageTweaks(true, "en", "selftest");
                mod.StorageTweaks = h;
                mod.Config.StorageTweaksContainers = StorageTweaksLink.Ask;
                string no = mod.AnswerStorageTweaks(false, "en", "selftest");
                bool noKept = mod.Config.StorageTweaksContainers == StorageTweaksLink.No && !StorageTweaksStandIn.Whitelist.IsAllowed(chest);
                string yes = mod.AnswerStorageTweaks(true, "en", "selftest");
                bool yesKept = mod.Config.StorageTweaksContainers == StorageTweaksLink.Yes && StorageTweaksStandIn.Whitelist.IsAllowed(chest);
                Check(nothing == Vintagestory.API.Config.Lang.GetL("en", "vintagee:storagetweaks-nothing") && noKept && no.Contains("/emc yes") && yesKept
                      && yes == StorageTweaksLink.Reply(StorageTweaksLink.Outcome.Added, null, "en"),
                    $"/emc no keeps the chest off the list and is remembered, /emc yes after it still adds the chest and is remembered; without the mod there is nothing to answer [{no}] [{yes}]");
            }
            finally
            {
                mod.StorageTweaks = found;
                mod.Config.StorageTweaksContainers = settingBefore;
                mod.SaveConfig();
            }
        }

        void CheckWording()
        {
            StorageTweaksLink.Handle h = StandIn();
            StorageTweaksLink.Handle other = Other();
            // What an admin reads: how to answer, and whether to restart.
            string question = StorageTweaksLink.Question(h, "en"), byHand = StorageTweaksLink.Question(other, "en");
            string done = StorageTweaksLink.Reply(StorageTweaksLink.Outcome.Added, null, "en"), later = StorageTweaksLink.Reply(StorageTweaksLink.Outcome.AddedNeedsRestart, null, "en");
            bool allThere = Enum.GetValues(typeof(StorageTweaksLink.Outcome)).Cast<StorageTweaksLink.Outcome>()
                .All(o => { string t = StorageTweaksLink.Reply(o, "why", "en"); return !string.IsNullOrWhiteSpace(t) && !t.StartsWith("vintagee:", StringComparison.Ordinal) && t.IndexOfAny(new[] { '<', '>' }) < 0; });
            Check(question.Contains("/emc yes") && question.Contains("/emc no") && question.Contains("Storage Tweaks") && byHand.Contains(StorageTweaksLink.Patterns[0]) && byHand.Contains(StorageTweaksLink.ConfigFile)
                  && byHand.Contains("/emc no") && done.Contains("No restart") && later.Contains("Restart") && allThere && EmcCommands.ChatSafe(question) == question,
                $"the question says how to answer, and each answer says whether a restart is needed [{question}] [{done}]");
        }

        void CheckRealMod()
        {
            StorageTweaksLink.Handle found = mod.StorageTweaks;
            string settingBefore = mod.Config.StorageTweaksContainers;
            // The real mod, when this server has it.
            StorageTweaksLink.Handle real = StorageTweaksLink.Find(sapi);
            if (real == null)
            {
                Line("  Storage Tweaks isn't installed on this server: its side was checked against a stand-in of the same shape");
                Check(found == null, "without Storage Tweaks installed, Vintage-E found none when the server started");
                return;
            }
            Line($"  Storage Tweaks {real.Version} is installed: {(real.Reachable ? "reachable" : real.Problem)}, list can be built again: {real.CanRebuild}, StorageTweaksContainers is {settingBefore}");
            Check(found != null && real.Reachable && real.CanRebuild, $"Storage Tweaks {real.Version}: its settings and its list are where Vintage-E looks for them ({real.Problem ?? "found"})");
            if (!real.Reachable) return;
            int realMissing = StorageTweaksLink.Missing(real, sapi.World).Count;
            StorageTweaksLink.Outcome realAdd = StorageTweaksLink.Add(sapi, real, out string realDetail);
            int realAfter = StorageTweaksLink.Missing(real, sapi.World).Count;
            Check((realMissing == 1 && realAdd == StorageTweaksLink.Outcome.Added || realMissing == 0 && realAdd == StorageTweaksLink.Outcome.AlreadyThere) && realAfter == 0,
                $"Storage Tweaks {real.Version}: the chest was {(realMissing == 0 ? "on" : "missing from")} its list as the server started, and after a yes it is on it without a restart ({realAdd}{(realDetail == null ? "" : ", " + realDetail)}; {realAfter} missing)");
        }
    }
}
