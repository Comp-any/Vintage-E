using System;
using System.IO;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace VintageE
{
    /// <summary>What things are worth: fixed values, values from recipes, and what has none.</summary>
    public sealed class ValueTests : VeTest
    {
        ValueTests(Ctx c) : base(c) { }

        [QuickTest] static void ListOfValues(Ctx c) => new ValueTests(c).CheckValues();
        [QuickTest] static void ValuesAndFreeIngredients(Ctx c) => new ValueTests(c).CheckRules();
        [QuickTest] static void TomeIsCreativeOnly(Ctx c) => new ValueTests(c).CheckTome();
        [QuickTest] static void RedMatterPedestalValue(Ctx c) => new ValueTests(c).CheckRedPedestal();
        [QuickTest] static void ClutterValue(Ctx c) => new ValueTests(c).CheckClutter();
        [QuickTest] static void EverlastingGlueCost(Ctx c) => new ValueTests(c).CheckGlue();
        [QuickTest] static void MissingValuesHaveReasons(Ctx c) => new ValueTests(c).CheckReasons();

        CollectibleObject C(string code) => (CollectibleObject)sapi.World.GetItem(new AssetLocation(code)) ?? sapi.World.GetBlock(new AssetLocation(code));
        double V(string code) => mod.Emc.GetValue(C(code));

        void CheckValues()
        {
            // Primitive Survival adds fish eggs (0.2 + 0.2, worth 16 each) to what an adult fish is processed into.
            double bass = sapi.ModLoader.IsModEnabled("primitivesurvival") ? 118.4 : 112.0;
            foreach (var (code, expectMin, expectMax) in new[] { ("game:fat", 1.0, 64.0), ("game:fat-rendered", 1.0, 64.0), ("game:gem-emerald-rough", 2048.0, 2048.0), ("game:gem-diamond-rough", 8192.0, 8192.0),
                ("game:creature-fish-freshwater-bass-largemouth-adult", bass - 0.01, bass + 0.01), ("game:jonasparts-tank01", 1024.0, 1024.0),
                ("game:creature-trader-female-artisan-cold", 0.0, 0.0), ("game:locatormap-treasures", 0.0, 0.0),
                ("game:lore-paper", 0.0, 0.0), ("game:metal-parts", 1.0, 1000.0), ("game:nightvisiondevice", 4096.0, 4096.0),
                ("game:ore-fluorite", 32.0, 64.0), ("game:ore-fluorite-limestone", 1.0, 1000.0),
                // Trader price 53.66, but the grid makes 6 from saltpeter, sulfur and coal for 25.8 each: the recipe wins.
                ("game:blastingpowder", 1.0, 30.0),
                // Free-EMC fixes: a ribcage is worth its 4 bones; crystallized ore its nugget; steel follows blister steel.
                ("game:bonyremains-ribcage", 96.0, 96.0), ("game:crystalizedore-poor-quartz_nativegold-andesite", 102.0, 103.0),
                ("game:ingot-steel", 256.0, 400.0), ("game:hide-pelt-bear-brown-head", 1.0, 200.0) })
            {
                CollectibleObject c = (CollectibleObject)sapi.World.GetItem(new AssetLocation(code)) ?? sapi.World.GetBlock(new AssetLocation(code));
                double v = c == null ? -1 : mod.Emc.GetValue(c);
                Check(v >= expectMin && v <= expectMax, $"value of {code} = {v} (expected {expectMin}-{expectMax})");
            }
            foreach (string code in new[] { "game:altar-north", "vintagee:furnace-dark-cold", "vintagee:trinket-voidring" })
            {
                CollectibleObject c = (CollectibleObject)sapi.World.GetBlock(new AssetLocation(code)) ?? sapi.World.GetItem(new AssetLocation(code));
                Line($"value of {code} = {(c == null ? "missing" : mod.Emc.GetValue(c).ToString())}");
            }
        }

        /// <summary>The bone arrow, the free schematic and the translocator and its part.</summary>
        void CheckRules()
        {
            EmcMappingReport report = mod.LastReport;
            double flint = V("game:arrow-flint"), bone = V("game:arrow-bone");
            Check(flint > 0 && Math.Abs(bone - flint) < 1e-6, $"bone arrow is worth a flint arrow: {EmcFormat.Format(bone)} / {EmcFormat.Format(flint)}");

            CollectibleObject schematic = C("game:schematic-customtranslocator");
            Check(schematic != null && report.Free.Contains(schematic) && report.Blacklisted.Contains(schematic) && V("game:schematic-customtranslocator") <= 0,
                "custom translocator schematic is a free ingredient (blacklisted, no value)");
            // The illuminal divergent manifold (translocator part) is a free ingredient too, so translocators get a value.
            CollectibleObject part = C("game:tobtlocatorpart");
            var tobt = sapi.World.Collectibles.Where(c => c.Code?.Domain == "game" && c.Code.Path.StartsWith("tobtlocator-")).ToList();
            Check(part != null && report.Free.Contains(part) && tobt.Count > 0 && tobt.All(c => !report.Blacklisted.Contains(c)),
                $"translocator part is a free ingredient and {tobt.Count} rickety translocators are off the blacklist");
            foreach (CollectibleObject t in tobt.Take(1))
            {
                string why = report.MissingWhy.TryGetValue(t, out string w) ? w : null;
                Check(mod.Emc.GetValue(t) > 0, $"{t.Code} has a value: {(why == null ? EmcFormat.Format(mod.Emc.GetValue(t)) + " EMC" : why)}");
            }
        }

        void CheckTome()
        {
            CollectibleObject tome = C("vintagee:gadget-tomeofknowledge");
            bool tomeRecipe = sapi.World.GridRecipes.Any(r => r.Output?.Code != null && r.Output.Code.ToString() == "vintagee:gadget-tomeofknowledge");
            Check(tome != null && !tomeRecipe && V("vintagee:gadget-tomeofknowledge") <= 0, "Tome of Knowledge has no recipe and no EMC value");
        }

        void CheckRedPedestal()
        {
            CollectibleObject dmPed = C("vintagee:pedestal-empty"), rmPed = C("vintagee:redmatterpedestal-empty");
            Check(rmPed is Block rb && rb.Attributes?["pedestalRange"].AsFloat(1) == 2 && rb.Attributes?["pedestalPower"].AsFloat(1) == 2,
                "red matter pedestal: twice the range and power");
            Check(V("vintagee:redmatterpedestal-empty") > V("vintagee:pedestal-empty") && V("vintagee:pedestal-empty") > 0,
                $"red matter pedestal is worth more than the dark one: {EmcFormat.Format(V("vintagee:redmatterpedestal-empty"))} > {EmcFormat.Format(V("vintagee:pedestal-empty"))}");
        }

        void CheckClutter()
        {
            // Clutter: the plain block isn't priced from a trader's typed stack, and clutter can't be made typeless.
            CollectibleObject clutter = C("game:clutter");
            if (clutter != null && mod.LastReport?.Origins != null)
            {
                mod.LastReport.Origins.TryGetValue(clutter, out string clutterOrigin);
                Check(clutterOrigin == null || !clutterOrigin.StartsWith("trader", StringComparison.Ordinal), "clutter: the plain block isn't priced by a trader's typed stack (" + (clutterOrigin ?? "no value") + ")");
                int typed = mod.LastReport.Variants != null && mod.LastReport.Variants.TryGetValue(clutter, out var cv) ? cv.Count : 0;
                Check(StackDataUtil.NeedsData(clutter) && mod.Emc.StackData.KindOf(clutter) == StackDataKind.Material, "clutter: needs its type and keeps it (" + typed + " typed values from traders)");
            }
        }

        void CheckGlue()
        {
            // The everlasting glue: exists, and a use costs what a litre of pitch glue is worth.
            CollectibleObject glue = C("vintagee:gadget-eternalglue");
            double glueCost = ItemEmcGadget.GlueCost(mod);
            Check(glue != null && glueCost > 0 && glueCost < 1000, "everlasting glue: exists, a use costs " + EmcFormat.Format(glueCost) + " EMC");
        }

        void CheckReasons()
        {
            EmcMappingReport report = mod.LastReport;
            // Loops and reasons.
            Line($"value loops: {report.Loops.Count}, settled loops: {report.SettledLoops.Count}");
            foreach (var loop in report.Loops.Take(5)) Line(MissingAnalysis.LoopText(loop));
            Check(report.Missing.All(c => report.MissingWhy.ContainsKey(c)), "every missing item has a reason");
        }
    }
}
