using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using TestHarness;

namespace VintageE
{
    /// <summary>
    /// Other mods' crafting methods (1.23.0), the first half: reads documents from strings (every key, every problem) and fills
    /// readers' templates. What the solver and a running server make of them: MethodSolverTests and MethodLiveTests.
    /// </summary>
    public sealed class MethodParserTests : VeTest
    {
        MethodParserTests(Ctx c) : base(c) { }

        [QuickTest] static void MethodDocumentIsRead(Ctx c) => new MethodParserTests(c).CheckDocument();
        [QuickTest] static void MethodDocumentProblems(Ctx c) => new MethodParserTests(c).CheckProblems();
        [QuickTest] static void MethodNamedInputs(Ctx c) => new MethodParserTests(c).CheckNamedInputs();
        [QuickTest] static void MethodOwnDocumentReplacesOurs(Ctx c) => new MethodParserTests(c).CheckReplaced();
        [QuickTest] static void MethodTablesFormulasAndSteps(Ctx c) => new MethodParserTests(c).CheckTablesAndSteps();
        [QuickTest] static void MethodReaderFormulas(Ctx c) => new MethodParserTests(c).CheckReaderFormulas();
        [QuickTest] static void MethodDocumentsNotUsable(Ctx c) => new MethodParserTests(c).CheckNotUsable();
        [QuickTest] static void MethodReaders(Ctx c) => new MethodParserTests(c).CheckMethodReaders();

        static MethodDoc ParseTest(string json) => MethodParser.Parse(json, "vintagee", "self-test", "file", null);

        void CheckDocument()
        {
            MethodDoc d = ParseTest(@"{
                ""format"": 1,
                ""energyUnits"": { ""testpower"": { ""name"": ""TP"", ""emcPerUnit"": 2, ""generators"": [ { ""burns"": ""game:charcoal"", ""makes"": 16 } ] } },
                ""methods"": [ {
                    ""code"": ""press"", ""name"": ""Press"", ""kind"": ""processing"", ""machine"": ""block:vintagee:transmutationtable"", ""supersedes"": [ ""SomeRecipe"" ],
                    ""recipes"": [
                        { ""code"": ""a"", ""inputs"": [ { ""code"": ""game:ingot-*"", ""name"": ""metal"", ""quantity"": 2, ""allowedVariants"": [ ""copper"" ] }, { ""code"": ""game:waterportion"", ""litres"": 1.5, ""returns"": { ""code"": ""game:bucket"" } } ],
                          ""tools"": [ { ""code"": ""game:hammer-*"", ""wear"": 1, ""breakChance"": ""5%"" } ],
                          ""outputs"": [ { ""code"": ""game:metalplate-{metal}"", ""main"": true }, { ""code"": ""game:metalbit-{metal}"", ""quantity"": { ""avg"": 2, ""var"": 1 }, ""chance"": ""25%"" } ],
                          ""costs"": { ""energy"": [ { ""unit"": ""testpower"", ""amount"": 400 } ], ""heat"": { ""temperature"": 900, ""seconds"": 10 }, ""seconds"": 4, ""emc"": 3 },
                          ""note"": ""hello"" },
                        { ""code"": ""b"", ""inputs"": [ { ""code"": ""game:stone-granite"" } ], ""oneOf"": [ { ""code"": ""game:nugget-nativecopper"", ""weight"": 3 }, { ""code"": ""game:nugget-nativegold"", ""weight"": 1 } ] }
                    ] } ] }");
            Check(d.Usable && d.Format == 1 && d.Methods.Count == 1 && d.Methods[0].Recipes.Count == 2, "methods: a document is read (" + d.Methods.Count + " methods, " + d.RecipeCount + " recipes, " + string.Join("; ", d.Problems) + ")");
            MethodDef m = d.Methods.FirstOrDefault();
            MethodRecipe a = m?.Recipes.FirstOrDefault();
            Check(m != null && m.Code == "vintagee:press" && m.Kind == ConversionKind.Processing && m.Supersedes.Contains("SomeRecipe") && m.Machine == "block:vintagee:transmutationtable", "methods: a method's code gets its domain, its kind, machine and supersedes are read");
            Check(d.Units.TryGetValue("vintagee:testpower", out MethodEnergyUnit u) && u.EmcPerUnit == 2 && u.Generators.Count == 1 && u.Generators[0].Makes == 16, "methods: an energy unit with a suggested price and a generator");
            Check(a != null && a.Inputs.Count == 2 && a.Inputs[0].Name == "metal" && a.Inputs[0].Quantity == 2 && a.Inputs[0].AllowedVariants?.Contains("copper") == true, "methods: a named input with a quantity and allowed variants");
            Check(a != null && a.Inputs[1].IsLitres && a.Inputs[1].Quantity == 1.5 && a.Inputs[1].Returns?.Code == "game:bucket", "methods: litres and what's handed back");
            Check(a != null && a.Tools.Count == 1 && a.Tools[0].Wear == 1 && Math.Abs(a.Tools[0].BreakChance - 0.05) < 1e-12, "methods: a tool with wear and a percent break chance");
            Check(a != null && a.Outputs.Count == 2 && a.Outputs[0].Main && a.Outputs[1].Quantity == 2 && Math.Abs(a.Outputs[1].Chance - 0.25) < 1e-12, "methods: a main output, an average amount ({ avg, var }) and \"25%\"");
            Check(a != null && a.Costs.Energy.Count == 1 && a.Costs.Energy[0].Unit == "vintagee:testpower" && a.Costs.HeatTemperature == 900 && a.Costs.HeatSeconds == 10 && a.Costs.Seconds == 4 && a.Costs.Emc == 3 && a.Note == "hello",
                "methods: every kind of cost and the note");
            MethodRecipe b = m?.Recipes.ElementAtOrDefault(1);
            Check(b != null && b.OneOf.Count == 2 && b.OneOf[0].Weight == 3, "methods: a oneOf table with weights");
            Check(!string.IsNullOrEmpty(d.Canonical), "methods: the document's text is kept for the cache's fingerprint");
            Check(MethodSnapshot.IsDisabled(m, a, new[] { "vintagee" }) && MethodSnapshot.IsDisabled(m, a, new[] { "vintagee:press" }) && MethodSnapshot.IsDisabled(m, a, new[] { "vintagee:press/a" })
                && !MethodSnapshot.IsDisabled(m, a, new[] { "vintagee:press/b" }) && MethodSnapshot.IsDisabled(m, a, new[] { "vintagee:pr*" }), "methods: DisabledMethods takes a mod, a method, one recipe or a wildcard");
        }

        void CheckProblems()
        {
            // Problems: each with where it is.
            MethodDoc bad = ParseTest(@"{ ""format"": 1, ""methodz"": [], ""methods"": [ { ""code"": ""x"", ""recipes"": [
                { ""code"": ""chance"", ""inputs"": [ { ""code"": ""game:stone-granite"" } ], ""outputs"": [ { ""code"": ""game:gravel-granite"", ""chance"": 1.5 } ] },
                { ""code"": ""wild"", ""inputs"": [ { ""code"": ""game:stone-granite"" } ], ""outputs"": [ { ""code"": ""game:gravel-*"" } ] },
                { ""code"": ""noname"", ""inputs"": [ { ""code"": ""game:stone-granite"" } ], ""outputs"": [ { ""code"": ""game:gravel-{rock}"" } ] },
                { ""code"": ""twostars"", ""inputs"": [ { ""code"": ""game:*-*"", ""name"": ""rock"" } ], ""outputs"": [ { ""code"": ""game:gravel-{rock}"" } ] },
                { ""code"": ""nothing"", ""outputs"": [ { ""code"": ""game:gravel-granite"" } ] },
                { ""code"": ""twomains"", ""inputs"": [ { ""code"": ""game:stone-granite"" } ], ""outputs"": [ { ""code"": ""game:gravel-granite"", ""main"": true }, { ""code"": ""game:sand-granite"", ""main"": true } ] },
                { ""code"": ""ok"", ""inputs"": [ { ""code"": ""game:stone-granite"", ""quantiy"": 2 } ], ""outputs"": [ { ""code"": ""game:gravel-granite"" } ] }
            ] } ] }");
            string P(string path) => string.Join("; ", bad.Problems.Where(p => p.Path.Contains(path)).Select(p => p.ToString()));
            Check(bad.Problems.Any(p => p.Path == "methodz" && p.Message.Contains("did you mean \"methods\"")), "methods: an unknown key is named with a \"did you mean\" (" + P("methodz") + ")");
            Check(bad.Problems.Any(p => p.Error && p.Path.EndsWith(".chance") && p.Message.Contains("over 100%")), "methods: a chance over 100% is refused (" + P("chance") + ")");
            Check(bad.Problems.Any(p => p.Error && p.Message.Contains("can't be a wildcard")), "methods: an output can't be a wildcard");
            Check(bad.Problems.Any(p => p.Error && p.Message.Contains("{rock} has nothing to fill it")), "methods: a {name} no input names is refused");
            Check(bad.Problems.Any(p => p.Error && p.Message.Contains("exactly one *")), "methods: a named input needs exactly one *");
            Check(bad.Problems.Any(p => p.Error && p.Message.Contains("from nothing")), "methods: a recipe with no inputs and no costs is refused");
            Check(bad.Problems.Any(p => p.Error && p.Message.Contains("more than one output is marked")), "methods: two main outputs are refused");
            Check(bad.Methods.Count == 1 && bad.Methods[0].Recipes.Count == 1 && bad.Methods[0].Recipes[0].Code == "ok" && bad.Problems.Any(p => p.Path.EndsWith("quantiy") && p.Message.Contains("\"quantity\"")),
                "methods: only the good recipe is kept, a misspelt key is a warning with a suggestion (" + bad.Methods.FirstOrDefault()?.Recipes.Count + " kept)");
        }

        void CheckNamedInputs()
        {
            // Named inputs: a name on an exact code is ignored, two inputs with one name are linked, more than 8 names are refused,
            // "true" as a string, an empty input list with a worn tool, a typed machine code, the default code by position.
            MethodDoc rules = ParseTest(@"{ ""format"": 1, ""methods"": [ { ""code"": ""r"", ""machine"": ""block:mypress-*"", ""recipes"": [
                { ""inputs"": [ { ""code"": ""game:stone-granite"", ""name"": ""rock"" } ], ""outputs"": [ { ""code"": ""game:gravel-granite"", ""main"": ""true"" } ] },
                { ""code"": ""off"", ""enabled"": ""false"", ""inputs"": [ { ""code"": ""game:stone-granite"" } ], ""outputs"": [ { ""code"": ""game:gravel-granite"" } ] },
                { ""code"": ""dup"", ""inputs"": [ { ""code"": ""game:ingot-*"", ""name"": ""m"" }, { ""code"": ""game:plate-*"", ""name"": ""m"" } ], ""outputs"": [ { ""code"": ""game:gravel-granite"" } ] },
                { ""code"": ""many"", ""inputs"": [ { ""code"": ""game:a-*"", ""name"": ""a"" }, { ""code"": ""game:b-*"", ""name"": ""b"" }, { ""code"": ""game:c-*"", ""name"": ""c"" }, { ""code"": ""game:d-*"", ""name"": ""d"" }, { ""code"": ""game:e-*"", ""name"": ""e"" },
                    { ""code"": ""game:f-*"", ""name"": ""f"" }, { ""code"": ""game:g-*"", ""name"": ""g"" }, { ""code"": ""game:h-*"", ""name"": ""h"" }, { ""code"": ""game:i-*"", ""name"": ""i"" } ], ""outputs"": [ { ""code"": ""game:gravel-granite"" } ] },
                { ""code"": ""toolonly"", ""tools"": [ { ""code"": ""game:hammer-copper"", ""wear"": 1 } ], ""outputs"": [ { ""code"": ""game:gravel-granite"" } ] }
            ] } ] }");
            MethodDef rm = rules.Methods.FirstOrDefault();
            Check(rm != null && rm.Machine == "block:vintagee:mypress-*", "methods: a typed machine code gets its domain after \"block:\" (" + rm?.Machine + ")");
            Check(rm != null && rm.Recipes.Any(rc => rc.Code == "#1" && rc.Inputs[0].Name == null && rc.Outputs[0].Main), "methods: a name on an exact code is ignored, and \"true\" as a string counts (" + string.Join("; ", rules.Problems) + ")");
            Check(rm != null && rm.SwitchedOffInDocument == 1 && !rm.Recipes.Any(rc => rc.Code == "off"), "methods: \"enabled\": \"false\" switches a recipe off, and is counted");
            Check(!rules.Problems.Any(p => p.Message.Contains("two inputs are named")) && rm != null && rm.Recipes.Any(rc => rc.Code == "dup") && rules.Problems.Any(p => p.Error && p.Message.Contains("more than 8 named inputs")),
                "methods: two inputs with one name are kept (they're linked to one variant), and more than 8 names are refused");
            Check(rm != null && rm.Recipes.Any(rc => rc.Code == "toolonly"), "methods: a recipe with only a worn tool is kept (its wear is the cost)");
        }

        void CheckReplaced()
        {
            // A mod's own document comes before Vintage-E's file for it, whatever its methods are called; a document from another
            // mod the file also needs (Butchering's needs A Culinary Artillery) doesn't count.
            const string Gravel = @"""recipes"": [ { ""inputs"": [ { ""code"": ""game:stone-granite"" } ], ""outputs"": [ { ""code"": ""game:gravel-granite"" } ] } ]";
            MethodDoc standIn = MethodParser.Parse(@"{ ""format"": 1, ""requiresMod"": ""survival"", ""domain"": ""survivalassets"", ""methods"": [ { ""code"": ""survivalassets:press"", " + Gravel + " } ] }",
                "vintagee", "assets/vintagee/config/vintagee-methods/survival.json", "file", null);
            MethodDoc pair = MethodParser.Parse(@"{ ""format"": 1, ""requiresMod"": [ ""essentials"", ""survival"" ], ""methods"": [ { ""code"": ""essentials:kneading"", " + Gravel + " } ] }",
                "vintagee", "assets/vintagee/config/vintagee-methods/essentials.json", "file", null);
            MethodDoc ownCode = MethodParser.Parse(@"{ ""format"": 1, ""methods"": [ { ""code"": ""mypress"", " + Gravel + " } ] }", "survival", "code (survival)", "code", null);
            var replaceDocs = new List<MethodDoc> { standIn, pair, ownCode };
            MethodRegistry.MarkReplaced(replaceDocs, dd => null);
            Check(standIn.StandIn && standIn.ReplacedBy == "code (survival)" && !standIn.Usable && ownCode.ReplacedBy == null && ownCode.Usable && pair.ReplacedBy == null && pair.Usable,
                "methods: a mod's own document (from its code) replaces Vintage-E's file for it, and not the file for a mod that only needs it (" + standIn.ReplacedBy + "; " + pair.ReplacedBy + ")");
            MethodDoc ownFile = MethodParser.Parse(@"{ ""format"": 1, ""methods"": [ { ""code"": ""press"", " + Gravel + " } ] }", "survivalassets", "assets/survivalassets/config/vintagee-methods/press.json", "file", null);
            MethodRegistry.MarkReplaced(new List<MethodDoc> { standIn, ownFile }, dd => null);
            Check(standIn.ReplacedBy == ownFile.Source, "methods: a mod's own file under its asset domain replaces Vintage-E's file for it too (" + standIn.ReplacedBy + ")");
            MethodRegistry.MarkReplaced(new List<MethodDoc> { standIn, ownFile }, dd => dd == ownFile ? "somemod" : null);
            Check(standIn.ReplacedBy == null && standIn.Usable, "methods: a mod's own document that waits for a mod that isn't loaded doesn't replace Vintage-E's");
        }

        void CheckTablesAndSteps()
        {
            // Numbers by variant, formulas, alternatives, "like", "steps", names with capitals, either-mod requirements, a domain.
            MethodDoc more = ParseTest(@"{ ""format"": 1, ""domain"": ""game"", ""requiresMod"": [ ""game"", ""nosuchmod|game"" ],
                ""energyUnits"": { ""fuelpower"": { ""emcPerUnit"": 1, ""onlyFromFuel"": true } },
                ""methods"": [ { ""code"": ""vintagee:more"", ""recipes"": [
                { ""code"": ""base"", ""inputs"": [ { ""code"": ""ingot-*"", ""name"": ""Metal-Kind"", ""quantity"": { ""by"": ""Metal-Kind"", ""values"": { ""iron"": 3, ""copper"": ""=1+1"" }, ""default"": 1 } } ],
                  ""tools"": [ { ""code"": ""hammer-copper"", ""wear"": 2, ""quantity"": 2 } ],
                  ""outputs"": [ { ""code"": ""metalplate-{Metal-Kind}"", ""share"": 3 }, { ""code"": ""metalbit-{Metal-Kind}"", ""waitForValue"": false } ],
                  ""costs"": { ""energy"": { ""unit"": ""fuelpower"", ""amount"": { ""by"": ""Metal-Kind"", ""values"": { ""iron"": 600 }, ""default"": 400 } }, ""seconds"": ""=4 * 5"" } },
                { ""code"": ""copy"", ""like"": ""base"", ""costs"": { ""seconds"": 2 } },
                { ""code"": ""alts"", ""inputs"": [ { ""anyOf"": [ { ""code"": ""fat-rendered"" }, { ""code"": ""lard"", ""quantity"": 10 } ] } ], ""outputs"": [ { ""code"": ""candle"" } ] },
                { ""code"": ""steps"", ""outputs"": [ { ""code"": ""gear-rusty"" } ], ""steps"": [
                    { ""inputs"": [ { ""code"": ""ingot-iron"" } ], ""costs"": { ""seconds"": 2, ""emc"": 1, ""heat"": { ""temperature"": 900, ""seconds"": 5 } }, ""repeat"": 3 },
                    { ""tools"": [ { ""code"": ""hammer-iron"", ""wear"": 1 } ], ""costs"": { ""emc"": 4 } } ] },
                { ""code"": ""badby"", ""inputs"": [ { ""code"": ""ingot-*"", ""name"": ""metal"" } ], ""outputs"": [ { ""code"": ""metalplate-{metal}"" } ], ""costs"": { ""emc"": { ""by"": ""nope"", ""values"": { ""iron"": 1 } } } },
                { ""code"": ""badformula"", ""inputs"": [ { ""code"": ""ingot-iron"", ""quantity"": ""=2 *"" } ], ""outputs"": [ { ""code"": ""metalplate-iron"" } ] },
                { ""code"": ""nested"", ""inputs"": [ { ""anyOf"": [ { ""anyOf"": [ { ""code"": ""a"" } ] } ] } ], ""outputs"": [ { ""code"": ""b"" } ] },
                { ""code"": ""nolike"", ""like"": ""later"" }
            ] } ] }");
            MethodDef mm = more.Methods.FirstOrDefault();
            MethodRecipe Rc(string code) => mm?.Recipes.FirstOrDefault(rc => rc.Code == code);
            MethodRecipe rb = Rc("base"), rcopy = Rc("copy"), ralts = Rc("alts"), rsteps = Rc("steps");
            var caps = new Dictionary<string, string> { ["Metal-Kind"] = "copper" };
            Check(rb != null && rb.Inputs[0].Name == "Metal-Kind" && rb.Outputs[0].Code == "game:metalplate-{Metal-Kind}" && rb.Inputs[0].Get("quantity", 1, caps) == 2
                && rb.Inputs[0].Get("quantity", 1, new Dictionary<string, string> { ["Metal-Kind"] = "gold" }) == 1,
                "methods: names may have capitals and dashes, a table gives the number by variant (with a formula in it, and a default), codes take the document's domain (" + string.Join("; ", more.Problems) + ")");
            Check(rb != null && rb.Costs.EnergyTables.Count == 1 && rb.Costs.EnergyTables[0].TryGet(new Dictionary<string, string> { ["Metal-Kind"] = "iron" }, out double ironPower) && ironPower == 600 && rb.Costs.Seconds == 20,
                "methods: a cost may be a table by variant, and seconds a formula (=4 * 5 is 20)");
            Check(rb != null && rb.Tools[0].Quantity == 2 && rb.Outputs[0].Share == 3 && !rb.Outputs[1].WaitForValue && more.Units.TryGetValue("game:fuelpower", out MethodEnergyUnit fu) && fu.OnlyFromFuel,
                "methods: a tool's quantity, an output's share, waitForValue and onlyFromFuel are read");
            Check(rcopy != null && rcopy.Inputs.Count == 1 && rcopy.Costs.Seconds == 2 && rcopy.Costs.Energy.Count == 1 && rcopy.Outputs.Count == 2, "methods: \"like\" copies an earlier recipe, with the keys given put in its place (\"costs\" key by key)");
            Check(ralts != null && ralts.Inputs[0].AnyOf?.Count == 2 && ralts.Inputs[0].AnyOf[1].Quantity == 10, "methods: an anyOf slot holds its alternatives, each with its own amount");
            Check(rsteps != null && rsteps.Inputs.Count == 1 && rsteps.Inputs[0].Quantity == 3 && rsteps.Costs.Seconds == 6 && rsteps.Costs.Emc == 7 && rsteps.Costs.Heat.Count == 1 && rsteps.Costs.Heat[0].Seconds == 15 && rsteps.Tools.Count == 1,
                "methods: steps add up: 3 × (1 ingot, 2 s, 1 EMC, 5 s of heat) + a hammer and 4 EMC is 3 ingots, 6 s, 7 EMC, 15 s of heat (" + rsteps?.Inputs.FirstOrDefault()?.Quantity + ", " + rsteps?.Costs.Seconds + ", " + rsteps?.Costs.Emc + ")");
            Check(Rc("badby") == null && more.Problems.Any(p => p.Message.Contains("\"by\": \"nope\"")), "methods: a table by a name no input has is refused");
            Check(Rc("badformula") == null && more.Problems.Any(p => p.Message.Contains("doesn't work")), "methods: a broken formula is refused, saying why (" + more.Problems.FirstOrDefault(p => p.Message.Contains("formula"))?.Message + ")");
            Check(Rc("nested") == null && Rc("nolike") == null && more.Problems.Any(p => p.Message.Contains("another anyOf")) && more.Problems.Any(p => p.Message.Contains("\"like\": no recipe")), "methods: anyOf in anyOf, and \"like\" of a recipe that doesn't come before, are refused");
            Check(more.RequiresMods.Contains("nosuchmod|game") && more.Requires("nosuchmod") && more.Requires("game"), "methods: requiresMod takes \"a|b\" for either mod");
        }

        void CheckReaderFormulas()
        {
            // Formulas in a reader's template: fields, the entry around ("$^"), a map's key ("$@key"), count().
            var grid = JObject.Parse(@"{ ""pattern"": [ ""PPP"", ""_S_"" ], ""load"": 4, ""secs"": 30, ""ingredients"": { ""P"": { ""code"": ""game:plank-oak"" }, ""S"": { ""code"": ""game:stick"" } } }");
            var filled = MethodParser.Eval(JObject.Parse(@"{ ""energy"": ""=$load * $secs / 20"", ""inputs"": [ { ""each"": ""$ingredients"", ""code"": ""$code"", ""quantity"": ""=count($^pattern, $@key)"" } ], ""gone"": ""=$nosuchfield * 2"" }"), grid) as JObject;
            var made = filled?["inputs"] as JArray;
            Check(filled != null && (double)filled["energy"] == 6 && made?.Count == 2 && (double)made[0]["quantity"] == 3 && (double)made[1]["quantity"] == 1 && filled["gone"] == null,
                "methods: a reader's formulas work out fields, the entry around them and a map's key, and leave out a formula whose field is missing (" + filled?.ToString(Newtonsoft.Json.Formatting.None) + ")");
            // A minus after a field is a minus; default() fills in for a field the data hasn't got; formulas never throw.
            var minus = MethodParser.Eval(JObject.Parse(@"{ ""a"": ""=$x-$y"", ""b"": ""=$x-1"", ""c"": ""=default($nope, 4) * $y"", ""d"": ""=round($x, $s)"" }"), JObject.Parse(@"{ ""x"": 10, ""y"": 3, ""s"": ""NaN"" }")) as JObject;
            Check(minus != null && (double)minus["a"] == 7 && (double)minus["b"] == 9 && (double)minus["c"] == 12 && minus["d"]?.Type == JTokenType.String && ((string)minus["d"]).StartsWith("=!", StringComparison.Ordinal),
                "methods: \"=$x-$y\" is a subtraction, default() fills in a missing field, and a bad number is an error, not a crash (" + minus?.ToString(Newtonsoft.Json.Formatting.None) + ")");
            // A slot's alternatives read from data, as Butchering's kneading recipes keep them.
            var slots = MethodParser.Eval(JObject.Parse(@"{ ""inputs"": [ { ""each"": ""$ingredients"", ""anyOf"": [ { ""each"": ""$inputs"", ""code"": ""$code"", ""quantity"": ""$quantity"" } ] } ] }"),
                JObject.Parse(@"{ ""ingredients"": [ { ""inputs"": [ { ""code"": ""game:fat"", ""quantity"": 1 }, { ""code"": ""x:lard"", ""quantity"": 10 } ] }, { ""inputs"": [ { ""nocode"": 1 } ] } ] }")) as JObject;
            Check((slots?["inputs"] as JArray)?.Count == 1 && ((JArray)slots["inputs"])[0]["anyOf"] is JArray two && two.Count == 2, "methods: a reader reads a slot's alternatives, and leaves out a slot none of whose alternatives has a code");
        }

        void CheckNotUsable()
        {
            MethodDoc newer = ParseTest(@"{ ""format"": 2, ""methods"": [] }");
            Check(!newer.Usable && newer.Error != null && newer.Error.Contains("newer"), "methods: a newer format is left out, saying to update (" + newer.Error + ")");
            MethodDoc notJson = ParseTest("{ not json");
            Check(!notJson.Usable && notJson.Error != null && notJson.Error.Contains("JSON"), "methods: a document that isn't JSON is left out (" + notJson.Error + ")");
            MethodDoc noFormat = ParseTest(@"{ ""methods"": [ { ""code"": ""x"", ""recipes"": [ { ""inputs"": [ { ""code"": ""game:stone-granite"" } ], ""outputs"": [ { ""code"": ""game:gravel-granite"" } ] } ] } ] }");
            Check(noFormat.Usable && noFormat.Format == 1 && noFormat.Problems.Any(p => p.Path == "format"), "methods: no format reads as format 1 with a warning");
            MethodDoc odd = ParseTest(@"{ ""format"": 1, ""methods"": { ""code"": ""x"" } }");
            Check(!odd.Usable, "methods: \"methods\" that isn't a list leaves the document out");
            MethodDoc shapes = ParseTest(@"{ ""format"": 1, ""methods"": [ { ""code"": ""x"", ""recipes"": [ { ""inputs"": { ""code"": 5 }, ""outputs"": [ 7 ] } ] } ] }");
            Check(shapes.Usable && shapes.RecipeCount == 0 && shapes.Problems.Any(p => p.Error), "methods: wrong shapes deep inside leave that recipe out, not the server");
        }

        void CheckMethodReaders()
        {
            JObject source = JObject.Parse(@"{ ""Die"": ""plate"", ""input"": ""game:ingot-*"", ""InputQuantity"": 2, ""Output"": ""game:metalplate-{wildcard}"", ""Seconds"": 4,
                ""Steps"": [ { ""Item"": ""game:stick"", ""N"": 1 }, { ""Item"": ""game:rope"", ""N"": 2 } ] }");
            JObject template = JObject.Parse(@"{ ""inputs"": [ { ""code"": ""$Input"", ""quantity"": ""$InputQuantity"", ""name"": ""wildcard"" }, { ""code"": ""$Input2"" }, { ""each"": ""$Steps"", ""code"": ""$Item"", ""quantity"": ""$N"" } ],
                ""tools"": [ { ""code"": ""vintagee:die-${Die}"" } ], ""outputs"": [ { ""code"": ""$output"" } ], ""costs"": { ""seconds"": ""$Seconds"" } }");
            var filled = MethodParser.Eval(template, source) as JObject;
            Check(filled != null && (string)filled["inputs"]?[0]?["code"] == "game:ingot-*" && (int?)filled["inputs"]?[0]?["quantity"] == 2, "methods: a reader fills $Field from the source, ignoring case (" + filled?.ToString(Newtonsoft.Json.Formatting.None) + ")");
            Check(filled != null && (filled["inputs"] as JArray)?.Count == 3 && (string)filled["inputs"][1]["code"] == "game:stick" && (string)filled["inputs"][2]["code"] == "game:rope",
                "methods: a reader leaves out a stack whose code is missing, and \"each\" makes one per element");
            Check(filled != null && (string)filled["tools"]?[0]?["code"] == "vintagee:die-plate" && (double?)filled["costs"]?["seconds"] == 4, "methods: ${Field} inside a longer string");
            Check(MethodParser.Walk(source, "steps.1.item")?.ToString() == "game:rope", "methods: a dotted path walks into lists");
            // Read through the parser: the reader's recipe becomes a normal recipe (here with sapi, from attributes).
            MethodDoc d = MethodParser.Parse(@"{ ""format"": 1, ""methods"": [ { ""code"": ""reader"", ""readers"": [ { ""from"": ""attribute"", ""collectible"": ""block:game:nosuchblock-*"", ""attribute"": ""x"", ""recipe"": { ""inputs"": [], ""outputs"": [] } } ] } ] }",
                "vintagee", "self-test", "file", sapi);
            Check(d.Problems.Any(p => p.Error && p.Message.Contains("no block or item matches")), "methods: a reader whose blocks don't exist says so");
            // The game's barrel recipes, read the way a mod's own would be: stacks without a domain get the files' ("game").
            MethodDoc assets = MethodParser.Parse(@"{ ""format"": 1, ""methods"": [ { ""code"": ""barrel"", ""readers"": [ { ""from"": ""assets"", ""folder"": ""recipes/barrel"", ""domain"": ""game"",
                ""recipe"": { ""code"": ""$code"", ""inputs"": [ { ""each"": ""$ingredients"", ""code"": ""$code"", ""type"": ""$type"", ""quantity"": ""$quantity"", ""litres"": ""$litres"", ""name"": ""$name"", ""allowedVariants"": ""$allowedVariants"", ""skipVariants"": ""$skipVariants"" } ],
                    ""outputs"": [ { ""code"": ""$output.code"", ""type"": ""$output.type"", ""quantity"": ""$output.stackSize"", ""litres"": ""$output.litres"" } ] } } ] } ] }",
                "vintagee", "self-test", "file", sapi);
            MethodRecipe read = assets.Methods.FirstOrDefault()?.Recipes.FirstOrDefault();
            Check(assets.Usable && assets.Methods.Count == 1 && assets.Methods[0].ReadRecipes > 0 && read != null && read.Outputs.All(o => o.Code.StartsWith("game:", StringComparison.Ordinal)),
                "methods: an assets reader makes recipes from the game's own recipe files, in their domain (" + assets.Methods.FirstOrDefault()?.ReadRecipes + " recipes made, " + assets.Problems.Count(p => p.Error) + " left out; first: " + read?.Outputs.FirstOrDefault()?.Code
                + (assets.Problems.Count > 0 ? "; e.g. " + assets.Problems[0] : "") + ")");
            // "each" over an object goes through its values (grid recipes keep their ingredients as a map).
            var mapped = MethodParser.Eval(JObject.Parse(@"{ ""inputs"": [ { ""each"": ""$ingredients"", ""code"": ""$code"" } ] }"), JObject.Parse(@"{ ""ingredients"": { ""P"": { ""code"": ""game:a"" }, ""S"": { ""code"": ""game:b"" } } }")) as JObject;
            Check((mapped?["inputs"] as JArray)?.Count == 2, "methods: \"each\" over a map makes one per value");
        }
    }
}
