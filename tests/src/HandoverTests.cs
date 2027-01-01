using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;

namespace VintageE
{
    /// <summary>What the tests of the doctor's handover share: a question as Vintage Doctor asks it, and how a page is read.</summary>
    public abstract class DoctorTest : VeTest
    {
        protected DoctorTest(Ctx c) : base(c) { }

        protected static string[] Texts(ITreeAttribute tree) => (tree?["texts"] as StringArrayAttribute)?.value ?? Array.Empty<string>();

        /// <summary>A question as Vintage Doctor puts it on the event bus, from the server's console.</summary>
        protected static ITreeAttribute DoctorAsks(string topic, string argument, string request = null)
        {
            var tree = new TreeAttribute();
            tree.SetString("side", "server");
            tree.SetString("topic", topic);
            tree.SetString("argument", argument ?? "");
            tree.SetString("language", "en");
            tree.SetString("player", "");
            if (request != null) tree.SetString("request", request);
            return tree;
        }

        protected static ITreeAttribute DoctorFixes(string id, string argument, string request)
        {
            ITreeAttribute tree = DoctorAsks("", argument, request);
            tree.SetString("id", id);
            return tree;
        }

        /// <summary>Every link in a page is one Vintage Doctor knows: {{open|...}} or {{fix|...}} with four parts, and [[item:...]] or [[block:...]].</summary>
        protected static bool LinksAreTheDoctors(IEnumerable<string> texts, out string bad)
        {
            bad = null;
            foreach (string t in texts)
            {
                string rest = Regex.Replace(t, @"\{\{(open|fix|copy)\|[^|{}]*\|[^|{}]*\|[^{}|]*\}\}", "");
                rest = Regex.Replace(rest, @"\[\[(item|block):[^\[\]]+\]\]", "");
                if (rest.Contains("{{") || rest.Contains("[[")) { bad = t; return false; }
            }
            return true;
        }
    }

    /// <summary>
    /// The doctor handed over to the mod Vintage Doctor (1.26.0, <see cref="DoctorBridge"/>): the bridge is asked directly, the way
    /// Vintage Doctor asks over the event bus, so it needs no Vintage Doctor. What comes later, and Vintage Doctor's own command: DoctorPageTests.
    /// </summary>
    public sealed class HandoverTests : DoctorTest
    {
        HandoverTests(Ctx c) : base(c) { }

        [QuickTest] static void DoctorVersionAndLinks(Ctx c) => new HandoverTests(c).CheckLinks();
        [QuickTest] static void DoctorCheckupHandedOver(Ctx c) => new HandoverTests(c).CheckCheckup();
        [QuickTest] static void DoctorEveryPageHandedOver(Ctx c) => new HandoverTests(c).CheckEveryPage();
        [QuickTest] static void DoctorTopicsAndCards(Ctx c) => new HandoverTests(c).CheckCards();
        [QuickTest] static void DoctorPageAtOnce(Ctx c) => new HandoverTests(c).CheckPageAtOnce();
        [QuickTest] static void DoctorFixesAtOnce(Ctx c) => new HandoverTests(c).CheckFixes();

        void CheckLinks()
        {
            Check(DoctorBridge.AtLeast("1.2.0", 1, 2) && DoctorBridge.AtLeast("v1.10.3-rc.1", 1, 2) && DoctorBridge.AtLeast("2.0", 1, 2) && !DoctorBridge.AtLeast("1.1.9", 1, 2)
                && !DoctorBridge.AtLeast(null, 1, 2) && !DoctorBridge.AtLeast("soon", 1, 2), "handover: a Vintage Doctor new enough to take the doctor over (1.2.0) is told from an older one");

            // The links of a report, turned into Vintage Doctor's.
            string converted = DoctorBridge.Convert("See [[i:game:ingot-copper]] and [[b:game:anvil-copper]] {{fix-pin|i:game:ingot-copper;item;game:ingot-copper|Pin it}} "
                + "{{setvalue|i:game:stick|Set it}} {{item|game:stick|Its page}} {{overview||Back}} {{log||The log}} {{startup||Start-up}} {{mods||Mods}}");
            Check(converted == "See [[item:game:ingot-copper]] and [[block:game:anvil-copper]] {{fix|vintagee:pin|i:game:ingot-copper|Pin it}} "
                + "{{fix|c:bus:vintagee:setvalue|i:game:stick|Set it}} {{open|emc|item game:stick|Its page}} {{open|emc||Back}} {{open|log|vintagee|The log}} {{open|startup||Start-up}} {{open|emc|mods|Mods}}",
                "handover: a report's links become Vintage Doctor's (" + converted + ")");
            Check(DoctorBridge.Convert("plain words, 1 {2} three") == "plain words, 1 {2} three" && DoctorBridge.Convert(null) == "", "handover: a line without links is left as it is");

            // 1.29.14: Vintage Doctor's window takes every button out of a line (and can hide them all), so a link
            // that is part of a sentence leaves its label as words. Seen in a player's game: the check-up's lines for
            // mods with few values read ": 6 of 54 valued (11.1%)", with the mod's name gone.
            string modLine = DoctorBridge.Convert("{{mod|somemod|Some Mod (somemod)}}: 6 of 54 valued (11.1%)");
            string either = DoctorBridge.Convert("Pin it with {{item|game:stick|its page}} or {{mods||the list of mods}}");
            string runsIn = DoctorBridge.Convert("For why, see {{mods||the list of mods}}");
            string after = DoctorBridge.Convert("It has no value. {{trace|game:stick|Trace it}} {{mods||Mods}}");
            string afterColon = DoctorBridge.Convert("→ To fix it: {{fix-pin|i:game:stick;item;game:stick|Pin it}}");
            string row = DoctorBridge.Convert("{{mapping||Mapping}} · {{mods||Mods}}");
            string named = DoctorBridge.Convert("{{item|game:stick|Stick}} is made from [[i:game:log-placed-oak-ud]] {{trace|game:stick|Trace it}}");
            string copy = DoctorBridge.Convert("{{copy|some words to copy|Copy this warning}} then words");
            bool sentences = modLine == "Some Mod (somemod): 6 of 54 valued (11.1%) {{open|emc|mod somemod|Some Mod (somemod)}}"
                && either == "Pin it with its page or the list of mods {{open|emc|item game:stick|its page}} {{open|emc|mods|the list of mods}}"
                && runsIn == "For why, see the list of mods {{open|emc|mods|the list of mods}}"
                && after == "It has no value. {{open|emc|trace game:stick|Trace it}} {{open|emc|mods|Mods}}"
                && afterColon == "→ To fix it: {{fix|vintagee:pin|i:game:stick|Pin it}}"
                && row == "{{open|emc|mapping|Mapping}} · {{open|emc|mods|Mods}}"
                && named == "Stick is made from [[item:game:log-placed-oak-ud]] {{open|emc|trace game:stick|Trace it}} {{open|emc|item game:stick|Stick}}"
                && copy == "{{copy|some words to copy||Copy this warning}} then words";
            // 1.29.16: a row of links with commas between them is a row of buttons, all of it.
            string commas = DoctorBridge.Convert("{{item|game:stick|Stick}}, {{item|game:flint|Flint}}, {{mods||Mods}}");
            string listed = DoctorBridge.Convert("Used in: {{item|game:stick|Stick}}, {{item|game:flint|Flint}}");
            bool rows = commas == "{{open|emc|item game:stick|Stick}}, {{open|emc|item game:flint|Flint}}, {{open|emc|mods|Mods}}"
                && listed == "Used in: {{open|emc|item game:stick|Stick}}, {{open|emc|item game:flint|Flint}}";
            Check(rows, "handover: links listed with commas between them are all buttons, none of them left as words" + (rows ? "" : " (" + commas + " // " + listed + ")"));
            Check(sentences, "handover: a link inside a sentence leaves its words in the line, with its button after it; a link after a sentence, a colon or in a row of links is a button as before"
                + (sentences ? "" : " (" + string.Join(" // ", modLine, either, runsIn, after, afterColon, row, named, copy) + ")"));
            DoctorBridge.Split("item game:ingot-copper", out string action, out string arg);
            DoctorBridge.Split("  ", out string noAction, out string noArg);
            Check(action == "item" && arg == "game:ingot-copper" && noAction == "" && noArg == "" && DoctorBridge.Join("item", "game:ingot-copper") == "item game:ingot-copper"
                && DoctorBridge.Join("overview", "") == "" && DoctorBridge.Join("", null) == "", "handover: a page's argument is the doctor's action and what it is about");
        }

        void CheckCheckup()
        {
            // The check-up as Vintage-E's own window shows it, and as it is handed over.
            EmcReport own = EmcDiagnose.Run(mod, sapi, null, "en", "", "", null);
            EmcReport handed = EmcDiagnose.Run(mod, sapi, null, "en", "", "", null, null, null, handover: true);
            int ownStartup = own.Lines.Count(l => l.Text.Contains("{{startup|")), handedStartup = handed.Lines.Count(l => l.Text.Contains("{{startup|")), handedLog = handed.Lines.Count(l => l.Text.StartsWith("{{log|", StringComparison.Ordinal));
            string startupClean = Lang.GetL("en", "vintagee:diag-startup-clean");
            Check(ownStartup <= 1 && handedStartup == 1 && handedLog == 1 && handed.Lines.Count >= 5 && !handed.Lines.Any(l => l.Text.Contains(startupClean)),
                $"handover: handed over, the check-up leaves the log and other mods' start-up to Vintage Doctor, with one link to each ({handed.Lines.Count} lines, {own.Lines.Count} in Vintage-E's own; start-up links {handedStartup} and {ownStartup}, log links {handedLog})");
            string logClean = Lang.GetL("en", "vintagee:diag-log-clean");
            Check(!handed.Lines.Any(l => l.Text.Contains(logClean)), "handover: the log's own card isn't in the handed-over check-up");

            var written = new TreeAttribute();
            DoctorBridge.Write(handed, written);
            string[] texts = Texts(written);
            byte[] styles = written.GetBytes("styles", null), indents = written.GetBytes("indents", null);
            bool links = LinksAreTheDoctors(texts, out string badLine);
            Check(texts.Length == handed.Lines.Count && styles != null && indents != null && styles.Length == texts.Length && indents.Length == texts.Length && links
                && texts.Any(t => t.Contains("{{open|emc|mods|")) && texts.Any(t => t.Contains("{{open|log|vintagee|")) && texts.Any(t => t.Contains("{{open|startup||"))
                && styles.Contains((byte)EmcLineStyle.Heading) && styles.Contains((byte)EmcLineStyle.Check),
                "handover: a whole report is written the way Vintage Doctor reads a page: " + texts.Length + " lines with styles and indents, every link one of its own" + (badLine != null ? " (not this one: " + badLine + ")" : ""));
        }

        void CheckEveryPage()
        {
            // Every page the doctor has, handed over: built, and every link in it one Vintage Doctor knows.
            int pages = 0;
            string firstBad = null;
            foreach (var (a, b) in new[] { ("mapping", ""), ("mods", ""), ("item", "game:ingot-copper"), ("item", "game:nosuchitem"), ("checks", ""), ("health", ""), ("machines", ""), ("emccraft", ""),
                ("methods", ""), ("symptom", ""), ("novalue", ""), ("watch", ""), ("players", ""), ("changes", ""), ("clean", ""), ("bugreport", ""), ("client", ""), ("trace", "game:ingot-copper"), ("short", "") })
            {
                try
                {
                    var tree = new TreeAttribute();
                    DoctorBridge.Write(EmcDiagnose.Run(mod, sapi, null, "en", a, b, null, null, null, handover: true), tree);
                    bool fine = LinksAreTheDoctors(Texts(tree), out string bad);
                    if (Texts(tree).Length >= 2 && fine) pages++;
                    else firstBad ??= a + " " + b + ": " + (bad ?? Texts(tree).Length + " lines");
                }
                catch (Exception e) { firstBad ??= a + " " + b + " threw " + e.Message; }
            }
            Check(firstBad == null, "handover: every page of the doctor can be handed over (" + pages + " tried" + (firstBad != null ? "; not " + firstBad : "") + ")");

            // The same pages as Vintage Doctor's window shows them with its buttons hidden: every button taken out of
            // its line. No line may be left starting with a mark that belonged after a name (": 6 of 54 valued").
            int seenLines = 0, wordsAfter = 0, runsInto = 0, alone = 0;
            var afterSamples = new List<string>();
            var intoSamples = new List<string>();
            string headless = null;
            var doctorsButton = new Regex(@"\{\{(open|fix|url|copy|folder)\|([^|{}]*)\|([^|{}]*)\|([^{}|]*)\}\}");
            foreach (var (a, b) in new[] { ("", ""), ("mapping", ""), ("mods", ""), ("item", "game:ingot-copper"), ("checks", ""), ("health", ""), ("machines", ""), ("emccraft", ""), ("methods", ""),
                ("novalue", ""), ("players", ""), ("changes", ""), ("confidence", ""), ("trace", "game:ingot-copper"), ("mod", "game"), ("short", "") })
            {
                try
                {
                    foreach (EmcReportLine l in EmcDiagnose.Run(mod, sapi, null, "en", a, b, null, null, null, handover: true).Lines)
                    {
                        if (string.IsNullOrEmpty(l.Text) || l.Text.IndexOf("{{", StringComparison.Ordinal) < 0) continue;
                        string doctors = DoctorBridge.Convert(l.Text);
                        string shown = doctorsButton.Replace(doctors, "").Trim();
                        seenLines++;
                        // Which links kept their words, and why: listed in the results, to see the rule at work.
                        foreach (Match m in EmcReport.ActionToken.Matches(l.Text))
                        {
                            if (m.Groups[1].Value == EmcReport.CopyAction) continue;
                            if (DoctorBridge.WordsAfter(l.Text, m.Index + m.Length)) { wordsAfter++; if (afterSamples.Count < 6) afterSamples.Add(shown.Length > 110 ? shown.Substring(0, 110) : shown); }
                            else if (DoctorBridge.RunsInto(l.Text, m.Index)) { runsInto++; if (intoSamples.Count < 14 && !intoSamples.Contains(shown.Length > 110 ? shown.Substring(0, 110) : shown)) intoSamples.Add(shown.Length > 110 ? shown.Substring(0, 110) : shown); }
                            else alone++;
                        }
                        if (shown.Length > 0 && (shown[0] == ':' || shown[0] == ',' || shown[0] == ';' || shown[0] == ')' || shown[0] == '.')) headless ??= (a + " " + b).Trim() + ": \"" + (shown.Length > 80 ? shown.Substring(0, 80) : shown) + "\" from \"" + (l.Text.Length > 120 ? l.Text.Substring(0, 120) : l.Text) + "\"";
                    }
                }
                catch (Exception e) { headless ??= a + " " + b + " threw " + e.Message; }
            }
            Line($"  links in those lines: {wordsAfter} with words after them, {runsInto} that the words before run into, {alone} standing alone (buttons as before)");
            foreach (string sample in afterSamples) Line("    words after: " + sample);
            foreach (string sample in intoSamples) Line("    run into: " + sample);
            Check(headless == null && seenLines > 20, "handover: with Vintage Doctor's buttons hidden, no line of any page is left without the name it began with (" + seenLines + " lines with links looked at" + (headless == null ? "" : "; not " + headless) + ")");
        }

        void CheckCards()
        {
            EnumHandling handling = EnumHandling.PassThrough;
            // The bridge, asked the way Vintage Doctor asks.
            DoctorBridge handoverBridge = DoctorBridge.ForTest(mod, sapi);
            ITreeAttribute which = DoctorAsks("", "");
            handoverBridge.OnTopics(DoctorBridge.TopicsEvent, ref handling, which);
            ITreeAttribute emc = (which["topics"] as ITreeAttribute)?[DoctorBridge.Topic] as ITreeAttribute;
            string question = emc?.GetString("question");
            Check(emc != null && emc.GetString("mod") == VintageEModSystem.ModId && emc.GetBool("ownHeadings") && question != null && question.IndexOf(' ') < 0
                && Lang.GetL("en", question) != question, "handover: the EMC page is offered, with its question as a text Vintage Doctor can translate (" + question + ")");
            ITreeAttribute clientSide = DoctorAsks("", "");
            clientSide.SetString("side", "client");
            handoverBridge.OnTopics(DoctorBridge.TopicsEvent, ref handling, clientSide);
            Check(clientSide["topics"] == null, "handover: the page is the server's; a player's own side offers nothing in its place");

            ITreeAttribute checkup = DoctorAsks("overview", "");
            handoverBridge.OnCollect(DoctorBridge.CollectEvent, ref handling, checkup);
            ITreeAttribute card = (checkup["results"] as ITreeAttribute)?[DoctorBridge.FixPrefix + "checkup"] as ITreeAttribute;
            Check(card != null && card.GetString("link") == DoctorBridge.Topic && !string.IsNullOrEmpty(card.GetString("title")) && card.GetString("level") == (mod.CheckupProblems > 0 ? "warning" : "ok"),
                "handover: a card for Vintage Doctor's check-up, with a link to the EMC pages (" + card?.GetString("level") + ": " + card?.GetString("title") + ")");
            ITreeAttribute othersPage = DoctorAsks("mod", "game");
            othersPage.SetString("mod", "game");
            handoverBridge.OnCollect(DoctorBridge.CollectEvent, ref handling, othersPage);
            Check(othersPage["results"] == null, "handover: nothing on another mod's page");

            ITreeAttribute copper = DoctorAsks("item", "game:ingot-copper");
            copper.SetString("subject", "item:game:ingot-copper");
            handoverBridge.OnAbout(DoctorBridge.AboutEvent, ref handling, copper);
            ITreeAttribute worth = (copper["results"] as ITreeAttribute)?[DoctorBridge.FixPrefix + "value"] as ITreeAttribute;
            Check(worth != null && worth.GetString("title") == "Worth 128 EMC" && worth.GetString("link") == DoctorBridge.Topic && worth.GetString("linkArgument") == "item game:ingot-copper",
                "handover: a card on Vintage Doctor's page about an item says what it is worth (" + worth?.GetString("title") + ")");
            ITreeAttribute trader = DoctorAsks("item", "");
            trader.SetString("subject", "item:game:creature-trader-female-artisan-cold");
            handoverBridge.OnAbout(DoctorBridge.AboutEvent, ref handling, trader);
            ITreeAttribute noValue = (trader["results"] as ITreeAttribute)?[DoctorBridge.FixPrefix + "value"] as ITreeAttribute;
            ITreeAttribute nothing = DoctorAsks("item", "");
            nothing.SetString("subject", "item:game:nosuchitem");
            handoverBridge.OnAbout(DoctorBridge.AboutEvent, ref handling, nothing);
            Check((noValue == null || noValue.GetString("title") == Lang.GetL("en", "vintagee:doctor-about-novalue")) && nothing["results"] == null,
                "handover: something without a value says so, and something that doesn't exist gets no card (" + (noValue?.GetString("title") ?? "the trader item isn't in this game") + ")");
        }

        void CheckPageAtOnce()
        {
            EnumHandling handling = EnumHandling.PassThrough;
            DoctorBridge handoverBridge = DoctorBridge.ForTest(mod, sapi);
            // A page that reads blocks comes at once; one that is worked out off the game thread comes later (DoctorPageTests).
            ITreeAttribute live = DoctorAsks(DoctorBridge.Topic, "machines", "vintagee-selftest-live");
            handoverBridge.OnPage(DoctorBridge.PageEvent, ref handling, live);
            Check(!live.GetBool("later") && Texts(live).Length >= 2 && LinksAreTheDoctors(Texts(live), out _), "handover: a page that reads the world is there at once (" + Texts(live).Length + " lines)");
            ITreeAttribute notOurs = DoctorAsks("someone-elses-page", "");
            handoverBridge.OnPage(DoctorBridge.PageEvent, ref handling, notOurs);
            Check(Texts(notOurs).Length == 0 && !notOurs.GetBool("later"), "handover: another mod's page is left alone");
        }

        void CheckFixes()
        {
            EnumHandling handling = EnumHandling.PassThrough;
            DoctorBridge handoverBridge = DoctorBridge.ForTest(mod, sapi);
            ITreeAttribute fix = DoctorFixes(DoctorBridge.FixPrefix + "clearwatch", "", "vintagee-selftest-fix-now");
            handoverBridge.OnFix(DoctorBridge.FixEvent, ref handling, fix);
            Check(fix.GetString("result") == Lang.GetL("en", "vintagee:diag-done-clearwatch") && !fix.GetBool("failed") && !fix.GetBool("later"), "handover: a fix runs and says what it did (" + fix.GetString("result") + ")");
            ITreeAttribute othersFix = DoctorFixes("othermod:something", "", "vintagee-selftest-fix-other");
            handoverBridge.OnFix(DoctorBridge.FixEvent, ref handling, othersFix);
            Check(othersFix.GetString("result") == null, "handover: another mod's fix is left alone");
            var failed = new TreeAttribute();
            DoctorBridge.SetResult(failed, "⚠ That didn't work");
            var worked = new TreeAttribute();
            DoctorBridge.SetResult(worked, "Done");
            Check(failed.GetString("result") == "That didn't work" && failed.GetBool("failed") && worked.GetString("result") == "Done" && !worked.GetBool("failed"),
                "handover: a fix that didn't work is passed on as failed, without the mark Vintage Doctor adds itself");

            bool installed = DoctorBridge.Installed(sapi);
            Check((mod.Doctor != null) == installed && sapi.World.Config.GetBool(DoctorBridge.WorldKey, false) == installed,
                "handover: on when Vintage Doctor is installed and off when it isn't, and players' games are told through the world's settings (installed here: " + installed + ")");
        }
    }
}
