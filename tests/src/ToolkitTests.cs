using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace VintageE
{
    /// <summary>What may be burned, the /emc commands that write files, and settings changed by command.</summary>
    public sealed class ToolkitTests : VeTest
    {
        ToolkitTests(Ctx c) : base(c) { }

        [QuickTest] static void KleinStarBurnedByHand(Ctx c) => new ToolkitTests(c).CheckStarBurn();
        [QuickTest] static void NoTransmuteList(Ctx c) => new ToolkitTests(c).CheckNoTransmute();
        [QuickTest] static void DumpAndLoopFiles(Ctx c) => new ToolkitTests(c).CheckFiles();
        [QuickTest] static void AnswersSafeForChat(Ctx c) => new ToolkitTests(c).CheckChatSafe();
        [QuickTest] static void SettingBackToDefault(Ctx c) => new ToolkitTests(c).CheckReset();
        [QuickTest] static void LookSettingChoices(Ctx c) => new ToolkitTests(c).CheckLookChoices();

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

        void CheckStarBurn()
        {
            // A Klein star is burned by hand (for the star plus what it holds), never by a hopper or the magnet.
            var kStarItem = sapi.World.GetItem(new AssetLocation("vintagee:kleinstar-ein")) as CollectibleObject;
            if (kStarItem != null)
            {
                var kStar = new ItemStack(kStarItem);
                StoredEmc.Set(kStar, 1000);
                string auto = mod.Transmutation.PlanBurn(null, kStar, out _, out _);
                string hand = mod.Transmutation.PlanBurn(null, kStar, out TransmutationService.BurnPlan kStarPlan, out _, byHand: true);
                double plain = mod.Emc.GetValue(new ItemStack(kStarItem));
                Check(auto == "star-noburn" && hand == null && kStarPlan != null && Math.Abs(kStarPlan.Each - (plain + 1000)) < 0.01,
                    $"a Klein star holding 1,000 is burned only by hand, for the star plus what it holds (automatic: {auto ?? "allowed"}, by hand: {hand ?? "allowed"}, worth {kStarPlan?.Each} = {plain} + 1,000)");
            }
            else Check(false, "vintagee:kleinstar-ein exists");
        }

        void CheckNoTransmute()
        {
            // No-transmute list: a value is kept, burning and creating are refused, and taking it off works.
            CollectibleObject granite = sapi.World.GetBlock(new AssetLocation("game:rock-granite"));
            string key = VintageEModSystem.ConfigKey(granite);
            try
            {
            mod.SetNoTransmute(new[] { key }, true);
            string refused = mod.Transmutation.PlanBurn(null, new ItemStack(granite), out _, out _);
            Check(mod.Emc.IsNoTransmute(granite) && mod.Emc.GetValue(granite) > 0 && refused == "notransmute", $"no-transmute: granite keeps its value but can't be burned ({refused})");
            Check(!ShiftClickBurn.CanBurn(mod, new ItemStack(granite)), "no-transmute: a shift-click doesn't take it for burning either (it moves as usual)");
            Check(mod.Emc.ToPacket().NoTransmuteKeys?.Contains(PlayerEmc.KeyOf(granite)) == true, "no-transmute list goes to clients");
            }
            finally { mod.SetNoTransmute(new[] { key }, false); }
            Check(!mod.Emc.IsNoTransmute(granite) && mod.Transmutation.PlanBurn(null, new ItemStack(granite), out _, out _) == null, "no-transmute: taken off again");
        }

        void CheckFiles()
        {
            // Files go to ModData/vintagee and the chat says where.
            string dir = VintageEModSystem.DataFolder(sapi);
            string dumpAnswer = RunCommand("/emc dump");
            Check(File.Exists(Path.Combine(dir, "emc-values.csv")) && dumpAnswer.Contains(dir), "/emc dump writes ModData/vintagee/emc-values.csv and says where: " + dumpAnswer);
            string loopAnswer = RunCommand("/emc loop");
            Check(File.Exists(Path.Combine(dir, "emc-loops.txt")) && loopAnswer.Contains("emc-loops.txt"), "/emc loop writes emc-loops.txt: " + loopAnswer.Split('\n')[0]);
            Check(dir.Replace('\\', '/').Contains("ModData/vintagee"), "data folder is ModData/vintagee: " + dir);
        }

        /// <summary>Keeps what the game's reader of formatting tags complains about.</summary>
        sealed class TagComplaints : LoggerBase
        {
            public readonly List<string> Errors = new List<string>();

            protected override void LogImpl(EnumLogType logType, string format, params object[] args)
            {
                if (logType == EnumLogType.Error) Errors.Add(format);
            }
        }

        void CheckChatSafe()
        {
            // Chat reads command answers as VTML; "A -> B" and "<value>" broke it, so the answer showed nothing.
            // (The first line was the text "loop-header" once. Nothing showed it any more, and Vintage Doctor
            // rightly listed it as a text with a formatting tag out of place.)
            string raw = "1 value loop(s). A -> B means A is only made from B, so none of them can get a value:\n1. game:a -> game:b -> game:a  /emc set <value>";
            // Read with a logger of the test's own: the game's reader writes an error for each stray ">", and
            // with the server's logger those were three errors about formatting tags in the test server's log.
            var quiet = new TagComplaints();
            bool rawBroken = VtmlParser.Tokenize(quiet, raw).Any(t => !(t is VtmlTextToken));
            bool safeClean = VtmlParser.Tokenize(quiet, EmcCommands.ChatSafe(raw)).All(t => t is VtmlTextToken);
            Check(rawBroken && safeClean, $"/emc answers are escaped for the chat's markup (unescaped breaks: {rawBroken}, escaped is plain text: {safeClean})");
        }

        void CheckReset()
        {
            // Resetting settings.
            double defaultRange = new VintageEConfig().TableUseRange, adminRange = mod.Config.TableUseRange;
            try
            {
                RunCommand("/emc configure TableUseRange 13");
                string reset = RunCommand("/emc configure TableUseRange default");
                Check(Math.Abs(mod.Config.TableUseRange - defaultRange) < 1e-9, "/emc configure <setting> default resets it: " + reset);
            }
            finally
            {
                // The admin's own value, not the default, is what stays in the settings file.
                if (Math.Abs(adminRange - defaultRange) > 1e-9) RunCommand("/emc configure TableUseRange " + adminRange.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            Check(ConfigureCommand.DefaultTexts().Length == ConfigureCommand.Snapshot(mod.Config).names.Length, "every setting has a default for the window");
        }

        void CheckLookChoices()
        {
            // Look is a drop-down in the window; typed, it only takes its choices.
            Check(ConfigureCommand.KindOf(ConfigureCommand.Field("Look")) == "choice" && ConfigureCommand.ChoicesOf("Look")?.Length == 3, "Look is a drop-down of its three choices");
            string lookBefore = mod.Config.Look;
            try
            {
                string bad = RunCommand("/emc configure Look banana");
                Check(mod.Config.Look == lookBefore, "/emc configure Look refuses a word that isn't a choice: " + bad);
                RunCommand("/emc configure Look middle");
                Check(mod.Config.Look == ProjectELook.LookMiddle, "/emc configure Look middle sets Middle: " + mod.Config.Look);
                ConfigureCommand.SetFromText(mod, "Look", "Original", "en");
                Check(mod.Config.Look == ProjectELook.LookOriginal, "the window's drop-down value Original is saved: " + mod.Config.Look);
            }
            finally { RunCommand("/emc configure Look " + lookBefore); }
            Check(mod.Config.Look == lookBefore, "Look put back to " + lookBefore);
        }
    }
}
