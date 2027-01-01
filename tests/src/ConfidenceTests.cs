using System;
using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;

namespace VintageE
{
    /// <summary>1.29.7: how sure each value is, the weakest link it rests on, estimates in players' tooltips.</summary>
    public sealed class ConfidenceTests : VeTest
    {
        ConfidenceTests(Ctx c) : base(c) { }

        [QuickTest] static void ConfidenceOfBaseValuesAndGuesses(Ctx c) => new ConfidenceTests(c).CheckScores();
        [QuickTest] static void ConfidenceOfWhatIsMadeFromGuesses(Ctx c) => new ConfidenceTests(c).CheckMadeFromGuesses();
        [QuickTest] static void ConfidenceShownToPlayersAndAdmins(Ctx c) => new ConfidenceTests(c).CheckWhatIsShown();

        EmcMappingReport report;
        CollectibleObject copper;

        bool Ready()
        {
            report = mod.LastReport;
            if (report?.Confidence == null) { Check(false, "confidence: worked out with the mapping"); return false; }
            copper = sapi.World.GetItem(new AssetLocation("game:ingot-copper"));
            return true;
        }

        void CheckScores()
        {
            if (!Ready()) return;
            Check(report.Confidence.Count == report.Values.Count && report.ConfidenceRoot != null, "confidence: every value has a score (" + report.Confidence.Count + " of " + report.Values.Count + ")");

            // A base value is certain; each kind of guess scores what it should, and is its own weakest link.
            Check(copper != null && EmcConfidence.Of(report, copper) == EmcConfidence.Certain, "confidence: a base value (the copper ingot) is certain (" + EmcConfidence.Of(report, copper) + ")");
            var byKind = new Dictionary<string, (int n, int wrong)>();
            foreach (var kv in report.Origins)
            {
                byte? own = EmcConfidence.OfOrigin(kv.Value);
                if (own == null || own == EmcConfidence.Certain || !report.Confidence.ContainsKey(kv.Key)) continue;
                string kind = kv.Value.Split(':', '(')[0].Trim();
                byKind.TryGetValue(kind, out var t);
                bool right = report.Confidence[kv.Key] == own && report.ConfidenceRoot[kv.Key] == kv.Key;
                byKind[kind] = (t.n + 1, t.wrong + (right ? 0 : 1));
            }
            Check(byKind.Count > 0 && byKind.All(k => k.Value.wrong == 0),
                "confidence: each guess scores by how it was guessed and is its own weakest link (" + string.Join("; ", byKind.Select(k => k.Key + " " + k.Value.n + (k.Value.wrong > 0 ? " (" + k.Value.wrong + " wrong)" : ""))) + ")");
        }

        void CheckMadeFromGuesses()
        {
            if (!Ready()) return;
            // Something made from a guess scores no more than that guess, and remembers it.
            CollectibleObject made = null, from = null;
            foreach (var kv in report.Via)
            {
                Conversion conv = kv.Value;
                if (conv.Output != kv.Key || conv.JointOutputs != null || report.Inferred.Contains(kv.Key)) continue;
                // Not one that another recipe of the same cost speaks for (1.29.16): that one may rest on surer things.
                if (report.ConfidenceByTwin != null && report.ConfidenceByTwin.Contains(kv.Key)) continue;
                foreach (ConversionInput input in conv.Inputs)
                {
                    // The slot's choice as the scores count it: the cheapest, and of several that cost the same the surest.
                    CollectibleObject pick = input.Choices.Where(ch => report.Values.ContainsKey(ch)).OrderBy(ch => report.Values[ch]).ThenByDescending(ch => EmcConfidence.Of(report, ch)).FirstOrDefault();
                    if (pick != null && EmcConfidence.Of(report, pick) < EmcConfidence.EstimateBelow) { made = kv.Key; from = pick; break; }
                }
                if (made != null) break;
            }
            // 1.29.16: several recipes that cost the same. A forge is made of any one kind of cobblestone, a recipe for
            // each, all at one price; it is as sure as the surest cobblestone at that price, whichever recipe the
            // solver happened to meet first (it was 80 or 100 from one start to the next).
            Block forge = sapi.World.GetBlock(new AssetLocation("game:forge"));
            if (forge != null && report.Via.TryGetValue(forge, out Conversion forgeVia) && forgeVia.Output == forge && forgeVia.Inputs.Count > 0
                && forgeVia.Inputs.All(i => i.Choices.All(ch => ch != null && ch.Code.Path.StartsWith("cobblestone-", StringComparison.Ordinal)) && i.Choices.Any(ch => report.Values.ContainsKey(ch))))
            {
                double price = forgeVia.Inputs.Min(i => i.Choices.Where(ch => report.Values.ContainsKey(ch)).Min(ch => report.Values[ch]));
                var cobbles = report.Values.Keys.Where(c => c is Block && c.Code.Domain == "game" && c.Code.Path.StartsWith("cobblestone-", StringComparison.Ordinal) && Math.Abs(report.Values[c] - price) < 1e-9).ToList();
                byte surest = cobbles.Count == 0 ? (byte)0 : cobbles.Max(c => EmcConfidence.Of(report, c));
                byte forgeScore = EmcConfidence.Of(report, forge);
                Check(forgeScore >= surest && surest > 0,
                    $"confidence: a forge, made of any cobblestone for the same cost, is as sure as the surest of them ({forgeScore}; {cobbles.Count} cobblestones at {price:0.##} EMC, the surest {surest}, the least sure {cobbles.Min(c => EmcConfidence.Of(report, c))})");
            }
            else Line("  (the forge isn't made of cobblestone alone in this world: the equal-recipes check is skipped)");
            if (made == null) Line("  (no recipe in this world is made from an estimate)");
            else
            {
                byte ms = EmcConfidence.Of(report, made), fs = EmcConfidence.Of(report, from);
                CollectibleObject root = report.ConfidenceRoot[made];
                Check(ms <= fs && root != null && EmcConfidence.Of(report, root) == ms,
                    "confidence: " + made.Code + " is made from the estimate " + from.Code + " (" + fs + "), so it scores at most that (" + ms + ") and names its weakest link (" + root?.Code + ")");
            }
        }

        void CheckWhatIsShown()
        {
            if (!Ready()) return;
            // Players' games are told which values are estimates.
            int estimates = report.Confidence.Count(kv => kv.Value < EmcConfidence.EstimateBelow);
            EmcTablePacket packet = mod.Emc.BuildPacket();
            int sent = (packet.EstimateItemIds?.Length ?? 0) + (packet.EstimateBlockIds?.Length ?? 0);
            var copy = new EmcRegistry();
            copy.LoadFromPacket(packet, sapi.World);
            CollectibleObject anEstimate = report.Confidence.Where(kv => kv.Value < EmcConfidence.EstimateBelow).Select(kv => kv.Key).FirstOrDefault();
            Check(sent == estimates && (anEstimate == null || copy.IsEstimate(anEstimate)) && !copy.IsEstimate(copper),
                "confidence: the table sent to players marks the " + estimates + " estimates, and their games read it (" + sent + " sent; " + anEstimate?.Code + ")");

            // The doctor's page, its counts, and the free-EMC wording.
            string page = EmcDiagnose.Run(mod, sapi, null, "en", "confidence", "", null).PlainText(sapi.World);
            Check(!page.Contains("vintagee:") && page.Contains("certain"), "confidence: the doctor's page says how sure the values are (" + Line1(page, " values: ") + ")");
            if (anEstimate != null)
            {
                string item = EmcDiagnose.Run(mod, sapi, null, "en", "item", anEstimate.Code.ToString(), null).PlainText(sapi.World);
                Check(item.Contains("Confidence: ") && !item.Contains("vintagee:"), "confidence: an item's report gives its score and weakest link (" + Line1(item, "Confidence: ") + ")");
            }
        }

        static string Line1(string text, string word)
        {
            foreach (string line in text.Split('\n')) if (line.Contains(word)) return line.Trim();
            return "";
        }
    }
}
