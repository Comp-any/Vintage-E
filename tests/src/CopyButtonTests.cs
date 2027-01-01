using System;
using System.Linq;
using System.Text.RegularExpressions;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;

namespace VintageE
{
    /// <summary>
    /// The copy button under each finding (1.26.7): which findings get one, what it holds, that it stays out of
    /// text for files and the console, and that the bridge writes it the way Vintage Doctor reads a copy button.
    /// </summary>
    public sealed class CopyButtonTests : DoctorTest
    {
        CopyButtonTests(Ctx c) : base(c) { }

        [QuickTest] static void CopyButtonUnderAFinding(Ctx c) => new CopyButtonTests(c).CheckButtons();
        [QuickTest] static void CopyButtonsOnEveryPage(Ctx c) => new CopyButtonTests(c).CheckPages();

        static bool IsCopy(EmcReportLine l) => l.Text.StartsWith("{{" + EmcReport.CopyAction + "|", StringComparison.Ordinal);

        static string Said(bool? copyButtons) => copyButtons == null ? "as usual" : copyButtons.Value ? "with" : "without";

        void CheckButtons()
        {
            Item copper = sapi.World.GetItem(new AssetLocation("game:ingot-copper"));
            string copperRef = EmcReport.Ref(copper), copperName = EmcExplain.NameOf(copper) + " (game:ingot-copper)";
            var r = new EmcReport { Kind = EmcReport.DiagnoseKind, Key = "machines|" };
            r.Section("Machines here");
            r.Add("✓ Nothing wrong with the furnaces", EmcLineStyle.Check);
            r.Add("All three were looked at.", EmcLineStyle.Note, 1);
            r.Add("⚠ The collector at 1, 2, 3 makes nothing {{machines||Look again}}", EmcLineStyle.Check);
            r.Add("It holds " + copperRef + " and a | bar {curly}", EmcLineStyle.Note, 1);
            r.Add("→ Give it light {{fix-light|here|Do it}}", EmcLineStyle.Text, 1);
            r.Add(EmcDiagnose.ProblemMark + " A patch failed", EmcLineStyle.Check);
            r.Add("• Just so you know", EmcLineStyle.Check);
            r.Add("• Pick one", EmcLineStyle.Check);
            r.Add("{{mods||The mods}} {{health||Health}}", EmcLineStyle.Text, 1);
            r.Add("• Three things", EmcLineStyle.Check);
            r.Add("one of them", EmcLineStyle.Note, 1);
            r.Add("A plain line", EmcLineStyle.Text);
            int linesBefore = r.Lines.Count;
            string plainBefore = r.PlainText(sapi.World);
            int added = EmcDiagnose.AddCopyButtons(mod, sapi, "en", r);
            int At(string start) => r.Lines.FindIndex(l => l.Text.StartsWith(start, StringComparison.Ordinal));
            int warn = At("⚠"), problem = At(EmcDiagnose.ProblemMark), three = At("• Three");
            bool placed = added == 3 && r.Lines.Count == linesBefore + 3 && r.Lines.Count(IsCopy) == 3
                && IsCopy(r.Lines[warn + 3]) && IsCopy(r.Lines[problem + 1]) && IsCopy(r.Lines[three + 2])
                && r.Lines.Where(IsCopy).All(l => l.Indent == 1 && l.Style == EmcLineStyle.Text);
            Check(placed, $"a copy button comes after each warning and problem and each note with something written behind it, and after nothing else ({added} added: a pass, a bare note and a note that is only buttons get none)");

            Match own = warn < 0 || warn + 3 >= r.Lines.Count ? Match.Empty : EmcReport.ActionToken.Match(r.Lines[warn + 3].Text);
            string text = own.Groups[2].Value, label = own.Groups[3].Value;
            string[] wanted =
            {
                "Vintage-E " + mod.Version + ", Vintage Story " + GameVersion.ShortGameVersion, "/emc diagnose machines", "\"Machines here\"",
                "Warning: The collector at 1, 2, 3 makes nothing", "It holds " + copperName + " and a / bar (curly)", "-> Give it light"
            };
            string lacks = wanted.FirstOrDefault(w => !text.Contains(w));
            Check(own.Success && own.Value == r.Lines[warn + 3].Text && own.Groups[1].Value == EmcReport.CopyAction && lacks == null && label == Lang.GetL("en", "vintagee:doctor-copy-warning")
                  && !text.Contains("Look again") && !text.Contains("Do it") && text.IndexOfAny(new[] { '|', '{', '}' }) < 0 && text.Split('\n').Length == 5,
                "a copy button holds its finding ready to paste: versions, the page, the finding, its details with items by name and code, the advice, no buttons" + (lacks != null ? " (missing: " + lacks + ")" : "")
                + " [" + text.Replace("\n", " / ") + "]");

            Check(r.PlainText(sapi.World) == plainBefore && r.Lines.Where(IsCopy).All(l => EmcReport.Plain(sapi.World, l.Text).Length == 0 && EmcReport.OnlyCopy(l.Text)) && !EmcReport.OnlyCopy(r.Lines[warn].Text),
                "the copy buttons are for a window: the report as text (the file, the console, Copy this report) is what it was without them");

            string doctors = DoctorBridge.Convert(own.Value);
            Match theirs = Regex.Match(doctors, @"^\{\{copy\|([^|{}]*)\|\|([^{}|]*)\}\}$");
            Check(theirs.Success && theirs.Groups[1].Value == text && theirs.Groups[2].Value == label,
                "handover: a copy button is written as Vintage Doctor's own, {{copy|text||label}}, with the same text");

            // A finding with more behind it than fits: cut at a whole line, said so, still one whole button.
            var big = new EmcReport { Kind = EmcReport.DiagnoseKind, Key = "|" };
            big.Add("⚠ A long list", EmcLineStyle.Check);
            for (int i = 0; i < 400; i++) big.Add("line " + i + " of the long list, with some words to make it longer", EmcLineStyle.Note, 1);
            EmcDiagnose.AddCopyButtons(mod, sapi, "en", big);
            string bigLine = big.Lines[big.Lines.Count - 1].Text, bigDoctors = DoctorBridge.Convert(bigLine);
            Match bigToken = EmcReport.ActionToken.Match(bigLine);
            Check(bigToken.Success && bigToken.Value == bigLine && bigToken.Groups[2].Value.Length <= EmcDiagnose.CopyTextMax && bigDoctors.Length < 4000
                  && bigToken.Groups[2].Value.EndsWith(Lang.GetL("en", "vintagee:doctor-copy-cut"), StringComparison.Ordinal) && bigToken.Groups[2].Value.Contains("line 0 of") && !bigToken.Groups[2].Value.Contains("line 399 of"),
                $"a finding too long for one button is cut at a whole line and says so ({bigToken.Groups[2].Value.Length} characters; Vintage Doctor cuts a line at 4,000, the button's is {bigDoctors.Length})");

            // A bug report is itself the thing to copy.
            var bug = new EmcReport { Kind = EmcReport.DiagnoseKind, Key = EmcDiagnose.ActionBugReport + "|" };
            bug.Add("⚠ Something", EmcLineStyle.Check);
            Check(EmcDiagnose.AddCopyButtons(mod, sapi, "en", bug) == 0 && bug.Lines.Count == 1, "the bug report page gets no copy buttons");
        }

        void CheckPages()
        {
            // Every page, as a player's window gets it and as Vintage Doctor is handed it.
            int pages = 0, total = 0, longest = 0, onMapping = -1;
            string firstBad = null;
            foreach (var (a, b) in new[] { ("", ""), ("mapping", ""), ("mods", ""), ("item", "game:ingot-copper"), ("item", "game:nosuchitem"), ("checks", ""), ("health", ""), ("machines", ""), ("emccraft", ""),
                ("methods", ""), ("symptom", ""), ("novalue", ""), ("watch", ""), ("players", ""), ("changes", ""), ("clean", ""), ("bugreport", ""), ("client", ""), ("trace", "game:ingot-copper"), ("short", "") })
            {
                try
                {
                    EmcReport page = EmcDiagnose.Run(mod, sapi, null, "en", a, b, null, null, null, handover: true);
                    int before = page.Lines.Count, needing = 0;
                    foreach (EmcReportLine l in page.Lines)
                    {
                        if (l.Style == EmcLineStyle.Check && l.Indent == 0 && (l.Text.StartsWith("⚠", StringComparison.Ordinal) || l.Text.StartsWith(EmcDiagnose.ProblemMark, StringComparison.Ordinal))) needing++;
                    }
                    int buttons = EmcDiagnose.AddCopyButtons(mod, sapi, "en", page);
                    if (a == "mapping") onMapping = buttons;
                    var tree = new TreeAttribute();
                    DoctorBridge.Write(page, tree);
                    string[] texts = Texts(tree);
                    bool fine = LinksAreTheDoctors(texts, out string bad) && page.Lines.Count == before + buttons && page.Lines.Count(IsCopy) == buttons && texts.All(t => t.Length < 4000)
                        && (a == EmcDiagnose.ActionBugReport ? buttons == 0 : buttons >= needing);
                    if (fine) { pages++; total += buttons; longest = Math.Max(longest, texts.Where(t => t.StartsWith("{{copy|", StringComparison.Ordinal)).Select(t => t.Length).DefaultIfEmpty(0).Max()); }
                    else firstBad ??= a + " " + b + ": " + (bad ?? buttons + " buttons for " + needing + " warnings and problems, " + page.Lines.Count + " lines after " + before);
                }
                catch (Exception e) { firstBad ??= a + " " + b + " threw " + e.Message; }
            }
            // Asked for by a player, a page comes with them; from the console (no window) without.
            int forPlayer = EmcDiagnose.Run(mod, sapi, null, "en", "mapping", "", null, null, null, handover: true, copyButtons: true).Lines.Count(IsCopy);
            int forConsole = EmcDiagnose.Run(mod, sapi, null, "en", "mapping", "", null, null, null, handover: true).Lines.Count(IsCopy);
            Check(firstBad == null && total > 0 && forPlayer == onMapping && forConsole == 0, "every page of the doctor with its copy buttons can be handed to Vintage Doctor: each warning and problem has one, every line is under its 4,000 characters; a page for the console has none ("
                + pages + " pages, " + total + " buttons, the longest " + longest + " characters" + (firstBad != null ? "; not " + firstBad : "") + ")");

            // 1.26.9: Vintage Doctor 1.7.0 and newer has its own copy button on every finding, so a page for its window
            // comes without Vintage-E's. The window is the player's: their game's Vintage Doctor decides.
            bool forced = DoctorBridge.TestCopyButtons;
            DoctorBridge.TestCopyButtons = false;
            try
            {
                Check(DoctorBridge.AddsItsOwnCopy("1.7.0") && DoctorBridge.AddsItsOwnCopy("1.10.2") && DoctorBridge.AddsItsOwnCopy("v2.0.0-rc.1")
                      && !DoctorBridge.AddsItsOwnCopy("1.6.2") && !DoctorBridge.AddsItsOwnCopy("") && !DoctorBridge.AddsItsOwnCopy(null) && !DoctorBridge.AddsItsOwnCopy("soon"),
                    "handover: Vintage Doctor from 1.7.0 on is known to add its own copy button to a finding, the ones before it and no doctor at all are not");
                bool? newWindow = DoctorBridge.CopyButtonsFor("1.7.0", "1.6.2"), oldWindow = DoctorBridge.CopyButtonsFor("1.6.2", "1.7.0"),
                    notSaid = DoctorBridge.CopyButtonsFor("", "1.7.0"), notSaidOld = DoctorBridge.CopyButtonsFor(null, "1.6.2"), neither = DoctorBridge.CopyButtonsFor(null, "");
                Check(newWindow == false && oldWindow == null && notSaid == false && notSaidOld == null && neither == null,
                    $"handover: the player's Vintage Doctor decides whether a page gets Vintage-E's copy buttons, and the server's when theirs didn't say (1.7.0 there: {Said(newWindow)}; 1.6.2 there: {Said(oldWindow)}; not said, server 1.7.0: {Said(notSaid)}; not said, server 1.6.2: {Said(notSaidOld)})");
                // As BuildDiagnosis asks for the page, for a player (the test has none: "?? true" is "a player asked").
                int in17 = EmcDiagnose.Run(mod, sapi, null, "en", "mapping", "", null, null, null, handover: true, copyButtons: newWindow ?? true).Lines.Count(IsCopy);
                int in16 = EmcDiagnose.Run(mod, sapi, null, "en", "mapping", "", null, null, null, handover: true, copyButtons: oldWindow ?? true).Lines.Count(IsCopy);
                Check(in17 == 0 && in16 == onMapping && onMapping > 0,
                    $"handover: the mapping page for Vintage Doctor 1.7.0's window has no copy buttons of Vintage-E's, for 1.6.2's it has all of them ({in17} and {in16} of {onMapping})");
                var facts = new EmcDiagnoseRequestPacket { ClientVersion = mod.Version, ClientDoctorVersion = "1.7.0" };
                EmcDiagnoseRequestPacket arrived = Vintagestory.API.Util.SerializerUtil.Deserialize<EmcDiagnoseRequestPacket>(Vintagestory.API.Util.SerializerUtil.Serialize(facts));
                DoctorBridge.TestCopyButtons = true;
                Check(arrived?.ClientDoctorVersion == "1.7.0" && DoctorBridge.CopyButtonsFor("1.7.0", "1.7.0") == true && DoctorBridge.VersionOn(null) == "",
                    "handover: a player's game says which Vintage Doctor it has, and the test can still ask for the buttons to see Vintage Doctor take them");
            }
            finally { DoctorBridge.TestCopyButtons = forced; }
        }
    }
}
