using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace VintageE
{
    /// <summary>
    /// Two ways to make Vintage-E's progression items: the crafting grid (ProjectE's recipes) and the game's own
    /// systems ("realistic": heating in a firepit or forge, the quern, the anvil, the barrel), which cost less. The
    /// server's CraftingMethods setting picks Grid, Realistic or Both; the EMC mapping then values each item by the
    /// cheapest route that's switched on.
    ///
    /// Realistic routes (assets): smelting on alchemical coal → mobius → aeternalis → dark matter → red matter and on
    /// the temporal gear → philosopher's stone (combustibleProps, patches/realistic-crafting.json); quern grinding of
    /// iron ingots and rough diamonds into covalence dust; a barrel recipe for low covalence dust; a smithing recipe
    /// for the iron band. The grid recipes they replace are named "vintagee:gridroute-…".
    ///
    /// Switched off by changing the loaded definitions on each side (the server before the mapping; the player's game
    /// when it has its items and when it has the server's recipes), so a world needs a restart to change it.
    /// </summary>
    public static class CraftingRoutes
    {
        public const string WorldKey = "vintageeCraftingMethods";
        public const string Both = "Both", Grid = "Grid", Realistic = "Realistic";
        public const string GridRoutePrefix = "gridroute-";

        /// <summary>The game's or Vintage-E's items that smelt or grind into Vintage-E items on a realistic route.</summary>
        public static readonly string[] SmeltInputs =
        {
            "vintagee:alchemicalfuel-alchemicalcoal", "vintagee:alchemicalfuel-mobiusfuel", "vintagee:alchemicalfuel-aeternalisfuel",
            "vintagee:matter-dark", "game:gear-temporal",
        };
        public static readonly string[] GrindInputs = { "game:ingot-iron", "game:gem-diamond-rough" };

        public static string Normalize(string mode)
        {
            string m = (mode ?? "").Trim().ToLowerInvariant();
            if (m == "grid" || m == "crafting" || m == "craftinggrid") return Grid;
            if (m == "realistic" || m == "game") return Realistic;
            return Both;
        }

        static bool Ours(AssetLocation code) => code?.Domain == "vintagee";

        /// <summary>The grid recipes that have a realistic route (switched off in Realistic).</summary>
        public static IEnumerable<GridRecipe> GridRoutes(IWorldAccessor world) =>
            (world.GridRecipes ?? new List<GridRecipe>()).Where(r => r?.Name != null && Ours(r.Name) && r.Name.Path.StartsWith(GridRoutePrefix, StringComparison.Ordinal));

        public static IEnumerable<SmithingRecipe> SmithingRoutes(ICoreAPI api) =>
            (api.GetSmithingRecipes() ?? new List<SmithingRecipe>()).Where(r => Ours(r?.Output?.Code));

        public static IEnumerable<BarrelRecipe> BarrelRoutes(ICoreAPI api) =>
            (api.GetBarrelRecipes() ?? new List<BarrelRecipe>()).Where(r => Ours(r?.Output?.Code));

        /// <summary>Switch the item properties (smelting, grinding) for this mode. Returns how many were switched off.</summary>
        public static int ApplyProperties(ICoreAPI api, string mode)
        {
            if (Normalize(mode) != Grid) return 0;
            int n = 0;
            foreach (string code in SmeltInputs)
            {
                CollectibleObject c = Find(api.World, code);
                CombustibleProperties cp = c?.CombustibleProps;
                if (cp?.SmeltedStack != null && Ours(cp.SmeltedStack.Code)) { cp.SmeltedStack = null; cp.MeltingPoint = 0; n++; }
            }
            foreach (string code in GrindInputs)
            {
                CollectibleObject c = Find(api.World, code);
                if (c?.GrindingProps?.GroundStack != null && Ours(c.GrindingProps.GroundStack.Code)) { c.GrindingProps = null; n++; }
            }
            return n;
        }

        /// <summary>A recipe taken out of one of the game's lists, with where it was, so a test can put it back.</summary>
        public class TakenOut
        {
            public System.Collections.IList List;
            public object Recipe;
            public int Index;
        }

        /// <summary>
        /// Switch the recipes for this mode. Returns how many were switched off. The crafting grid leaves out a recipe
        /// that is marked as off, so Realistic only marks. The anvil and the barrel use every recipe in the game's
        /// lists whether it is marked or not (1.29.20: on Grid the iron band was still offered on the anvil), so for
        /// Grid Vintage-E's own smithing and barrel recipes are also taken out of those lists. On the server that
        /// happens before anyone joins, so players are sent the lists without them. <paramref name="taken"/> gets
        /// what was taken out, for <see cref="PutBack"/>.
        /// </summary>
        public static int ApplyRecipes(ICoreAPI api, string mode, List<TakenOut> taken = null)
        {
            mode = Normalize(mode);
            int n = 0;
            if (mode == Realistic)
            {
                foreach (GridRecipe r in GridRoutes(api.World)) if (r.Enabled) { r.Enabled = false; n++; }
            }
            else if (mode == Grid)
            {
                n += TakeOut(api.GetSmithingRecipes(), r => Ours(r?.Output?.Code), taken);
                n += TakeOut(api.GetBarrelRecipes(), r => Ours(r?.Output?.Code), taken);
            }
            return n;
        }

        /// <summary>Takes Vintage-E's recipes out of one of the game's lists, last first, and marks them as off. Never another mod's or the game's.</summary>
        static int TakeOut<T>(List<T> list, System.Func<T, bool> ours, List<TakenOut> taken) where T : RecipeBase
        {
            if (list == null) return 0;
            int n = 0;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                T recipe = list[i];
                if (recipe == null || !ours(recipe)) continue;
                list.RemoveAt(i);
                recipe.Enabled = false;
                taken?.Add(new TakenOut { List = list, Recipe = recipe, Index = i });
                n++;
            }
            return n;
        }

        /// <summary>Puts back what <see cref="ApplyRecipes"/> took out, each where it was and marked as on again (the self-test does).</summary>
        public static void PutBack(List<TakenOut> taken)
        {
            if (taken == null) return;
            foreach (TakenOut t in taken.OrderBy(t => t.Index))
            {
                if (t.Recipe is RecipeBase recipe) recipe.Enabled = true;
                t.List.Insert(System.Math.Min(t.Index, t.List.Count), t.Recipe);
            }
            taken.Clear();
        }

        static CollectibleObject Find(IWorldAccessor world, string code)
        {
            var loc = new AssetLocation(code);
            return (CollectibleObject)world.GetItem(loc) ?? world.GetBlock(loc);
        }
    }
}
