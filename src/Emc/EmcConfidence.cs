using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;

namespace VintageE
{
    /// <summary>
    /// How far each value can be trusted, from 0 to 100 (1.29.7). A value set by a file or a recipe built only on such values
    /// is certain (100); a guess scores by how it was guessed, from a hand-written ratio rule (85) down to the server's flat
    /// fallback (10); a value made by a recipe scores what its weakest ingredient scores, so a guess deep down the chain shows
    /// in everything built on it. <see cref="Root"/> remembers which value that weakest link is.
    /// </summary>
    public static class EmcConfidence
    {
        public const byte Certain = 100;
        /// <summary>Below this a value counts as an estimate: the tooltip says so and the doctor lists what it rests on.</summary>
        public const byte EstimateBelow = 50;
        /// <summary>Worked out backwards (from what something makes): a floor, "worth at least what it yields", not a price.</summary>
        public const byte Backwards = 50;
        /// <summary>Settled by the solver to break a recipe loop.</summary>
        public const byte Loop = 30;

        /// <summary>
        /// The score of a value's own source, from what the mapper wrote about where it came from, or null when it was worked
        /// out from a recipe (its ingredients decide). The texts are the mapper's and the guesser's (EmcMapper, ValueGuesses).
        /// </summary>
        public static byte? OfOrigin(string origin)
        {
            if (string.IsNullOrEmpty(origin)) return null;
            if (origin == "base value") return Certain;
            if (origin.StartsWith("relativeValues rule", StringComparison.Ordinal)) return 85;        // a hand-written ratio (a metal bit is 1/20 of its ingot)
            if (origin.StartsWith("default value", StringComparison.Ordinal)) return 80;              // a hand-pegged value file or compatibility file
            if (origin.StartsWith("same as its variant", StringComparison.Ordinal)) return 80;        // the same thing in another look or state
            if (origin.StartsWith("trader", StringComparison.Ordinal)) return 75;                     // a trader's price at the measured rate
            if (origin.StartsWith("same as the base game's", StringComparison.Ordinal)) return 60;    // another mod's version of a base-game family
            if (origin.StartsWith("what it yields", StringComparison.Ordinal)) return Backwards;
            if (origin.StartsWith("guessed", StringComparison.Ordinal)) return 40;                    // the middle value of other variants
            if (origin.StartsWith("as fuel", StringComparison.Ordinal) || origin.StartsWith("as food", StringComparison.Ordinal)) return 30;
            if (origin.StartsWith("FallbackValue", StringComparison.Ordinal)) return 10;
            return null;
        }

        /// <summary>
        /// A plain recipe: what goes in times what it costs, nothing else (no machine's costs, nothing handed back, no
        /// second output). Only such recipes are compared as "costing the same", because their cost can be worked out
        /// here exactly as the solver did.
        /// </summary>
        static bool Plain(Conversion k) => k != null && k.Method == null && k.Costs == null && k.JointOutputs == null && k.Returned == null && k.ExtraCost == 0 && k.OutputQuantity > 0;

        /// <summary>What one output of a plain recipe costs with each slot's cheapest valued choice, or NaN when a slot has none.</summary>
        static double PlainCostEach(Conversion k, IReadOnlyDictionary<CollectibleObject, double> values)
        {
            double total = 0;
            foreach (ConversionInput input in k.Inputs)
            {
                double best = double.MaxValue;
                foreach (CollectibleObject ch in input.Choices) if (ch != null && values.TryGetValue(ch, out double v) && v < best) best = v;
                if (best == double.MaxValue) return double.NaN;
                total += best * input.Quantity;
            }
            return total / k.OutputQuantity;
        }

        /// <summary>Scores and weakest links for every value in <paramref name="report"/> (fills its Confidence and ConfidenceRoot).</summary>
        /// <param name="conversions">
        /// Every recipe the values were worked out from. With them, an item that several recipes make for the same
        /// cost takes the surest of those (1.29.16); without them (null) only the recipe in report.Via counts.
        /// </param>
        public static void Compute(EmcMappingReport report, IEnumerable<Conversion> conversions = null)
        {
            var score = new Dictionary<CollectibleObject, byte>();
            var root = new Dictionary<CollectibleObject, CollectibleObject>();
            var derived = new List<CollectibleObject>();
            if (report?.Values == null) return;
            foreach (CollectibleObject c in report.Values.Keys)
            {
                report.Origins.TryGetValue(c, out string origin);
                byte? own = OfOrigin(origin);
                if (own != null || !report.Via.ContainsKey(c))
                {
                    // A value whose origin isn't known (a value from the cache keeps its stored score) counts as certain.
                    score[c] = own ?? Certain;
                    root[c] = c;
                    continue;
                }
                score[c] = Certain;
                root[c] = c;
                derived.Add(c);
            }
            // Each slot counts the choice its value was worked out with: the cheapest one that has a value. Where
            // several cost the same, the surest of them counts: the value stands on any of them alike (until 1.29.15
            // the first in the list counted). This is for the choices inside one slot; whole recipes that cost the
            // same are the "twins" further down.
            (byte s, CollectibleObject r) Slot(ConversionInput input)
            {
                double bestValue = double.MaxValue;
                foreach (CollectibleObject ch in input.Choices)
                {
                    if (ch != null && report.Values.TryGetValue(ch, out double v) && v < bestValue) bestValue = v;
                }
                if (bestValue == double.MaxValue) return ((byte)Certain, null);
                CollectibleObject best = null;
                byte bestScore = 0;
                foreach (CollectibleObject ch in input.Choices)
                {
                    if (ch == null || !report.Values.TryGetValue(ch, out double v) || v > bestValue) continue;
                    byte cs = score.TryGetValue(ch, out byte known) ? known : (byte)Certain;
                    if (best == null || cs > bestScore) { best = ch; bestScore = cs; }
                }
                return best != null && score.ContainsKey(best) ? (bestScore, root[best]) : ((byte)Certain, null);
            }
            // Other recipes that make the same thing for the same cost (1.29.16). report.Via holds whichever of them
            // the solver met first, and that differed from one start to the next: a forge has a recipe for each kind
            // of cobblestone, all 42 EMC, and scored 80 when the obsidian one came first (obsidian cobble's value is a
            // default) and 100 otherwise, with the matter furnaces following it. The value stands on any of them alike,
            // so the surest counts, as with the choices inside one slot.
            var twins = new Dictionary<CollectibleObject, List<Conversion>>();
            if (conversions != null)
            {
                var plainVia = new Dictionary<CollectibleObject, double>();
                foreach (CollectibleObject c in derived)
                {
                    Conversion via = report.Via[c];
                    if (via.Output != c || !Plain(via)) continue;
                    double each = PlainCostEach(via, report.Values);
                    if (!double.IsNaN(each)) plainVia[c] = each;
                }
                foreach (Conversion k in conversions)
                {
                    if (k?.Output == null || !plainVia.TryGetValue(k.Output, out double each) || !Plain(k)) continue;
                    Conversion via = report.Via[k.Output];
                    if (ReferenceEquals(k, via) || k.Kind != via.Kind) continue;
                    double mine = PlainCostEach(k, report.Values);
                    if (double.IsNaN(mine) || Math.Abs(mine - each) > 1e-9 * Math.Max(1, Math.Abs(each))) continue;
                    if (!twins.TryGetValue(k.Output, out List<Conversion> list)) twins[k.Output] = list = new List<Conversion>();
                    list.Add(k);
                }
            }
            var byTwin = new HashSet<CollectibleObject>();
            // The weakest slot of one recipe that makes c.
            (byte s, CollectibleObject r) Weakest(Conversion k, CollectibleObject c)
            {
                byte s = Certain;
                CollectibleObject weakest = c;
                foreach (ConversionInput input in k.Inputs)
                {
                    var (ss, sr) = Slot(input);
                    if (ss < s) { s = ss; weakest = sr ?? weakest; }
                }
                return (s, weakest);
            }
            // Scores only fall, and each is the smallest of a finite set (or the largest of a few such), so this settles; loops take their weakest member's.
            for (int pass = 0; pass < 64; pass++)
            {
                bool changed = false;
                foreach (CollectibleObject c in derived)
                {
                    Conversion conv = report.Via[c];
                    bool madeHere = conv.Output == c || (conv.JointOutputs != null && conv.JointOutputs.Any(o => o.Key == c));
                    byte s = Certain;
                    CollectibleObject weakest = c;
                    void Take(byte cs, CollectibleObject cr)
                    {
                        if (cs < s) { s = cs; weakest = cr ?? weakest; }
                    }
                    foreach (ConversionInput input in conv.Inputs)
                    {
                        if (!madeHere && input.Choices.Contains(c)) continue;
                        var (ss, sr) = Slot(input);
                        Take(ss, sr);
                    }
                    // A recipe that costs the same and rests on surer things counts in this one's place.
                    byTwin.Remove(c);
                    if (madeHere && s < Certain && twins.TryGetValue(c, out List<Conversion> same))
                    {
                        foreach (Conversion k in same)
                        {
                            var (ks, kr) = Weakest(k, c);
                            if (ks > s) { s = ks; weakest = kr; byTwin.Add(c); }
                        }
                    }
                    if (!madeHere)
                    {
                        // Worked backwards: it's worth what it makes, so it's at most a floor, and only as sure as that is.
                        Take(Backwards, c);
                        if (conv.Output != null && score.TryGetValue(conv.Output, out byte os)) Take(os, root[conv.Output]);
                        if (conv.JointOutputs != null) foreach (var o in conv.JointOutputs) if (o.Key != null && score.TryGetValue(o.Key, out byte js)) Take(js, root[o.Key]);
                    }
                    if (report.Frozen.Contains(c)) Take(Loop, c);
                    if (s != score[c] || weakest != root[c]) { score[c] = s; root[c] = weakest; changed = true; }
                }
                if (!changed) break;
            }
            report.Confidence = score;
            report.ConfidenceRoot = root;
            report.ConfidenceByTwin = byTwin;
        }

        /// <summary>The value's score, or <see cref="Certain"/> when it isn't known (no mapping, or an item without a value).</summary>
        public static byte Of(EmcMappingReport report, CollectibleObject c) => report?.Confidence != null && c != null && report.Confidence.TryGetValue(c, out byte s) ? s : Certain;

        /// <summary>The lang key for a score's band: certain, high, medium, low, very low.</summary>
        public static string BandKey(byte s) => s >= 100 ? "vintagee:confidence-certain" : s >= 75 ? "vintagee:confidence-high" : s >= 50 ? "vintagee:confidence-medium" : s >= 25 ? "vintagee:confidence-low" : "vintagee:confidence-verylow";

        /// <summary>
        /// The guesses the most values rest on: each value below certain is counted under its weakest link, and those links
        /// that are themselves estimates are returned, the most leaned on first.
        /// </summary>
        public static List<(CollectibleObject root, int dependents, byte score)> MostLeanedOn(EmcMappingReport report, int take)
        {
            var counts = new Dictionary<CollectibleObject, int>();
            if (report?.Confidence == null || report.ConfidenceRoot == null) return new List<(CollectibleObject, int, byte)>();
            foreach (var kv in report.Confidence)
            {
                if (kv.Value >= EstimateBelow || !report.ConfidenceRoot.TryGetValue(kv.Key, out CollectibleObject r) || r == null || r == kv.Key) continue;
                counts[r] = counts.TryGetValue(r, out int n) ? n + 1 : 1;
            }
            return counts.Where(kv => Of(report, kv.Key) < EstimateBelow)
                .OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key.Code.ToString(), StringComparer.Ordinal)
                .Take(take).Select(kv => (kv.Key, kv.Value, Of(report, kv.Key))).ToList();
        }
    }
}
