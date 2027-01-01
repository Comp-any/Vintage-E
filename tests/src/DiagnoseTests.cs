using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;

namespace VintageE
{
    /// <summary>/emc diagnose builds every kind of report without throwing, and says the right thing about a valued item, a missing one and a mod.</summary>
    public sealed class DiagnoseTests : VeTest
    {
        DiagnoseTests(Ctx c) : base(c) { }

        [QuickTest] static void DiagnoseOverviewShortAndBugReport(Ctx c) => new DiagnoseTests(c).CheckOverview();
        [QuickTest] static void DiagnoseMappingAndMods(Ctx c) => new DiagnoseTests(c).CheckMods();
        [QuickTest] static void DiagnoseItems(Ctx c) => new DiagnoseTests(c).CheckItems();
        [QuickTest] static void DiagnoseTraces(Ctx c) => new DiagnoseTests(c).CheckTraces();
        [QuickTest] static void DiagnoseSymptoms(Ctx c) => new DiagnoseTests(c).CheckSymptoms();
        [QuickTest] static void DiagnoseValuesInDepth(Ctx c) => new DiagnoseTests(c).CheckValuesInDepth();
        [QuickTest] static void DiagnoseDraftsForOtherMods(Ctx c) => new DiagnoseTests(c).CheckDrafts();
        [QuickTest] static void DiagnoseMachinesAndEmcCraft(Ctx c) => new DiagnoseTests(c).CheckMachines();
        [QuickTest] static void DiagnoseWatchListsRefusals(Ctx c) => new DiagnoseTests(c).CheckWatch();

        void CheckOverview()
        {
            Ask(("", ""), ("short", ""), ("bugreport", ""), ("changes", ""), ("client", ""), ("players", ""), ("player", "nobody"));
        }

        void CheckMods()
        {
            EmcMappingReport report = mod.LastReport;
            if (report == null) { Check(false, "diagnose: EMC not mapped"); return; }
            var cases = new List<(string action, string arg)>
            {
                ("mapping", ""), ("mods", ""), ("mod", "game"), ("mod", "nosuchmod"), ("sporadic", ""), ("log", ""), ("patches", ""), ("startup", ""), ("health", ""),
            };
            foreach (var m in report.Missing.Select(c => c.Code.Domain).Distinct().Where(d => d != "game").Take(2)) cases.Add(("mod", m));
            Ask(cases.ToArray());
        }

        void CheckItems()
        {
            EmcMappingReport report = mod.LastReport;
            if (report == null) { Check(false, "diagnose: EMC not mapped"); return; }
            var cases = new List<(string action, string arg)>
            {
                ("item", "game:ingot-copper"), ("item", "game:creature-trader-female-artisan-cold"), ("item", "game:nosuchitem"), ("novalue", ""), ("troubleshoot", ""),
            };
            CollectibleObject missing = Missing(report);
            if (missing != null) cases.Add(("item", missing.Code.ToString()));
            Ask(cases.ToArray());
        }

        void CheckTraces()
        {
            Ask(("trace", "game:ingot-tinbronze"), ("trace", "game:ingot-copper"), ("trace", "hand"), ("trace", "game:hide-pelt-bear-brown-head"), ("trace", "game:hide-pelt-bear-brown-complete"));
        }

        void CheckSymptoms()
        {
            Ask(("symptom", ""), ("symptom", "tooltipnoburn"), ("symptom", "aftermod"), ("symptom", "nothing"), ("symptom", "onlyme"));
        }

        void CheckValuesInDepth()
        {
            Ask(("outliers", ""), ("clean", ""), ("checks", ""), ("profit", ""), ("confidence", ""), ("skipped", ""), ("baseline", ""));
        }

        void CheckDrafts()
        {
            EmcMappingReport report = mod.LastReport;
            if (report == null) { Check(false, "diagnose: EMC not mapped"); return; }
            var cases = new List<(string action, string arg)>
            {
                ("draftcompat", "game"), ("draftcompat", "nosuchmod"),
            };
            foreach (var m in report.Missing.Select(c => c.Code.Domain).Distinct().Where(d => d != "game").Take(1)) cases.Add(("draftcompat", m));
            Ask(cases.ToArray());
        }

        void CheckMachines()
        {
            Ask(("emccraft", ""), ("arcane", ""), ("machines", ""));
        }

        void CheckWatch()
        {
            // Kept in a static list: what other tests were refused must not be counted with these two.
            EmcDiagnose.ClearRefusals();
            try
            {
                EmcDiagnose.RecordRefusal(null, "novalue", new[] { "test" }, new ItemStack(sapi.World.GetItem(new AssetLocation("game:ingot-copper"))));
                EmcDiagnose.RecordRefusal(null, "unknown", null, null);
                Ask(("watch", ""), ("watch", "60"));
            }
            finally { EmcDiagnose.ClearRefusals(); }
        }

        // Sorted by code: the set has no order, and a value-loop item (platinum bits) has no "Next steps" section, so an unlucky pick failed the check.
        static CollectibleObject Missing(EmcMappingReport report) => report.Missing.Where(c => c.Code.Domain == "game").OrderBy(c => c.Code.ToString(), StringComparer.Ordinal).FirstOrDefault() ?? report.Missing.OrderBy(c => c.Code.ToString(), StringComparer.Ordinal).FirstOrDefault();

        /// <summary>Builds each report, looks for what it must say, and writes its text to ModData/vintagee/diagnose-(action).txt for reading.</summary>
        void Ask(params (string action, string arg)[] cases)
        {
            EmcMappingReport report = mod.LastReport;
            if (report == null) { Check(false, "diagnose: EMC not mapped"); return; }
            CollectibleObject missing = Missing(report);
            string dir = VintageEModSystem.DataFolder(sapi);
            foreach (var (action, arg) in cases)
            {
                try
                {
                    EmcReport r = EmcDiagnose.Run(mod, sapi, null, "en", action, arg, null);
                    string text = r.PlainText(sapi.World);
                    Check(r.Lines.Count >= 3 && !text.Contains("vintagee:diag-"), $"diagnose {action} {arg}: {r.Lines.Count} lines, every lang key found");
                    if (action == "item" && arg == "game:ingot-copper") Check(text.Contains("It has a value: 128"), "diagnose: copper ingot has a value of 128 (" + Line1(text, "value") + ")");
                    if (action == "item" && arg.Contains("trader")) Check(text.Contains("blacklisted"), "diagnose: the trader is reported as blacklisted");
                    if (action == "item" && arg == "game:nosuchitem") Check(text.Contains("No block or item has the code"), "diagnose: an unknown code is reported");
                    if (action == "mod" && arg == "nosuchmod") Check(text.Contains("is neither a block/item code nor a loaded mod id") || text.Contains("No mod with the id"), "diagnose: an unknown mod id is reported");
                    if (action == "mod" && arg == "game") Check(text.Contains("of its") && text.Contains("have a value"), "diagnose: the base game's coverage is reported");
                    if (missing != null && action == "item" && arg == missing.Code.ToString()) Check(text.Contains("It has no value."), "diagnose: " + missing.Code + " is reported as having no value");
                    if (action == "trace" && arg == "game:ingot-tinbronze") Check(text.Contains("Copper ingot") && text.Contains("raw materials"), "diagnose: the trace of tin bronze reaches copper (" + Line1(text, "raw materials") + ")");
                    if (action == "checks") Check(text.Contains("Metal tiers") && text.Contains("Skipped recipes") && text.Contains("Values defined twice"), "diagnose: the deeper checks all ran");
                    if (action == "baseline") Check(text.Contains("fresh install") || text.Contains("Your settings change"), "diagnose: the baseline compared (" + Line1(text, "settings") + ")");
                    if (action == "short") Check(text.Contains("In short"), "diagnose: the short form");
                    if (action == "health") Check(text.Contains("Game version") && text.Contains("Join") && text.Contains("Players") && text.Contains("Solver"),
                        "diagnose: the health checks all ran (" + Line1(text, "Game version") + ")");
                    if (action == "startup") Check(text.Contains("Other mods: nothing went wrong") || text.Contains("don't exist") || text.Contains("from other mods") || text.Contains("skipped by the game"),
                        "diagnose: the start-up of other mods was read from the log (" + Line1(text, "mods") + ")");
                    if (action == "watch" && arg == "") Check(text.Contains("2 refusals") && text.Contains("Copper ingot"), "diagnose: the watch lists the recorded refusals (" + Line1(text, "refusals") + ")");
                    if (action == "draftcompat" && arg == "game") Check(text.Contains("nothing to draft"), "diagnose: no draft for the base game");
                    if (action == "clean") Check(text.Contains("base-game value"), "diagnose: the clean mapping compared base-game values (" + Line1(text, "base-game value") + ")");
                    if (action == "patches") Check(text.Contains("patch"), "diagnose: other mods' patches were scanned (" + Line1(text, "patch") + ")");
                    if (action == "bugreport") Check(text.Contains("Mods (") && text.Contains("settings that differ from the defaults") && !text.Split('\n').Any(l => l.TrimStart().StartsWith("\u2192 ")) && text.Split('\n').Length < 400, "diagnose: the bug report has the mod list and the changed settings, no advice, and stays short (" + text.Split('\n').Length + " lines)");
                    if (action == "overview" || action == "") Check(r.Lines.Count(l => l.Style == EmcLineStyle.Check) >= 8, "diagnose: the overview is a list of checks (" + r.Lines.Count(l => l.Style == EmcLineStyle.Check) + ")");
                    if (action == "novalue" || action == "troubleshoot") Check(text.Contains("Step 7") && text.Contains("Step 1") && !text.Contains("vintagee:diag-novalue"), "diagnose: the no-value walkthrough has its seven steps");
                    if (action == "machines") Check(text.Contains("Matter furnaces: from above") && text.Contains("Alchemical Chest") && !text.Contains("vintagee:diag-mach"),
                        "diagnose: the machine report says the furnaces' hopper rules are in place (" + Line1(text, "Matter furnaces") + ")");
                    if (action == "emccraft" || action == "arcane") Check(text.Contains("Arcane Tablet is loaded") && text.Contains("load a crafting grid saved") && !text.Contains("vintagee:diag-emccraft"),
                        "diagnose: the Emc Craft report checks the item and the saved-grid class (" + Line1(text, "Arcane Tablet") + ")");
                    if (action == "symptom" && arg == "") Check(text.Split('\n').Count(l => l.Contains("/emc diagnose symptom ")) >= 10, "diagnose: ten symptoms are offered");
                    if (missing != null && action == "item" && arg == missing.Code.ToString()) Check(text.Contains("Next steps") && text.Contains("mods.vintagestory.at"), "diagnose: next steps point to the Mod DB page");
                    File.WriteAllText(Path.Combine(dir, "diagnose-" + (action.Length == 0 ? "overview" : action) + (arg.Length > 0 ? "-" + arg.Replace(':', '_') : "") + ".txt"), text);
                }
                catch (Exception e) { Check(false, $"diagnose {action} {arg} threw {e}"); }
            }
        }

        static string Line1(string text, string word)
        {
            foreach (string line in text.Split('\n')) if (line.Contains(word)) return line.Trim();
            return "";
        }
    }
}
