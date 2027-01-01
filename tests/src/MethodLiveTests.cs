using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace VintageE
{
    /// <summary>
    /// Other mods' crafting methods on the running server: sends a real document through the game's event bus as another mod would, maps with it,
    /// checks the values, costs, explanations and doctor reports, and maps again without it: every value must be back.
    /// The values are everybody's, so each test changes and puts back within the one tick it runs in (quick tests, though they take a second or so).
    /// </summary>
    public sealed class MethodLiveTests : VeTest
    {
        MethodLiveTests(Ctx c) : base(c) { }

        [QuickTest] static void MethodCostsAreMapped(Ctx c) => new MethodLiveTests(c).CheckCosts();
        [QuickTest] static void MethodsInTheDoctor(Ctx c) => new MethodLiveTests(c).CheckDoctorPages();
        [QuickTest] static void MethodFixes(Ctx c) => new MethodLiveTests(c).CheckFixes();
        [QuickTest] static void MethodServerCopy(Ctx c) => new MethodLiveTests(c).CheckServerCopy();
        [QuickTest] static void ModRecipeLowersBaseValue(Ctx c) => new MethodLiveTests(c).CheckModRecipeLowersBase();
        [QuickTest] static void MethodDraftsForOtherMods(Ctx c) => new MethodLiveTests(c).DraftForUnseenMods();

        /// <summary>What was mapped with the test's methods (the last time), and the conversions that methods made.</summary>
        EmcMappingReport report;
        List<Conversion> convs;
        double copperPlateBefore;

            CollectibleObject Find(string code) => (CollectibleObject)sapi.World.GetItem(new AssetLocation(code)) ?? sapi.World.GetBlock(new AssetLocation(code));
            double V(string code) { CollectibleObject c = Find(code); return c != null && report.Values.TryGetValue(c, out double v) ? v : 0; }
            // What one costs by the recipe, at the values as mapped (the value itself is the cheapest way, so at most this).
            double Each(string recipe)
            {
                Conversion c = convs.FirstOrDefault(cv => cv.Method.Recipe.Code == recipe);
                if (c == null || c.OutputQuantity <= 0) return -1;
                double sum = c.ExtraCost;
                foreach (ConversionInput i in c.Inputs) sum += i.Quantity * i.Choices.Where(ch => report.Values.ContainsKey(ch)).Select(ch => report.Values[ch]).DefaultIfEmpty(double.NaN).Min();
                return sum / c.OutputQuantity;
            }

        const string TestDocument = @"{
            ""format"": 1,
            ""energyUnits"": {
                ""testpower"": { ""name"": ""test power"", ""emcPerUnit"": 2 },
                ""testgen"": { ""name"": ""generator power"", ""emcPerUnit"": 99, ""generators"": [ { ""burns"": ""game:charcoal"", ""makes"": 16, ""note"": ""the test engine"" } ] },
                ""testfuel"": { ""name"": ""fuel power"", ""emcPerUnit"": 50, ""onlyFromFuel"": true }
            },
            ""methods"": [
                { ""code"": ""selftest-press"", ""name"": ""Self-test press"", ""machine"": ""block:vintagee:transmutationtable"", ""kind"": ""processing"",
                  ""supersedes"": [ ""NoSuchRecipeList"" ],
                  ""recipes"": [
                    { ""code"": ""dark"", ""inputs"": [ { ""code"": ""game:ingot-copper"" } ], ""outputs"": [ { ""code"": ""vintagee:matter-dark"" } ],
                      ""costs"": { ""energy"": { ""unit"": ""testpower"", ""amount"": 100 }, ""seconds"": 400 }, ""note"": ""made by the self-test"" },
                    { ""code"": ""red"", ""inputs"": [ { ""code"": ""game:ingot-copper"" } ], ""outputs"": [ { ""code"": ""vintagee:matter-red"", ""chance"": ""25%"" } ], ""costs"": { ""emc"": 22 } },
                    { ""code"": ""plates"", ""inputs"": [ { ""code"": ""game:ingot-*"", ""name"": ""metal"", ""allowedVariants"": [ ""copper"", ""tinbronze"" ] } ],
                      ""outputs"": [ { ""code"": ""game:metalplate-{metal}"" } ], ""costs"": { ""energy"": { ""unit"": ""testgen"", ""amount"": 10 } } },
                    { ""code"": ""stone"", ""inputs"": [ { ""code"": ""game:ingot-copper"" } ], ""tools"": [ { ""code"": ""game:hammer-copper"", ""wear"": 1 } ],
                      ""outputs"": [ { ""code"": ""vintagee:philosophersstone"" } ], ""costs"": { ""energy"": { ""unit"": ""testpower"", ""amount"": 100 }, ""seconds"": 10 } },
                    { ""code"": ""typo"", ""inputs"": [ { ""code"": ""game:ingot-coper"" } ], ""outputs"": [ { ""code"": ""vintagee:matter-dark"" } ] },
                    { ""code"": ""split"", ""inputs"": [ { ""code"": ""game:ingot-copper"" } ], ""outputs"": [ { ""code"": ""game:metalbit-copper"", ""quantity"": 5 }, { ""code"": ""game:nugget-nativecopper"" } ], ""costs"": { ""emc"": 50000 } },
                    { ""code"": ""byproduct"", ""inputs"": [ { ""code"": ""game:ingot-copper"" } ], ""outputs"": [ { ""code"": ""vintagee:matter-red"", ""main"": true }, { ""code"": ""game:metalbit-copper"", ""quantity"": 2 } ], ""costs"": { ""emc"": 50000 } },
                    { ""code"": ""table"", ""inputs"": [ { ""code"": ""game:stone-granite"" } ], ""oneOf"": [ { ""code"": ""game:nugget-nativecopper"", ""weight"": 3 }, { ""code"": ""game:nugget-nativegold"", ""weight"": 1 } ], ""costs"": { ""emc"": 50000 } },
                    { ""code"": ""heated"", ""inputs"": [ { ""code"": ""game:ingot-copper"" } ], ""outputs"": [ { ""code"": ""vintagee:matter-dark"" } ], ""costs"": { ""heat"": { ""temperature"": 1000, ""seconds"": 10 }, ""emc"": 50000 } },
                    { ""code"": ""tabled"", ""inputs"": [ { ""code"": ""game:ingot-*"", ""name"": ""metal"", ""allowedVariants"": [ ""copper"", ""tinbronze"" ] } ], ""outputs"": [ { ""code"": ""game:metalplate-{metal}"" } ],
                      ""costs"": { ""emc"": { ""by"": ""metal"", ""values"": { ""copper"": 60000 } } } },
                    { ""code"": ""alts"", ""inputs"": [ { ""anyOf"": [ { ""code"": ""game:ingot-copper"", ""quantity"": 2 }, { ""code"": ""game:ingot-nosuchmetal"" } ] } ], ""outputs"": [ { ""code"": ""vintagee:matter-red"" } ], ""costs"": { ""emc"": 70000 } },
                    { ""code"": ""copied"", ""like"": ""alts"", ""costs"": { ""emc"": 80000 } },
                    { ""code"": ""stepped"", ""outputs"": [ { ""code"": ""vintagee:matter-red"" } ], ""steps"": [
                        { ""inputs"": [ { ""code"": ""game:ingot-copper"" } ], ""costs"": { ""seconds"": 2, ""emc"": 10000 }, ""repeat"": 3 }, { ""costs"": { ""emc"": 500 } } ] },
                    { ""code"": ""weighted"", ""inputs"": [ { ""code"": ""game:ingot-copper"" } ], ""outputs"": [ { ""code"": ""game:metalbit-copper"", ""share"": 3 }, { ""code"": ""game:nugget-nativecopper"" } ], ""costs"": { ""emc"": 50000 } },
                    { ""code"": ""nowait"", ""inputs"": [ { ""code"": ""game:ingot-copper"" } ], ""outputs"": [ { ""code"": ""vintagee:matter-red"", ""main"": true }, { ""code"": ""game:metalbit-copper"", ""waitForValue"": false } ], ""costs"": { ""emc"": 50000 } },
                    { ""code"": ""fuelled"", ""inputs"": [ { ""code"": ""game:ingot-copper"" } ], ""outputs"": [ { ""code"": ""vintagee:matter-red"" } ], ""costs"": { ""energy"": { ""unit"": ""testfuel"", ""amount"": 2000 }, ""seconds"": 1 } },
                    { ""code"": ""linked"", ""inputs"": [ { ""code"": ""game:ingot-*"", ""name"": ""m"", ""allowedVariants"": [ ""copper"", ""tinbronze"" ] }, { ""code"": ""game:metalplate-*"", ""name"": ""m"", ""allowedVariants"": [ ""copper"", ""iron"" ] } ],
                      ""outputs"": [ { ""code"": ""game:metalbit-{m}"" } ], ""costs"": { ""emc"": 1000000000 } },
                    { ""code"": ""absentvariants"", ""inputs"": [ { ""code"": ""game:ingot-*"", ""name"": ""m"", ""allowedVariants"": [ ""unobtainium"", ""mithril"" ] } ],
                      ""outputs"": [ { ""code"": ""game:metalbit-copper"" } ], ""costs"": { ""emc"": 1000000000 } }
                  ] },
                { ""code"": ""selftest-off"", ""name"": ""Switched off"", ""recipes"": [ { ""inputs"": [ { ""code"": ""game:stone-granite"" } ], ""outputs"": [ { ""code"": ""vintagee:matter-red"" } ] } ] }
            ] }";

        void OnTestCollect(string eventName, ref EnumHandling handling, IAttribute data)
        {
            if (data is ITreeAttribute tree) tree.SetString("vintagee", TestDocument);
        }

        /// <summary>Maps with the document above, does what is asked, then puts the settings back and maps without it.</summary>
        void WithTestMethods(Action what)
        {
            EmcMappingReport before = mod.LastReport;
            if (before == null) { Check(false, "methods: EMC not mapped"); return; }
            var values = before.Values.ToDictionary(kv => kv.Key, kv => kv.Value);
            string fingerprintBefore = mod.Methods.Fingerprint;
            Check(mod.Methods.Collected, "methods: crafting methods were collected at start-up (" + mod.Methods.Docs.Count + " documents)");
            var savedOff = mod.Config.DisabledMethods.ToList();
            var savedPrices = new Dictionary<string, double>(mod.Config.EnergyEmc);
            bool savedEnergy = mod.Config.ChargeMethodEnergy, savedHeat = mod.Config.ChargeMethodHeat, savedWear = mod.Config.ChargeMethodWear;
            // These checks are about what machines cost: the test's own recipes (granite into copper nuggets) must not let a
            // loaded mod's recipe (Expanded Matter smelting those nuggets) lower the copper ingot they're measured against.
            bool savedLower = mod.Config.ModRecipesLowerBaseValues;
            mod.Config.ModRecipesLowerBaseValues = false;
            Item plateItem = sapi.World.GetItem(new AssetLocation("game:metalplate-copper"));
            copperPlateBefore = plateItem != null && before.Values.TryGetValue(plateItem, out double cp) ? cp : 0;
            EventBusListenerDelegate listener = OnTestCollect;
            sapi.Event.RegisterEventBusListener(listener, 0.5, MethodRegistry.CollectEvent);
            try
            {
                mod.Config.DisabledMethods.Add("vintagee:selftest-off");
                mod.CollectMethods("self-test");
                MethodDoc doc = mod.Methods.Docs.FirstOrDefault(dd => dd.Route == "code" && dd.ModId == "vintagee");
                Check(doc != null && doc.Usable && doc.Methods.Count == 2 && doc.RecipeCount == 19, "methods: a document sent through the game's event bus is read (" + (doc == null ? "none" : doc.Methods.Count + " methods, " + doc.RecipeCount + " recipes; " + string.Join("; ", doc.Problems)) + ")");
                Check(mod.Methods.Fingerprint != fingerprintBefore, "methods: the cache's fingerprint changes with the methods");
                report = mod.RecalculateEmc("self-test: crafting methods");
                Check(report != null, "methods: mapped with the test methods");
                if (report == null) return;
                convs = report.Conversions.Where(c => c.Method != null).ToList();
                what();
            }
            finally
            {
                sapi.Event.UnregisterEventBusListener(listener);
                mod.Config.DisabledMethods.Clear();
                mod.Config.DisabledMethods.AddRange(savedOff);
                mod.Config.EnergyEmc.Clear();
                foreach (var kv in savedPrices) mod.Config.EnergyEmc[kv.Key] = kv.Value;
                mod.Config.ChargeMethodEnergy = savedEnergy;
                mod.Config.ChargeMethodHeat = savedHeat;
                mod.Config.ChargeMethodWear = savedWear;
                mod.Config.ModRecipesLowerBaseValues = savedLower;
                mod.SaveConfig();
                mod.CollectMethods("self-test: done");
            }
            EmcMappingReport after = mod.RecalculateEmc("self-test: crafting methods removed");
            if (after == null) { Check(false, "methods: mapped again without the test methods"); return; }
            int changed = values.Count(kv => !after.Values.TryGetValue(kv.Key, out double v) || Math.Abs(v - kv.Value) > 1e-6) + after.Values.Keys.Count(k => !values.ContainsKey(k));
            Check(changed == 0 && mod.Methods.Fingerprint == fingerprintBefore, "methods: without the test methods every value is back as it was (" + changed + " differ)");
        }

        void CheckCosts() => WithTestMethods(() =>
        {
            Check(Math.Abs(Each("dark") - 328) < 0.01 && V("vintagee:matter-dark") <= 328.01, "methods: copper ingot 128 + 100 test power at 2 EMC = 328 a dark matter, and dark matter is worth at most that (" + Each("dark") + ", " + V("vintagee:matter-dark") + ")");
            Check(Math.Abs(Each("red") - 600) < 0.01 && V("vintagee:matter-red") <= 600.01, "methods: a 25% chance makes the output cost four runs: (128 + 22) / 0.25 = 600 (" + Each("red") + ", " + V("vintagee:matter-red") + ")");
            Check(Math.Abs(Each("plates") - 148) < 0.01 || Math.Abs(Each("plates") - (V("game:ingot-tinbronze") + 20)) < 0.01, "methods: {metal} fills in, and generator power is priced from what the engine burns: 128 + 10 × (32 / 16) = 148 (" + Each("plates") + ")");
            if (copperPlateBefore > 148) Check(V("game:metalplate-copper") <= 148.01, "methods: the copper plate takes the method's cheaper price (" + V("game:metalplate-copper") + ", was " + copperPlateBefore + ")");
            var plates = convs.Where(c => c.Method.Recipe.Code == "plates").ToList();
            Check(plates.Count == 2 && plates.All(c => c.Costs?.FirstOrDefault()?.PriceSource?.Contains("the test engine") == true), "methods: allowed variants make one copy per metal, priced by the generator (" + plates.Count + " copies, " + plates.FirstOrDefault()?.Costs?.FirstOrDefault()?.PriceSource + ")");
            Conversion stone = convs.FirstOrDefault(c => c.Method.Recipe.Code == "stone");
            ConversionInput wear = stone?.Inputs.FirstOrDefault(i => i.NoInfer);
            int dur = 0;
            try { CollectibleObject hammer = sapi.World.GetItem(new AssetLocation("game:hammer-copper")); dur = hammer?.GetMaxDurability(new ItemStack(hammer)) ?? 0; } catch { }
            Check(wear != null && dur > 0 && Math.Abs(wear.Quantity - 1.0 / dur) < 1e-9, "methods: a tool's wear costs 1 / its durability of the tool (" + wear?.Quantity + " of a hammer with " + dur + ")");
            var results = report.MethodResults;
            MethodRecipeResult typo = results.FirstOrDefault(rr => rr.Recipe.Code == "typo");
            MethodRecipeResult absentVariants = results.FirstOrDefault(rr => rr.Recipe.Code == "absentvariants");
            Check(absentVariants != null && absentVariants.Skipped != null && absentVariants.AbsentVariants != null && absentVariants.AbsentVariants.Contains("unobtainium"),
                "methods: a recipe whose allowed variants nothing loaded has is left out as one for another mod, not a mistake (" + absentVariants?.Skipped + ")");
            MethodRecipeResult linked = results.FirstOrDefault(rr => rr.Recipe.Code == "linked");
            Check(linked != null && linked.Skipped == null && linked.Conversions == 1 && convs.Any(c => c.Method.Recipe.Code == "linked" && c.Output?.Code.ToString() == "game:metalbit-copper"),
                "methods: two inputs with one name take the same variant: copper ingots and plates, not tin bronze ingots with iron plates (" + (linked == null ? "no result" : linked.Conversions + " copies" + (linked.Skipped != null ? ", " + linked.Skipped : "")) + ")");
            Check(typo != null && typo.Skipped != null && typo.BadCode == "game:ingot-coper", "methods: a code that matches nothing leaves the recipe out and names the code (" + typo?.Skipped + ")");
            Check(results.Any(rr => rr.Recipe.Method.Code == "vintagee:selftest-off" && rr.Disabled) && !convs.Any(c => c.Method.Method.Code == "vintagee:selftest-off"), "methods: a switched-off method makes nothing");
            Check(!report.SupersedeHits.Contains("NoSuchRecipeList"), "methods: a supersede entry that matches nothing is noted");
            Check(report.Methods == mod.Methods, "methods: the report keeps the methods it was mapped with");

            // Shared out, a byproduct, a weighted table, heat: through the mapper on a live server.
            Conversion split = convs.FirstOrDefault(c => c.Method.Recipe.Code == "split");
            Check(split != null && split.Output == null && split.JointOutputs != null && split.JointOutputs.Count() == 2, "methods: two outputs and no main are shared out (" + (split == null ? "no conversion" : (split.JointOutputs?.Count() ?? 0) + " shared") + ")");
            Conversion by = convs.FirstOrDefault(c => c.Method.Recipe.Code == "byproduct");
            Check(by != null && by.Output?.Code.ToString() == "vintagee:matter-red" && by.Returned != null && by.Returned.Any(b => b.Key.Code.ToString() == "game:metalbit-copper" && Math.Abs(b.Value - 2) < 1e-9)
                && by.Method.Byproducts != null && by.Method.Byproducts.Any(b => b.Code.ToString() == "game:metalbit-copper"), "methods: a main output and a byproduct: the byproduct is taken off its cost");
            Conversion table = convs.FirstOrDefault(c => c.Method.Recipe.Code == "table");
            double Share(Conversion c, string code) => c?.JointOutputs?.Where(o => o.Key.Code.ToString() == code).Select(o => o.Value).DefaultIfEmpty(0).First() ?? 0;
            Check(table != null && Math.Abs(Share(table, "game:nugget-nativecopper") - 0.75) < 1e-9 && Math.Abs(Share(table, "game:nugget-nativegold") - 0.25) < 1e-9,
                "methods: a oneOf table makes each by its weight: 3 to 1 is 0.75 and 0.25 (" + Share(table, "game:nugget-nativecopper") + ", " + Share(table, "game:nugget-nativegold") + ")");
            Conversion heated = convs.FirstOrDefault(c => c.Method.Recipe.Code == "heated");
            MethodCostLine heat = heated?.Costs?.FirstOrDefault(k => k.Kind == "heat");
            Check(heat != null && Math.Abs(heat.Amount - 10000) < 1e-6 && Math.Abs(heat.Emc - 10000 * report.MethodPrices.HeatRate) < 1e-6 && Math.Abs(heated.ExtraCost - 50000 - heat.Emc) < 1e-6,
                "methods: heat costs 1000 °C × 10 s at the fuel rate (" + heat?.Emc + " EMC at " + report.MethodPrices?.HeatRate + " per °C·s)");

            // A table by variant, alternatives, "like", steps, weights, a byproduct not waited for, fuel-only power.
            MethodRecipeResult Res(string code) => report.MethodResults.FirstOrDefault(rr => rr.Recipe.Method.Code == "vintagee:selftest-press" && rr.Recipe.Code == code);
            var tabled = convs.Where(c => c.Method.Recipe.Code == "tabled").ToList();
            Check(tabled.Count == 1 && tabled[0].Output?.Code.ToString() == "game:metalplate-copper" && Math.Abs(tabled[0].ExtraCost - 60000) < 1e-6 && Res("tabled")?.TableMisses == 1 && Res("tabled").Notes.Any(n => n.Contains("tinbronze")),
                "methods: a cost table gives copper 60000, and the tin bronze copy with no number is left out, saying why (" + tabled.Count + " copies; " + string.Join("; ", Res("tabled")?.Notes ?? new List<string>()) + ")");
            var alts = convs.Where(c => c.Method.Recipe.Code == "alts").ToList();
            Check(alts.Count == 1 && Math.Abs(alts[0].Inputs[0].Quantity - 2) < 1e-9 && Res("alts")?.FailedChoices == 1, "methods: one copy per anyOf choice that can be made, with its own amount (" + alts.Count + " copies, " + Res("alts")?.FailedChoices + " left out: " + Res("alts")?.ChoiceFailure + ")");
            var copied = convs.Where(c => c.Method.Recipe.Code == "copied").ToList();
            Check(copied.Count == 1 && Math.Abs(copied[0].ExtraCost - 80000) < 1e-6 && Math.Abs(copied[0].Inputs[0].Quantity - 2) < 1e-9, "methods: a recipe made with \"like\" has the copied ingredients and its own cost");
            Conversion stepped = convs.FirstOrDefault(c => c.Method.Recipe.Code == "stepped");
            Check(stepped != null && Math.Abs(stepped.Inputs[0].Quantity - 3) < 1e-9 && Math.Abs(stepped.ExtraCost - 30500) < 1e-6 && Math.Abs(stepped.Method.Seconds - 6) < 1e-9,
                "methods: steps on a live server: 3 × (1 ingot, 2 s, 10000 EMC) + 500 EMC (" + stepped?.Inputs.FirstOrDefault()?.Quantity + " ingots, " + stepped?.ExtraCost + " EMC, " + stepped?.Method.Seconds + " s)");
            Conversion weighted = convs.FirstOrDefault(c => c.Method.Recipe.Code == "weighted");
            Check(weighted?.JointShares != null && weighted.JointShares.SequenceEqual(new[] { 3.0, 1.0 }), "methods: shared-out outputs keep their weights (" + (weighted?.JointShares == null ? "none" : string.Join(", ", weighted.JointShares)) + ")");
            Conversion nowait = convs.FirstOrDefault(c => c.Method.Recipe.Code == "nowait");
            Check(nowait != null && nowait.IsOptionalReturn(Find("game:metalbit-copper")), "methods: a byproduct with \"waitForValue\": false is one the recipe doesn't wait for");
            Check(report.MethodPrices.Units.TryGetValue("vintagee:testfuel", out MethodUnitPrice fuelPrice) && fuelPrice.OnlyFromFuel, "methods: a unit only made from fuel is marked so in the prices");
            Conversion fuelled = convs.FirstOrDefault(c => c.Method.Recipe.Code == "fuelled"), darkConv = convs.FirstOrDefault(c => c.Method.Recipe.Code == "dark");
            Check(fuelled != null && EmcDiagnose.FreeEnergy(report.MethodPrices, fuelled).Count == 0 && darkConv != null && EmcDiagnose.FreeEnergy(report.MethodPrices, darkConv).Count == 1,
                "methods: the free-power check counts the test power but not the fuel-only power");
        });

        void CheckDoctorPages() => WithTestMethods(() =>
        {
            // The explanation and the doctor.
            Item dark = sapi.World.GetItem(new AssetLocation("vintagee:matter-dark"));
            string dump = EmcExplain.Dump(mod, sapi, new ItemStack(dark), null, false, "en").PlainText(sapi.World);
            Check(dump.Contains("Self-test press") && dump.Contains("of power at 2 EMC") && dump.Contains("made by the self-test") && !dump.Contains("vintagee:dumpgui"),
                "methods: /emc dump explains the method, its power and price, and the recipe's note (" + Line1(dump, "power") + ")");
            File.WriteAllText(Path.Combine(VintageEModSystem.DataFolder(sapi), "dump-methods-matter-dark.txt"), dump);
            string Diag(string action, string arg)
            {
                EmcReport r = EmcDiagnose.Run(mod, sapi, null, "en", action, arg, null);
                string text = r.PlainText(sapi.World);
                File.WriteAllText(Path.Combine(VintageEModSystem.DataFolder(sapi), "diagnose-methods-" + (action.Length == 0 ? "overview" : action) + (arg.Length > 0 ? "-" + arg.Replace(':', '_').Replace(' ', '_') : "") + ".txt"), text);
                Check(r.Lines.Count >= 3 && !text.Contains("vintagee:diag-") && !text.Contains("vintagee:dumpgui-"), $"methods: diagnose {action} {arg}: {r.Lines.Count} lines, every lang key found");
                return text;
            }
            string overview = Diag("", "");
            // Other mods (Vintage-E's own files for them) may send methods too: at least this one.
            Check(overview.Contains("Other mods' crafting methods") && Regex.IsMatch(Line1(overview, "Crafting methods:"), @"Crafting methods: [1-9]\d* mod\(s\)"), "methods: the check-up has the crafting-methods cards (" + Line1(overview, "Crafting methods:") + ")");
            Check(Line1(overview, "Free power:").Contains("from power alone (up to 20"), "methods: the check-up warns about the stone at 20 EMC a second from power, and not about the fuel-only power (" + Line1(overview, "Free power") + ")");
            Check(Regex.IsMatch(Line1(overview, "Recipes:"), @", [1-9]\d* left out"), "methods: the check-up counts the recipe left out (" + Line1(overview, "Recipes:") + ")");
            Check(overview.Contains("\"supersedes\" entries match no recipe list") && overview.Contains("NoSuchRecipeList"), "methods: the check-up names the supersede entry that matches nothing");
            // The check-up's own cards stay under its heading: the crafting methods come after them.
            int checkup = overview.IndexOf("Check-up", StringComparison.Ordinal), methodsAt = overview.IndexOf("Other mods' crafting methods", StringComparison.Ordinal), swings = overview.IndexOf("Value swings", StringComparison.Ordinal);
            Check(checkup >= 0 && methodsAt > checkup && (swings < 0 || swings < methodsAt), "methods: the crafting-methods heading comes after the check-up's own cards");
            string all = Diag("methods", "");
            Check(all.Contains("selftest-press") && all.Contains("dark") && all.Contains("Used: this is where the value comes from"), "methods: /emc methods lists the recipes and what became of them");
            string one = Diag("methods", "vintagee:selftest-press");
            Check(one.Contains("test power") && one.Contains("game:ingot-coper"), "methods: one method's report has its costs and the code that matches nothing (" + Line1(one, "coper") + ")");
            Check(Line1(one, "coper").Contains("game:ingot-copper"), "methods: the code that matches nothing gets a \"did you mean\" (" + Line1(one, "coper") + ")");
            Check(overview.Contains("only made by burning fuel"), "methods: the check-up's prices say which unit is only made from fuel");
            Check(one.Contains("anyOf choices left out") && one.Contains("has no number for"), "methods: the method's report says which anyOf choice and which table variant were left out");
            string check = Diag("methodcheck", "vintagee");
            Check(check.Contains("A worked example") && check.Contains("saved to"), "methods: methodcheck gives a worked example and writes the export");
            Check(File.Exists(Path.Combine(VintageEModSystem.DataFolder(sapi), "methods-vintagee.json")), "methods: the export file is written");
            string item = Diag("item", "vintagee:matter-dark");
            Check(item.Contains("Made by Self-test press"), "methods: the item report says which method makes it (" + Line1(item, "Made by") + ")");
            string trace = Diag("trace", "vintagee:matter-dark");
            Check(trace.Contains("of power at 2 EMC"), "methods: the trace shows the power cost");
            Diag("mod", "vintagee");
            Diag("draftmethods", "game");
            Diag("changes", "");
            foreach (string sym in new[] { "methodnovalue", "powercost", "powerfarm", "chancevalue" }) Diag("symptom", sym);
            string chance = Diag("symptom", "chancevalue");
            Check(chance.Contains("25%") && chance.Contains("about 4 runs"), "methods: the chance symptom explains the 1 / chance rule (" + Line1(chance, "runs") + ")");
            Diag("item", "game:nugget-nativecopper");
            string bits = Diag("item", "game:metalbit-copper");
            Check(bits.Contains("Made by Self-test press"), "methods: the item report lists a recipe that makes it as a byproduct (" + Line1(bits, "Made by") + ")");
            Diag("trace", "game:nugget-nativecopper");
            string bitsDump = EmcExplain.Dump(mod, sapi, new ItemStack(sapi.World.GetItem(new AssetLocation("game:metalbit-copper"))), null, false, "en").PlainText(sapi.World);
            Check(!bitsDump.Contains("vintagee:dumpgui"), "methods: /emc dump of something a method shares out has every lang key");
        });

        void CheckFixes() => WithTestMethods(() =>
        {
            // Fixes: the safe price (the stone's 100 units in 10 s at 2 EMC is 20 EMC a second: 0.1 a unit is 1 a second),
            // a price, the cost kinds, a method off and on, asking the mods again.
            string outcome = EmcDiagnose.ApplyFix(mod, null, "safeprice", "vintagee:testpower", "en");
            Check(mod.Config.EnergyEmc.TryGetValue("vintagee:testpower", out double safe) && Math.Abs(safe - 0.1) < 1e-9, "methods: the safe-price fix sets the most that stays under 1 EMC a second (" + outcome + ")");
            outcome = EmcDiagnose.ApplyFix(mod, null, "methodcost", "heat=false", "en");
            Check(!mod.Config.ChargeMethodHeat, "methods: the cost-kind fix switches heat costs off (" + outcome + ")");
            outcome = EmcDiagnose.ApplyFix(mod, null, "methodcost", "heat=true", "en");
            Check(mod.Config.ChargeMethodHeat, "methods: and on again (" + outcome + ")");
            outcome = EmcDiagnose.ApplyFix(mod, null, "energyprice", "vintagee:testpower=1", "en");
            Check(mod.Config.EnergyEmc.TryGetValue("vintagee:testpower", out double set) && set == 1 && outcome.Contains("testpower"), "methods: the price fix sets EnergyEmc (" + outcome + ")");
            outcome = EmcDiagnose.ApplyFix(mod, null, "method", "off:vintagee:selftest-press", "en");
            Check(mod.Config.DisabledMethods.Contains("vintagee:selftest-press"), "methods: the switch-off fix adds to DisabledMethods (" + outcome + ")");
            outcome = EmcDiagnose.ApplyFix(mod, null, "method", "on:vintagee:selftest-press", "en");
            Check(!mod.Config.DisabledMethods.Contains("vintagee:selftest-press"), "methods: the switch-on fix takes it out again (" + outcome + ")");
            // A wildcard entry is taken out by the method's own "switch on" link too, and the answer says which.
            mod.Config.DisabledMethods.Add("vintagee:selftest-p*");
            outcome = EmcDiagnose.ApplyFix(mod, null, "method", "on:vintagee:selftest-press", "en");
            Check(!mod.Config.DisabledMethods.Contains("vintagee:selftest-p*") && outcome.Contains("vintagee:selftest-p*"), "methods: switching a method on takes out a wildcard entry that switched it off (" + outcome + ")");
            outcome = EmcDiagnose.ApplyFix(mod, null, "methodsreload", "", "en");
            Check(outcome != null && !outcome.Contains("vintagee:diag") && mod.Methods.Docs.Any(dd => dd.Route == "code" && dd.ModId == "vintagee"), "methods: the fix that asks the mods again collects the methods (" + outcome + ")");
            // One variant switched off: "?name=value".
            mod.Config.DisabledMethods.Add("vintagee:selftest-press/plates?metal=tinbronze");
            report = mod.RecalculateEmc("self-test: crafting methods, price 1");
            var platesNow = report?.Conversions.Where(c => c.Method?.Recipe.Code == "plates").ToList() ?? new List<Conversion>();
            MethodRecipeResult platesResult = report?.MethodResults.FirstOrDefault(rr => rr.Recipe.Code == "plates");
            Check(platesNow.Count == 1 && platesNow[0].Output?.Code.ToString() == "game:metalplate-copper" && platesResult?.DisabledVariants == 1,
                "methods: DisabledMethods switches off one variant with \"?metal=tinbronze\" (" + platesNow.Count + " copies left, " + platesResult?.DisabledVariants + " off)");
            convs = report?.Conversions.Where(c => c.Method != null).ToList() ?? new List<Conversion>();
            Check(report != null && Math.Abs(Each("dark") - 228) < 0.01 && V("vintagee:matter-dark") <= 228.01, "methods: with the price at 1, dark matter costs 128 + 100 = 228 (" + Each("dark") + ")");

            // A mod saying its methods changed is counted (the remap it asks for comes a second later).
            // When it comes, the methods are those of the last mapping again (the clean-up below maps with them), so it
            // collects and doesn't remap.
            int asked = mod.MethodChangeRequests.TryGetValue("vintagee", out int n0) ? n0 : 0;
            sapi.Event.PushEvent(MethodRegistry.ChangedEvent, new StringAttribute("vintagee"));
            Check(mod.MethodChangeRequests.TryGetValue("vintagee", out int n1) && n1 == asked + 1, "methods: vintagee:methodschanged is heard");
        });

        void CheckServerCopy() => WithTestMethods(() =>
        {
            List<string> copiedFiles = null;
            try
            {
                // The server's own documents: a copy of a mod's methods replaces them, and an edit to it counts on the next collect.
                // Under a name of the test's own, so a server's real copy is never touched.
                string copyPath = Path.Combine(MethodRegistry.ServerPath, "vintagee-selftest-copy.json");
                if (File.Exists(copyPath)) File.Delete(copyPath);
                string copyError = EmcCommands.CopyMethodDocs(mod, "vintagee", "en", out copiedFiles, "vintagee-selftest-copy");
                MethodDoc serverDoc = mod.Methods.Docs.FirstOrDefault(dd => dd.FromServer && dd.Source.EndsWith("vintagee-selftest-copy.json", StringComparison.Ordinal));
                MethodDoc codeDoc = mod.Methods.Docs.FirstOrDefault(dd => dd.Route == "code" && dd.ModId == "vintagee");
                Check(copyError == null && serverDoc != null && serverDoc.Usable && serverDoc.Methods.Any(mt => mt.Code == "vintagee:selftest-press") && codeDoc != null && codeDoc.Methods.Count == 0
                    && codeDoc.Problems.Any(p => !p.Error && p.Message.Contains("replaced by the server's")),
                    "methods: /emc methods copy writes the mod's methods to ModConfig, and the copy replaces the mod's (" + (copyError ?? string.Join("; ", codeDoc?.Problems ?? new List<MethodProblem>())) + ")");
                if (copyError == null && File.Exists(copyPath))
                {
                    var edited = JObject.Parse(File.ReadAllText(copyPath));
                    edited["methods"][0]["recipes"][0]["costs"]["energy"]["amount"] = 50;
                    File.WriteAllText(copyPath, edited.ToString());
                    mod.CollectMethods("self-test: an edited server copy");
                    MethodRecipe darkCopy = mod.Methods.AllMethods.FirstOrDefault(mt => mt.Code == "vintagee:selftest-press")?.Recipes.FirstOrDefault(rc => rc.Code == "dark");
                    Check(darkCopy != null && darkCopy.Method.Doc.FromServer && darkCopy.Costs.Energy.Count == 1 && darkCopy.Costs.Energy[0].Amount == 50, "methods: an edit to the server's copy counts on the next collect, without a restart");
                }
                foreach (string f in copiedFiles) if (File.Exists(f)) File.Delete(f);
                copiedFiles.Clear();
                mod.CollectMethods("self-test: server copy removed");
            }
            finally { foreach (string f in copiedFiles ?? new List<string>()) try { if (File.Exists(f)) File.Delete(f); } catch { } }
        });

        /// <summary>A recipe another mod sends (here under the base game's mod id "survival") that makes a temporal gear for less than its base value.</summary>
        const string GearDocument = @"{ ""format"": 1, ""methods"": [ { ""code"": ""survival:selftest-gearpress"", ""name"": ""Self-test gear press"",
            ""recipes"": [ { ""inputs"": [ { ""code"": ""game:ingot-copper"" } ], ""outputs"": [ { ""code"": ""game:gear-temporal"" } ], ""costs"": { ""emc"": 100 } } ] } ] }";

        void OnGearCollect(string eventName, ref EnumHandling handling, IAttribute data)
        {
            if (data is ITreeAttribute tree) tree.SetString("survival", GearDocument);
        }

        /// <summary>1.29.6: a cheaper recipe from another mod lowers a value Vintage-E sets itself; ModRecipesLowerBaseValues off keeps it.</summary>
        void CheckModRecipeLowersBase()
        {
            EmcMappingReport before = mod.LastReport;
            if (before == null) { Check(false, "base values: EMC not mapped"); return; }
            var values = before.Values.ToDictionary(kv => kv.Key, kv => kv.Value);
            CollectibleObject gear = sapi.World.GetItem(new AssetLocation("game:gear-temporal"));
            CollectibleObject copper = sapi.World.GetItem(new AssetLocation("game:ingot-copper"));
            double gearBefore = gear != null && values.TryGetValue(gear, out double g0) ? g0 : 0;
            // A loaded mod may already make the gear for less (Vintage Engineering's temporal forge): then its base value is what it was before.
            bool alreadyLowered = gear != null && before.LoweredBase.ContainsKey(gear);
            double gearBase = alreadyLowered ? before.LoweredBase[gear].was : gearBefore;
            int loweredBefore = before.LoweredBase.Count;
            Check(gear != null && copper != null && gearBase >= 4096 - 0.01 && (alreadyLowered || before.Origins.TryGetValue(gear, out string o0) && o0 == "base value"),
                "base values: the temporal gear's base value is 4096 (" + gearBase + (alreadyLowered ? ", lowered to " + gearBefore + " by a loaded mod" : "") + ")");
            bool saved = mod.Config.ModRecipesLowerBaseValues;
            EventBusListenerDelegate listener = OnGearCollect;
            sapi.Event.RegisterEventBusListener(listener, 0.5, MethodRegistry.CollectEvent);
            try
            {
                mod.Config.ModRecipesLowerBaseValues = true;
                mod.CollectMethods("self-test: a mod's cheaper temporal gear");
                EmcMappingReport report = mod.RecalculateEmc("self-test: a mod's cheaper temporal gear");
                if (report == null) { Check(false, "base values: mapped with the mod's recipe"); return; }
                double cu = report.Values.TryGetValue(copper, out double c1) ? c1 : 0, gv = report.Values.TryGetValue(gear, out double g1) ? g1 : 0;
                report.Origins.TryGetValue(gear, out string origin);
                double expect = Math.Min(cu + 100, alreadyLowered ? gearBefore : double.MaxValue);
                Check(cu > 0 && Math.Abs(gv - expect) < 0.01 && report.LoweredBase.ContainsKey(gear) && origin != null && origin.Contains("cheaper than its base value of 4096"),
                    "base values: another mod's recipe that makes a temporal gear for less lowers it to the cheapest such recipe's cost (" + gv + "; copper ingot " + cu + " + 100; " + origin + ")");
                mod.Config.ModRecipesLowerBaseValues = false;
                report = mod.RecalculateEmc("self-test: base values kept");
                double kept = report != null && report.Values.TryGetValue(gear, out double g2) ? g2 : 0;
                Check(Math.Abs(kept - gearBase) < 0.01 && report.LoweredBase.Count == 0, "base values: with ModRecipesLowerBaseValues off the temporal gear keeps its base value (" + kept + ")");
            }
            finally
            {
                sapi.Event.UnregisterEventBusListener(listener);
                mod.Config.ModRecipesLowerBaseValues = saved;
                mod.CollectMethods("self-test: base values done");
            }
            EmcMappingReport after = mod.RecalculateEmc("self-test: the mod's recipe removed");
            if (after == null) { Check(false, "base values: mapped again without the mod's recipe"); return; }
            int changed = values.Count(kv => !after.Values.TryGetValue(kv.Key, out double v) || Math.Abs(v - kv.Value) > 1e-6) + after.Values.Keys.Count(k => !values.ContainsKey(k));
            Check(changed == 0 && after.LoweredBase.Count == loweredBefore, "base values: without the mod's recipe every value is back as it was (" + changed + " differ, " + after.LoweredBase.Count + " lowered by loaded mods, as before)");
        }

        /// <summary>A drafted method file for every loaded mod whose recipe data Vintage-E can't read (the 50-mod test reads them to write Vintage-E's own method files).</summary>
        void DraftForUnseenMods()
        {
            List<string> domains = EmcDiagnose.UnseenDomains(mod, sapi);
            Line("methods: " + domains.Count + " mod(s) keep recipe data Vintage-E can't read: " + string.Join(", ", domains));
            foreach (string domain in domains.Take(40))
            {
                EmcReport r = EmcDiagnose.Run(mod, sapi, null, "en", "draftmethods", domain, null);
                string text = r.PlainText(sapi.World);
                File.WriteAllText(Path.Combine(VintageEModSystem.DataFolder(sapi), "diagnose-draftmethods-" + domain + ".txt"), text);
                // A draft with nothing in it must say why (a folder whose files aren't recipe objects, say).
                Check(!text.Contains("vintagee:diag-") && (!text.Contains("Drafted 0 method(s)") || text.Contains("left out of the draft")), "methods: drafted a method file for " + domain + " (" + Line1(text, "Drafted") + ")");
            }
            // And the author's check for every mod that sends crafting methods (Vintage-E's own files for other mods included).
            foreach (string domain in mod.Methods.Mods.Where(m => m != VintageEModSystem.ModId).Take(40).ToList())
            {
                string text = EmcDiagnose.Run(mod, sapi, null, "en", "methodcheck", domain, null).PlainText(sapi.World);
                File.WriteAllText(Path.Combine(VintageEModSystem.DataFolder(sapi), "diagnose-methodcheck-" + domain + ".txt"), text);
                Check(!text.Contains("vintagee:diag-"), "methods: checked the crafting methods of " + domain + " (" + Line1(text, " used, ") + ")");
            }
        }

        static string Line1(string text, string word)
        {
            foreach (string line in text.Split('\n')) if (line.Contains(word)) return line.Trim();
            return "";
        }
    }
}
