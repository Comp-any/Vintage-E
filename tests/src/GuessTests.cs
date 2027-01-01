using System;
using TestHarness;
using Vintagestory.API.Common;

namespace VintageE
{
    /// <summary>How things without a value of their own get one: placement states, guesses from variants, building in stages.</summary>
    public sealed class GuessTests : VeTest
    {
        GuessTests(Ctx c) : base(c) { }

        [QuickTest] static void OreGuesses(Ctx c) => new GuessTests(c).CheckOres();
        [QuickTest] static void LensRecipeValues(Ctx c) => new GuessTests(c).CheckLenses();
        [QuickTest] static void FencePieceValues(Ctx c) => new GuessTests(c).CheckFences();
        [QuickTest] static void KilnColourValues(Ctx c) => new GuessTests(c).CheckShingles();
        [QuickTest] static void SailboatStages(Ctx c) => new GuessTests(c).CheckBoats();
        [QuickTest] static void CheeseSliceValues(Ctx c) => new GuessTests(c).CheckCheese();
        [QuickTest] static void AxeMoldGuess(Ctx c) => new GuessTests(c).CheckMolds();

        string OriginOf(string code)
        {
            CollectibleObject c = (CollectibleObject)sapi.World.GetBlock(new AssetLocation(code)) ?? sapi.World.GetItem(new AssetLocation(code));
            if (c is Block b && b.Id == 0) c = sapi.World.GetItem(new AssetLocation(code));
            if (c == null) return "missing";
            return mod.LastReport?.Origins != null && mod.LastReport.Origins.TryGetValue(c, out string o) ? o : (mod.Emc.HasValue(c) ? "?" : "no value");
        }

        double ValueOf(string code)
        {
            CollectibleObject c = (CollectibleObject)sapi.World.GetBlock(new AssetLocation(code));
            if (c == null || c.Id == 0) c = sapi.World.GetItem(new AssetLocation(code));
            return c == null ? -1 : mod.Emc.GetValue(c);
        }

        bool Mapped()
        {
            EmcMappingReport r = mod.LastReport;
            if (r == null) Check(false, "values are mapped");
            return r != null;
        }

        void CheckOres()
        {
            if (!Mapped()) return;
            EmcMappingReport r = mod.LastReport;
            Line($"guesses: {r.SiblingCount} look/placement variants, {r.OtherModCount} other mods' variants, {r.FuelCount} fuel, {r.FoodCount} food, {r.GuessCount} other variants, {r.DefaultCount} defaults; {r.Missing.Count} missing");
            string cinnabar = OriginOf("game:ore-cinnabar-andesite");
            Line("cinnabar ore: " + ValueOf("game:ore-cinnabar-andesite") + " (" + cinnabar + ")");
            Check(!cinnabar.Contains("quartz"), "cinnabar ore isn't priced like quartz");
            string loose = OriginOf("game:looseores-cinnabar-andesite-free");
            Line("loose cinnabar: " + ValueOf("game:looseores-cinnabar-andesite-free") + " (" + loose + ")");
            Check(!loose.Contains("nativegold"), "loose cinnabar isn't priced like gold-bearing quartz");
        }

        void CheckLenses()
        {
            if (!Mapped()) return;
            string lens = OriginOf("vintagee:gadget-hyperkineticlens");
            Line("hyperkinetic lens: " + ValueOf("vintagee:gadget-hyperkineticlens") + " (" + lens + ")");
            Check(lens.StartsWith("grid"), "the lenses are valued from their recipes");
        }

        void CheckFences()
        {
            if (!Mapped()) return;
            string fence = OriginOf("game:woodenfence-acacia-e-free");
            Line("fence piece: " + ValueOf("game:woodenfence-acacia-e-free") + " (" + fence + ")");
            Check(fence.Contains("placement state") && Math.Abs(ValueOf("game:woodenfence-acacia-e-free") - ValueOf("game:woodenfence-acacia-ew-free")) < 1e-6, "fence pieces are worth the fence");
        }

        void CheckShingles()
        {
            if (!Mapped()) return;
            string brown = OriginOf("game:shingle-burned-brown");
            Line("brown shingle: " + ValueOf("game:shingle-burned-brown") + " (" + brown + "), black shingle: " + ValueOf("game:shingle-burned-black"));
            Check(brown.Contains("beehive kiln") && Math.Abs(ValueOf("game:shingle-burned-brown") - ValueOf("game:shingle-burned-black")) < 1e-6, "kiln-coloured shingles cost the same clay as the others");
            Check(ValueOf("game:slantedroofing-agedthatch-east-free") > 0, "aged thatch roofing has a value");
        }

        void CheckBoats()
        {
            if (!Mapped()) return;
            string boat = OriginOf("game:boat-sailed-oak");
            Line("oak sailboat: " + ValueOf("game:boat-sailed-oak") + " (" + (boat.Length > 120 ? boat.Substring(0, 120) + "..." : boat) + ")");
            Check(boat.StartsWith("built in stages") && ValueOf("game:boat-sailed-oak") > ValueOf("game:boat-raft-oak"), "sailboats are valued from their build stages");
        }

        void CheckCheese()
        {
            if (!Mapped()) return;
            double four = ValueOf("game:cheese-cheddar-4slice"), two = ValueOf("game:cheese-cheddar-2slice");
            Line($"cheddar: 4 slices {four}, 2 slices {two} ({OriginOf("game:cheese-cheddar-2slice")})");
            Check(four > 0 && Math.Abs(two - four / 2) < 0.01, "half a cheese is worth half a cheese");
        }

        void CheckMolds()
        {
            if (!Mapped()) return;
            string mold = OriginOf("game:toolmold-black-fired-axe");
            Line("black axe mold: " + ValueOf("game:toolmold-black-fired-axe") + " (" + mold + ")");
            Check(!mold.Contains("anvil"), "the axe mold isn't priced like the anvil mold");
        }
    }
}
