using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace VintageE
{
    /// <summary>
    /// What Vintage Doctor gets later: a page worked out off the game thread, then (with Vintage Doctor installed) the pages its own /doctor
    /// command writes from the console, then a fix that maps afresh in the background. In that order, in one test: Vintage Doctor keeps one
    /// last page, and the new values replace everybody's. See HandoverTests for what is answered at once.
    /// </summary>
    public sealed class DoctorPageTests : DoctorTest
    {
        DoctorPageTests(Ctx c) : base(c) { }

        [LiveTest("DoctorPageTests: the doctor's later answers", Seconds = 5)] static void DoctorLaterAnswers(Ctx c, BlockPos at) => new DoctorPageTests(c).AskForAPage();

        const string HandoverPageRequest = "vintagee-selftest-page", HandoverFixRequest = "vintagee-selftest-fix";
        DoctorBridge handoverBridge;
        ITreeAttribute handoverPage, handoverFix;
        /// <summary>Ends the test, and puts back what it switched.</summary>
        Action done;

        void OnHandoverDelivered(string eventName, ref EnumHandling handling, IAttribute data)
        {
            if (!(data is ITreeAttribute tree)) return;
            string request = tree.GetString("request");
            if (request == HandoverPageRequest) handoverPage = tree;
            if (request == HandoverFixRequest) handoverFix = tree;
        }

        void AskForAPage()
        {
            Action over = Hold("the doctor's later answers");
            EventBusListenerDelegate listener = OnHandoverDelivered;
            done = () =>
            {
                DoctorBridge.TestCopyButtons = false;
                sapi.Event.UnregisterEventBusListener(listener);
                over();
            };
            EnumHandling handling = EnumHandling.PassThrough;
            handoverBridge = DoctorBridge.ForTest(mod, sapi);
            sapi.Event.RegisterEventBusListener(listener, 0.5, DoctorBridge.DeliverEvent);
            ITreeAttribute slow = DoctorAsks(DoctorBridge.Topic, "item game:ingot-copper", HandoverPageRequest);
            handoverBridge.OnPage(DoctorBridge.PageEvent, ref handling, slow);
            Check(slow.GetBool("later") && slow.GetInt("seconds") == 180 && Texts(slow).Length == 0, "handover: a page that takes a while says it will come later");
            Until(120, () => handoverPage != null, "handover: looking at the delivered page", done, LookAtThePage);
        }

        /// <summary>Looks at the page asked for above, then uses Vintage Doctor's /doctor command (if it is installed), then the fix.</summary>
        void LookAtThePage()
        {
            try
            {
                string[] texts = Texts(handoverPage);
                Check(handoverPage != null && texts.Length >= 3 && texts.Any(t => t.Contains("128")) && LinksAreTheDoctors(texts, out _),
                    "handover: the page that takes a while was delivered later, with the copper ingot's value in it (" + texts.Length + " lines)");
            }
            catch (Exception e) { Check(false, "handover: looking at the delivered page threw " + e); }

            var steps = new List<(string command, System.Func<string, string> missing, string what, Action before)>();
            try
            {
              if (DoctorBridge.Installed(sapi))
              {
                string Heading(string what)
                {
                    EmcReport r = EmcDiagnose.Run(mod, sapi, null, "en", what, "", null, null, null, handover: true);
                    return "== " + EmcReport.Plain(sapi.World, r.Lines.First(l => l.Style == EmcLineStyle.Heading).Text) + " ==";
                }
                string Missing(string text, params string[] wanted) => wanted.FirstOrDefault(w => !text.Contains(w));
                string machines = Heading("machines"), mapping = Heading("");
                string question = Lang.GetL("en", "vintagee:doctor-question");
                steps.Add(("/doctor emc machines", t => Missing(t, machines), "Vintage Doctor's /doctor emc machines is Vintage-E's machines page", null));
                steps.Add(("/doctor emc", t => Missing(t, mapping, "(/doctor emc mods)", "(/doctor log vintagee)", "(/doctor startup)"), "Vintage Doctor's /doctor emc is the EMC check-up, delivered a moment later, with links into both mods' pages", null));
                steps.Add(("/doctor emc item game:ingot-copper", t => Missing(t, "128", "(/doctor emc"), "Vintage Doctor's /doctor emc item ... is Vintage-E's page for the item", null));
                // Vintage Doctor's check-up is laid out by mod since its 1.3.0: Vintage-E's card and the button for its
                // page are under Vintage-E's own heading (where the card no longer starts with the mod's name).
                string OwnSection(string t)
                {
                    int at = t.IndexOf("== Vintage-E ", StringComparison.Ordinal);
                    if (at < 0) return "";
                    int end = t.IndexOf("\n== ", at + 3, StringComparison.Ordinal);
                    return end < 0 ? t.Substring(at) : t.Substring(at, end - at);
                }
                steps.Add(("/doctor", t => Missing(t, "== Vintage-E ") ?? Missing(OwnSection(t), "EMC", "(/doctor emc)", question + " (/doctor emc)"),
                    "Vintage Doctor's check-up has a section for Vintage-E, with its card and the button for its page", null));
                steps.Add(("/doctor item game:ingot-copper", t => Missing(t, "Vintage-E: Worth 128 EMC", "(/doctor emc item game:ingot-copper)"), "Vintage Doctor's page about an item has Vintage-E's card", null));
                // Last (the switch stays on until the steps are over): a page with its copy buttons, as a player's window
                // gets it. Vintage Doctor writes a button it knows as its label (and what it copies); one it couldn't
                // read would be left standing as {{copy|...}}.
                // The mapping's own page: another one than the steps above asked for, so nothing remembered is shown.
                int buttons = EmcDiagnose.Run(mod, sapi, null, "en", "mapping", "", null, null, null, handover: true, copyButtons: true).Lines.Count(l => l.Text.StartsWith("{{" + EmcReport.CopyAction + "|", StringComparison.Ordinal));
                if (buttons > 0)
                {
                    steps.Add(("/doctor emc mapping", t => t.Contains("{{copy|") ? "the copy buttons read as buttons (they were left as text)" : Missing(t, mapping, "Copy this"),
                        "Vintage Doctor takes the copy buttons under the findings of the EMC mapping page (" + buttons + " of them)", () => DoctorBridge.TestCopyButtons = true));
                }
                else Line("  the EMC mapping page has nothing to copy on this server: Vintage Doctor isn't shown a copy button");
              }
              else Line("  Vintage Doctor isn't installed on this server: its own /doctor command isn't tried");
            }
            catch (Exception e)
            {
                Check(false, "handover: getting ready to use Vintage Doctor's /doctor command threw " + e);
                steps.Clear();
            }
            DoctorSteps(steps, 0);
        }

        static string DoctorsLastPage => Path.Combine(GamePaths.DataPath, "ModData", DoctorBridge.DoctorModId, "last-report-server.txt");

        /// <summary>One /doctor command after the other from the console; each is given up to 40 s for Vintage Doctor to write the page out.</summary>
        void DoctorSteps(List<(string command, System.Func<string, string> missing, string what, Action before)> steps, int index)
        {
            if (index >= steps.Count) { DoctorBridge.TestCopyButtons = false; DoctorFixWithRemap(); return; }
            var (command, missing, what, before) = steps[index];
            try
            {
                before?.Invoke();
                if (File.Exists(DoctorsLastPage)) File.Delete(DoctorsLastPage);
                sapi.InjectConsole(command);
            }
            catch (Exception e)
            {
                Check(false, "handover: " + what + " (" + command + " threw " + e.Message + ")");
                DoctorSteps(steps, index + 1);
                return;
            }
            string text = "", lacks = "the page";
            bool Written()
            {
                try
                {
                    if (File.Exists(DoctorsLastPage))
                    {
                        text = File.ReadAllText(DoctorsLastPage);
                        lacks = missing(text);
                    }
                }
                catch (Exception e) { lacks = e.Message; }
                return lacks == null;
            }
            Until(40, Written, "handover: " + what, done, () =>
            {
                Check(lacks == null, "handover: " + what + (lacks != null ? " (missing: " + lacks + "; got " + text.Length + " characters: " + Line1(text, "==") + ")" : ""));
                try { if (text.Length > 0) File.WriteAllText(Path.Combine(VintageEModSystem.DataFolder(sapi), "diagnose-doctor-" + (index + 1) + ".txt"), command + "\n\n" + text); } catch { }
                DoctorSteps(steps, index + 1);
            });
        }

        /// <summary>A fix that changes the values: its result comes when the mapping it starts in the background is done.</summary>
        void DoctorFixWithRemap()
        {
            EnumHandling handling = EnumHandling.PassThrough;
            ITreeAttribute fix;
            try
            {
                fix = DoctorFixes(DoctorBridge.FixPrefix + "recalc", "", HandoverFixRequest);
                handoverBridge.OnFix(DoctorBridge.FixEvent, ref handling, fix);
                Check(fix.GetBool("later") && fix.GetString("result") == null, "handover: a fix that maps afresh says its result will come later");
                if (!fix.GetBool("later")) { done(); return; }
            }
            catch (Exception e)
            {
                Check(false, "handover: the fix that maps afresh threw " + e);
                done();
                return;
            }
            long asked = Runner.Ran;
            Until(120, () => handoverFix != null, "handover: the fix that maps afresh", done, () =>
            {
                Check(handoverFix != null && handoverFix.GetString("result") == Lang.GetL("en", "vintagee:diag-done-recalc") && !handoverFix.GetBool("failed") && mod.LastReport != null,
                    "handover: its result was delivered when the new values were in (" + (handoverFix?.GetString("result") ?? "nothing came in two minutes") + ", after " + ((Runner.Ran - asked) / 1000.0).ToString("0.#") + " s)");
                done();
            });
        }

        static string Line1(string text, string word)
        {
            foreach (string line in text.Split('\n')) if (line.Contains(word)) return line.Trim();
            return "";
        }
    }
}
