using System;
using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace VintageE
{
    /// <summary>Realistic crafting routes next to the grid ones, and the CraftingMethods setting.</summary>
    public sealed class CraftingRouteTests : VeTest
    {
        CraftingRouteTests(Ctx c) : base(c) { }

        [QuickTest] static void CraftingRoutesAreThere(Ctx c) => new CraftingRouteTests(c).CheckRoutesThere();
        [QuickTest] static void CraftingMethodsSwitchRoutesOff(Ctx c) => new CraftingRouteTests(c).CheckSwitching();
        [QuickTest] static void EmcFollowsTheCheaperRoute(Ctx c) => new CraftingRouteTests(c).CheckRouteValues();

        void CheckRoutesThere()
        {
            string mode = CraftingRoutes.Normalize(mod.Config.CraftingMethods);
            Check(CraftingRoutes.Normalize("grid") == CraftingRoutes.Grid && CraftingRoutes.Normalize("REALISTIC") == CraftingRoutes.Realistic && CraftingRoutes.Normalize("") == CraftingRoutes.Both,
                "crafting methods: Grid / Realistic / Both are read from the setting (this server: " + mode + ")");
            var problems = new List<string>();
            foreach (string code in CraftingRoutes.SmeltInputs)
            {
                CollectibleObject c = (CollectibleObject)sapi.World.GetItem(new AssetLocation(code)) ?? sapi.World.GetBlock(new AssetLocation(code));
                if (c?.CombustibleProps?.SmeltedStack?.ResolvedItemstack?.Collectible?.Code?.Domain != "vintagee") problems.Add(code + " doesn't smelt into a Vintage-E item");
            }
            foreach (string code in CraftingRoutes.GrindInputs)
            {
                Item c = sapi.World.GetItem(new AssetLocation(code));
                if (c?.GrindingProps?.GroundStack?.ResolvedItemstack?.Collectible?.Code?.Domain != "vintagee") problems.Add(code + " doesn't grind into covalence dust");
            }
            int grid = CraftingRoutes.GridRoutes(sapi.World).Count(r => r.Enabled), smith = CraftingRoutes.SmithingRoutes(sapi).Count(), barrel = CraftingRoutes.BarrelRoutes(sapi).Count();
            if (grid != 9) problems.Add(grid + " of the 9 grid routes found");
            if (smith < 1) problems.Add("no smithing recipe for the iron band");
            if (barrel < 1) problems.Add("no barrel recipe for covalence dust");
            Check(mode != CraftingRoutes.Both || problems.Count == 0,
                $"both crafting routes are there: 5 smelting, 2 quern, {smith} smithing, {barrel} barrel, {grid} grid" + (problems.Count > 0 ? " (" + string.Join("; ", problems) + ")" : ""));
        }

        void CheckSwitching()
        {
            // Switching: what Realistic and Grid would switch off (put back straight after; the mapping has already run).
            if (CraftingRoutes.Normalize(mod.Config.CraftingMethods) != CraftingRoutes.Both) return;
            var gridOn = CraftingRoutes.GridRoutes(sapi.World).Where(r => r.Enabled).ToList();
            var smithOn = CraftingRoutes.SmithingRoutes(sapi).Where(r => r.Enabled).ToList();
            var barrelOn = CraftingRoutes.BarrelRoutes(sapi).Where(r => r.Enabled).ToList();
            int smithCount = sapi.GetSmithingRecipes().Count, barrelCount = sapi.GetBarrelRecipes().Count;
            int offRealistic;
            bool gridAllOff, smithStillOn;
            try
            {
                offRealistic = CraftingRoutes.ApplyRecipes(sapi, CraftingRoutes.Realistic);
                Check(sapi.GetSmithingRecipes().Count == smithCount && sapi.GetBarrelRecipes().Count == barrelCount, $"on Realistic nothing is missing from the smithing and barrel lists ({smithCount} and {barrelCount})");
                gridAllOff = CraftingRoutes.GridRoutes(sapi.World).All(r => !r.Enabled);
                smithStillOn = smithOn.All(r => r.Enabled);
            }
            finally { foreach (var r in gridOn) r.Enabled = true; }
            // What the game's own anvil and barrel go by: the anvil asks the ingot which recipes it has, the barrel
            // walks its list. Both with every route on, and then on Grid.
            Item ironIngot = sapi.World.GetItem(new AssetLocation("game:ingot-iron"));
            int AnvilOurs() => ((ironIngot as IAnvilWorkable)?.GetMatchingRecipes(new ItemStack(ironIngot)) ?? new List<SmithingRecipe>()).Count(r => r?.Output?.Code?.Domain == "vintagee");
            int BarrelOurs() => (sapi.GetBarrelRecipes() ?? new List<BarrelRecipe>()).Count(r => r?.Output?.Code?.Domain == "vintagee");
            int anvilBoth = AnvilOurs(), barrelBoth = BarrelOurs();
            // The two lists as they are (Realistic has just been tried and put back: it must have left them whole).
            var smithList = sapi.GetSmithingRecipes().ToList();
            var barrelList = sapi.GetBarrelRecipes().ToList();
            var taken = new List<CraftingRoutes.TakenOut>();
            int offGrid, anvilGrid, barrelGrid, againOff;
            bool realisticAllOff, othersStay;
            try
            {
                offGrid = CraftingRoutes.ApplyRecipes(sapi, CraftingRoutes.Grid, taken);
                realisticAllOff = smithOn.All(r => !r.Enabled) && barrelOn.All(r => !r.Enabled);
                anvilGrid = AnvilOurs();
                barrelGrid = BarrelOurs();
                othersStay = sapi.GetSmithingRecipes().SequenceEqual(smithList.Where(r => r?.Output?.Code?.Domain != "vintagee"))
                    && sapi.GetBarrelRecipes().SequenceEqual(barrelList.Where(r => r?.Output?.Code?.Domain != "vintagee"));
                againOff = CraftingRoutes.ApplyRecipes(sapi, CraftingRoutes.Grid);
            }
            // Back as they were, in their old places: the tests after this one use these recipes.
            finally { CraftingRoutes.PutBack(taken); }
            bool allBack = sapi.GetSmithingRecipes().SequenceEqual(smithList) && sapi.GetBarrelRecipes().SequenceEqual(barrelList) && smithOn.All(r => r.Enabled) && barrelOn.All(r => r.Enabled);
            Check(othersStay && againOff == 0, $"on Grid every other mod's and the game's own smithing and barrel recipes stay ({smithList.Count - smithOn.Count} and {barrelList.Count - barrelOn.Count}), and a second go finds nothing more to take out ({againOff})");
            Check(allBack, $"put back, the smithing and barrel lists are as they were, in the same order ({sapi.GetSmithingRecipes().Count} of {smithList.Count} and {sapi.GetBarrelRecipes().Count} of {barrelList.Count})");
            Check(anvilBoth >= 1 && barrelBoth >= 1, $"with every route on, the anvil offers Vintage-E's iron band for an iron ingot and the barrel has its covalence dust recipe ({anvilBoth} and {barrelBoth})");
            Check(anvilGrid == 0, $"on Grid the anvil no longer offers a Vintage-E recipe for an iron ingot ({anvilGrid} still offered)");
            Check(barrelGrid == 0, $"on Grid the barrel has no Vintage-E recipe left to use ({barrelGrid} still there)");
            Check(offRealistic == gridOn.Count && gridAllOff && smithStillOn && offGrid == smithOn.Count + barrelOn.Count && realisticAllOff,
                $"crafting methods: Realistic switches off the {offRealistic} grid routes, Grid the {offGrid} smithing and barrel routes");
        }

        void CheckRouteValues()
        {
            string mode = CraftingRoutes.Normalize(mod.Config.CraftingMethods);
            // EMC follows the cheapest route: the realistic ones cost less than the grid's.
            double V(string code) { Item it = sapi.World.GetItem(new AssetLocation(code)); return it == null ? 0 : mod.Emc.GetValue(new ItemStack(it)); }
            double aet = V("vintagee:alchemicalfuel-aeternalisfuel"), dark = V("vintagee:matter-dark"), red = V("vintagee:matter-red"), gear = V("game:gear-temporal"), stone = V("vintagee:philosophersstone");
            // No route may make more than it takes: 1 aeternalis → 4 mobius on the grid, so heating must take at least 4 back.
            double mob = V("vintagee:alchemicalfuel-mobiusfuel"), coal = V("vintagee:alchemicalfuel-alchemicalcoal");
            Check(coal > 0.5 && mob >= 3.99 * coal && aet >= 3.99 * mob, $"alchemical fuels keep their 4:1 steps (coal {coal:0.#}, mobius {mob:0.#}, aeternalis {aet:0.#}): no loop gains fuel");
            Check(mode == CraftingRoutes.Grid || (dark > 0 && dark <= 6 * aet + 0.01 && red > 0 && red <= 3 * dark + 0.01 && stone > 0 && (gear <= 0 || stone <= gear + 0.01)),
                $"EMC follows the cheaper realistic routes (aeternalis {aet:0.#}, dark matter {dark:0.#} ≤ 6×, red matter {red:0.#} ≤ 3× dark, philosopher's stone {stone:0.#} vs temporal gear {gear:0.#})");
        }
    }
}
