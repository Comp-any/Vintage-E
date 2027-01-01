using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace VintageE
{
    /// <summary>
    /// 1.29.11: no text of Vintage-E's holds something the game takes for a formatting tag. Vintage Doctor 1.12.1
    /// reported "vintagee:diag-compat-disabled-fix: &lt;name&gt; is opened and never closed" for errors about
    /// formatting tags in a player's log. The game reads chat, tooltips, the handbook and its own command help as
    /// formatted text, so a placeholder written in angle brackets is a tag to it, one that is still open when the
    /// formatting the game puts around the text closes. 28 texts, the usage lines of /emc help and two command
    /// descriptions were written that way. A placeholder is ‹name› now (single angle quotes), which means nothing to
    /// the game and needs no escaping anywhere.
    ///
    /// The check uses the game's own reader (VtmlParser.Tokenize) with a logger that keeps what it complains about.
    /// </summary>
    public sealed class LangTagTests : VeTest
    {
        LangTagTests(Ctx c) : base(c) { }

        [QuickTest] static void ReportedTextHasNoFormattingTag(Ctx c) => new LangTagTests(c).CheckReportedText();
        [QuickTest] static void EveryLangTextReadsWithoutTags(Ctx c) => new LangTagTests(c).CheckEveryText();
        [QuickTest] static void CommandHelpReadsWithoutTags(Ctx c) => new LangTagTests(c).CheckCommandHelp();
        [QuickTest] static void QuotedLogLinesReadWithoutTags(Ctx c) => new LangTagTests(c).CheckQuotedLines();

        /// <summary>Keeps the errors the game's reader of formatting tags would have written to the log.</summary>
        sealed class TagComplaints : LoggerBase
        {
            public readonly List<string> Errors = new List<string>();

            protected override void LogImpl(EnumLogType logType, string format, params object[] args)
            {
                if (logType == EnumLogType.Error) Errors.Add(format);
            }
        }

        /// <summary>The tags the game turns into something (VtmlUtil.Richtextify, game 1.22.7).</summary>
        static readonly HashSet<string> GameTags = new HashSet<string> { "a", "br", "clear", "code", "font", "hk", "hotkey", "i", "icon", "itemstack", "strong" };

        /// <summary>
        /// What goes wrong when the game shows this text as formatted text inside formatting of its own (chat puts a
        /// font tag around a command's answer and around a notification): the errors it would log, and whatever it
        /// took for a tag that is none. Empty when the text is fine.
        /// </summary>
        internal static List<string> TagProblems(string text)
        {
            var complaints = new TagComplaints();
            VtmlToken[] tokens = VtmlParser.Tokenize(complaints, "<font color=\"#CCe0cfbb\">" + (text ?? "") + "</font>");
            var problems = new List<string>(complaints.Errors);
            void Walk(IEnumerable<VtmlToken> list)
            {
                foreach (VtmlToken token in list)
                {
                    if (!(token is VtmlTagToken tag)) continue;
                    if (!GameTags.Contains(tag.Name ?? "")) problems.Add("<" + tag.Name + "> is read as a formatting tag and is none");
                    if (tag.ChildElements != null) Walk(tag.ChildElements);
                }
            }
            Walk(tokens);
            return problems;
        }
        const string open = "‹", close = "›";

        /// <summary>A command as the server's console runs it, and its answer.</summary>
        internal static string RunCommand(ICoreServerAPI sapi, string line)
        {
            string answer = null;
            var args = new TextCommandCallingArgs
            {
                Caller = new Caller { Type = EnumCallerType.Console, CallerRole = "admin", CallerPrivileges = new[] { "*" }, FromChatGroupId = GlobalConstants.ConsoleGroup }
            };
            sapi.ChatCommands.ExecuteUnparsed(line, args, r => answer = r.StatusMessage + " [" + r.Status + "]");
            return answer ?? "(no answer)";
        }

        void CheckReportedText()
        {
            // The text Vintage Doctor named, as it was and as it is.
            List<string> before = TagProblems("Switch them back on in /emc compat, or with /emc compat enable <name>.");
            string now = Lang.GetL("en", "vintagee:diag-compat-disabled-fix");
            Check(before.Any(p => p.Contains("<name> should be closed first")) && TagProblems(now).Count == 0 && now.Contains(open + "name" + close),
                "the text Vintage Doctor reported made the game's error as it was (" + (before.FirstOrDefault() ?? "no error") + ") and makes none now: " + now);
        }

        void CheckEveryText()
        {
            // Every text of the lang file, read the way the game reads it.
            int texts = 0, placeholders = 0, wrong = 0;
            var examples = new List<string>();
            JObject lang = null;
            try { lang = JObject.Parse(sapi.Assets.TryGet(new AssetLocation("vintagee", "lang/en.json"))?.ToText() ?? "{}"); }
            catch (Exception e) { examples.Add("the lang file could not be read: " + e.Message); }
            foreach (JProperty entry in lang?.Properties() ?? Enumerable.Empty<JProperty>())
            {
                if (entry.Value.Type != JTokenType.String) continue;
                string text = (string)entry.Value;
                texts++;
                if (text.Contains(open)) placeholders++;
                List<string> problems = TagProblems(text);
                if (problems.Count == 0) continue;
                wrong++;
                if (examples.Count < 6) examples.Add(entry.Name + ": " + problems[0]);
            }
            Check(texts > 2000 && wrong == 0 && placeholders >= 28,
                $"none of Vintage-E's {texts} texts makes the game log an error about formatting tags or holds a placeholder it takes for a tag ({placeholders} texts with {open}placeholders{close}; wrong: {wrong}" + (examples.Count > 0 ? ": " + string.Join("; ", examples) : "") + ")");
        }

        void CheckCommandHelp()
        {
            // The descriptions the game puts into its own help (/help emc, the command handbook), for every /emc command.
            var seen = new HashSet<IChatCommand>();
            var commandProblems = new List<string>();
            int described = 0;
            void WalkCommand(IChatCommand command)
            {
                if (command == null || !seen.Add(command)) return;
                foreach (string text in new[] { command.Description, command.AdditionalInformation }.Concat(command.Examples ?? new string[0]))
                {
                    if (string.IsNullOrEmpty(text)) continue;
                    described++;
                    List<string> problems = TagProblems(text);
                    if (problems.Count > 0) commandProblems.Add(command.FullName + ": " + problems[0]);
                }
                foreach (IChatCommand sub in command.AllSubcommands?.Values.ToList() ?? new List<IChatCommand>()) WalkCommand(sub);
            }
            WalkCommand(sapi.ChatCommands.Get("emc"));
            // And that help as the game builds it. What the game adds around the descriptions is its own; it is read
            // here too, so a problem in it would show, and be told apart by its place.
            string help = RunCommand(sapi, "/help emc"), helpCompat = RunCommand(sapi, "/help emc compat");
            List<string> helpProblems = TagProblems(help).Concat(TagProblems(helpCompat)).ToList();
            Check(described >= 25 && commandProblems.Count == 0 && helpProblems.Count == 0,
                $"the game's own help for /emc ({seen.Count} commands, {described} descriptions) has no formatting tag out of place (descriptions: {(commandProblems.Count == 0 ? "none" : string.Join("; ", commandProblems.Take(4)))}; /help emc and /help emc compat as the game builds them: {(helpProblems.Count == 0 ? "none" : string.Join("; ", helpProblems.Take(4)))}; the compat help names {open}name{close}: {helpCompat.Contains(open + "name" + close)})");

            // /emc help: plain for the console, and still right once made safe for chat.
            string emcHelp = RunCommand(sapi, "/emc help");
            bool plain = emcHelp.Replace("<strong>", "").Replace("</strong>", "").IndexOfAny(new[] { '<', '>' }) < 0;
            Check(plain && TagProblems(EmcCommands.ChatSafe(emcHelp)).Count == 0 && emcHelp.Contains("/emc set " + open + "value" + close) && emcHelp.Contains("/emc compat disable|enable " + open + "name" + close),
                $"/emc help writes its placeholders as {open}value{close}: nothing but its bold tags for the game to read (plain: {plain})");
        }

        void CheckQuotedLines()
        {
            // What stands in for an address, a user folder and an id in a log line the doctor quotes.
            string quoted = EmcDiagnose.Anonymise("5.12.2026 01:02:03 [Error] 192.168.1.20:42420 /home/sam/.config/VintagestoryData/Mods aBcDeFgHiJkLmNoPqRsT12345");
            Check(quoted.Contains(open + "address" + close) && quoted.Contains("/home/" + open + "user" + close) && quoted.Contains(open + "id" + close)
                    && quoted.IndexOfAny(new[] { '<', '>' }) < 0 && !quoted.Contains("192.168") && !quoted.Contains("sam") && TagProblems(quoted).Count == 0,
                "a log line the doctor quotes has its address, user folder and id taken out, with no < or > put in: " + quoted);

            // Vintage-E's own windows draw text as it is; where the font lacks the new characters they show < and >.
            string usage = "/emc set " + open + "value" + close;
            Check(Glyphs.Safe(usage, _ => false) == "/emc set <value>" && ReferenceEquals(Glyphs.Safe(usage, _ => true), usage),
                "in Vintage-E's own windows a font without " + open + " " + close + " shows < and > instead (they draw text as it is, so nothing reads those as tags)");
        }
    }
}
