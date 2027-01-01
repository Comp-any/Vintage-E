using System;
using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace VintageE
{
    /// <summary>What the game's crafting grid makes of what is laid in it, and what Emc Craft lays in it.</summary>
    public sealed class GridTests : VeTest
    {
        GridTests(Ctx c) : base(c) { }

        [QuickTest] static void SawAndLogsMakeABowStave(Ctx c) => new GridTests(c).CheckBowStave();
        [QuickTest] static void EmcCraftDividesAPelt(Ctx c) => new GridTests(c).CheckPelt();
        [QuickTest] static void EmcCraftRefusesAnEmptyBucket(Ctx c) => new GridTests(c).CheckDough();
        [QuickTest] static void EmcCraftMakesAnOilLampFromFat(Ctx c) => new GridTests(c).CheckLamp();
        [QuickTest] static void EmcCraftPicksAToughEnoughChisel(Ctx c) => new GridTests(c).CheckAnvil();
        [QuickTest] static void EmcCraftFillsASampleOfAllRecipes(Ctx c) => new GridTests(c).CheckGridSample();

        /// <summary>
        /// A player's report (2026-11-22): "making the long bow stave (saw + 2 logs) makes planks instead". What the
        /// game's grid makes of a saw and two logs, with the game's saw and a matter saw, laid out by hand and by Emc Craft.
        /// </summary>
        void CheckBowStave()
        {
            Check(GridProbe.Ready, "the game's recipe matching can be asked what a grid makes (MatchesAtPosition, MatchesShapeLess)");
            if (!GridProbe.Ready) return;
            ItemStack saw = S("game:saw-copper"), matterSaw = S("vintagee:mattersaw-dark"), oak = S("game:log-placed-oak-ud"), pine = S("game:log-placed-pine-ud");
            Check(saw != null && matterSaw != null && oak != null && pine != null, "found a copper saw, the dark matter saw, an oak log and a pine log");
            if (saw == null || matterSaw == null || oak == null || pine == null) return;

            const string Stave = "bowstave-long-raw";
            string column = Makes((0, saw), (3, oak), (6, oak)), inRow = Makes((0, saw), (1, oak), (2, oak)), pineColumn = Makes((0, saw), (3, pine), (6, pine)),
                oneLog = Makes((0, saw), (3, oak)), matterColumn = Makes((0, matterSaw), (3, oak), (6, oak)), matterRow = Makes((0, matterSaw), (1, oak), (2, oak));
            Check(column == Stave && oneLog == "plank-oak",
                $"the game's grid, asked directly: a saw above two oak logs makes {column}, a saw and one log {oneLog} (the same three in a row: {inRow}; a saw above two pine logs: {pineColumn})");
            Check(matterColumn == column && matterRow == inRow, $"a matter saw makes what the game's saw makes of two logs (in a column: {matterColumn}, in a row: {matterRow})");

            GridRecipe stave = sapi.World.GridRecipes.FirstOrDefault(r => r != null && r.Enabled && r.ResolvedIngredients != null && r.Output?.Code?.ToString() == "game:" + Stave);
            EmcCraft craft = mod.EmcCrafting;
            Check(stave != null && craft != null, "the game has a recipe for the raw long bow stave");
            if (stave == null || craft == null) return;
            string sawKey = PlayerEmc.KeyOf(saw.Collectible), oakKey = PlayerEmc.KeyOf(oak.Collectible), pineKey = PlayerEmc.KeyOf(pine.Collectible);
            var nothingCarried = new List<ItemSlot>();
            var ownSaw = new List<ItemSlot> { new DummySlot(matterSaw.Clone()) };
            var (_, madeTool, _, _) = craft.Choose(null, stave, new[] { sawKey, oakKey, pineKey }, nothingCarried, 1e9);
            var (_, ownTool, _, _) = craft.Choose(null, stave, new[] { oakKey, pineKey }, ownSaw, 1e9);
            var (_, onlyPine, pineClicked, _) = craft.Choose(null, stave, new[] { sawKey, pineKey }, nothingCarried, 1e9);
            Check(PlanMakes(madeTool) == Stave && PlanMakes(ownTool) == Stave && ownTool.FromInventory.Any(sl => sl != null),
                $"what Emc Craft puts in the grid for the raw long bow stave makes it (with a saw made from EMC: {PlanMakes(madeTool)}; with the player's own matter saw: {PlanMakes(ownTool)})");
            Check(onlyPine == null && pineClicked != null && pineClicked.Missing.Count > 0,
                $"knowing only pine logs, Emc Craft doesn't fill the grid for the bow stave and names what is missing ({(pineClicked == null ? "?" : string.Join(", ", pineClicked.Missing))})");
        }

        // Emc Craft asks the game's matching before it fills the grid. Four recipes whose fill made nothing or
        // something else until 1.26.6 (found by the sample below):

        void CheckPelt()
        {
            EmcCraft craft = mod.EmcCrafting;
            if (!GridProbe.Ready || craft == null) return; // said by CheckBowStave
            List<GridRecipe> all = All();
            var nothingCarried = new List<ItemSlot>();

            // A knife above a bear pelt is the game's fur boots (a shaped recipe, tried first); dividing the pelt is shapeless, so it is laid out another way.
            GridRecipe peltHead = all.FirstOrDefault(r => r.Output.Code.Path == "hide-pelt-bear-panda-head");
            if (peltHead != null)
            {
                string[] peltKeys = { K("game:knife-generic-copper"), K("game:hide-pelt-bear-panda-complete") };
                EmcCraft.Plan asBefore;
                craft.CheckGrid = false;
                try { (_, asBefore, _, _) = craft.Choose(null, peltHead, peltKeys, nothingCarried, 1e9); }
                finally { craft.CheckGrid = true; }
                var (_, peltPlan, peltClicked, _) = craft.Choose(null, peltHead, peltKeys, nothingCarried, 1e9);
                Check(PlanMakes(asBefore) != "hide-pelt-bear-panda-head" && PlanMakes(peltPlan) == "hide-pelt-bear-panda-head" && CellsOf(peltPlan) != CellsOf(asBefore),
                    $"Emc Craft lays a shapeless recipe out another way when the game would read the first as another recipe (dividing a bear pelt: cells {CellsOf(asBefore)} made {PlanMakes(asBefore)}, cells {CellsOf(peltPlan)} make {PlanMakes(peltPlan)}; {Why(peltPlan ?? peltClicked)})");
            }
            else Check(false, "the game has a recipe that divides a panda bear's pelt");
        }

        void CheckDough()
        {
            EmcCraft craft = mod.EmcCrafting;
            if (!GridProbe.Ready || craft == null) return; // said by CheckBowStave
            List<GridRecipe> all = All();
            var nothingCarried = new List<ItemSlot>();

            // Dough needs a bucket with water in it: Emc Craft can't fill containers, so it says so and fills nothing.
            GridRecipe dough = all.FirstOrDefault(r => r.Output.Code.Path == "dough-rice" && Uses(r, "woodbucket"));
            if (dough != null)
            {
                var (_, doughPlan, doughClicked, _) = craft.Choose(null, dough, new[] { K("game:woodbucket"), K("game:flour-rice") }, nothingCarried, 1e9);
                Check(doughPlan == null && doughClicked != null && doughClicked.Missing.Count == 0 && (doughClicked.Unfit.Count > 0 || doughClicked.WontCraft),
                    $"Emc Craft doesn't fill the grid for a recipe that needs a filled bucket (rice dough: {Why(doughClicked)})");
            }
            else Check(false, "the game has a recipe for rice dough with a bucket");
        }

        void CheckLamp()
        {
            EmcCraft craft = mod.EmcCrafting;
            if (!GridProbe.Ready || craft == null) return; // said by CheckBowStave
            List<GridRecipe> all = All();
            var nothingCarried = new List<ItemSlot>();

            // An oil lamp: from rendered fat (16 EMC), or from olive oil in a bowl (7) or bucket. The empty bowl made the
            // cheapest plan, so it was the one filled, and nothing came out; now the fat recipe is taken.
            GridRecipe lampByOil = all.FirstOrDefault(r => r.Output.Code.Path == "oillamp-blue-up" && Uses(r, "woodbucket"));
            if (lampByOil != null)
            {
                string[] lampKeys = { K("game:oillamp-genie-blue-fired"), K("game:woodbucket"), K("game:bowl-blue-fired"), K("game:fat-rendered") };
                GridRecipe oldRecipe;
                EmcCraft.Plan oldPlan;
                craft.CheckGrid = false;
                try { (oldRecipe, oldPlan, _, _) = craft.Choose(null, lampByOil, lampKeys, nothingCarried, 1e9); }
                finally { craft.CheckGrid = true; }
                var (lampRecipe, lampPlan, lampClicked, _) = craft.Choose(null, lampByOil, lampKeys, nothingCarried, 1e9);
                string OldWith() => oldPlan == null ? "no plan" : string.Join(" + ", oldPlan.Cells.Where(c => c != null).Select(c => c.Collectible.Code.Path));
                Check(oldPlan != null && oldRecipe != null && !Uses(oldRecipe, "fat-rendered") && PlanMakes(oldPlan) == "nothing"
                      && lampPlan != null && Uses(lampRecipe, "fat-rendered") && PlanMakes(lampPlan) == "oillamp-blue-up",
                    $"asked for an oil lamp, Emc Craft takes the recipe it can fill: rendered fat, which makes {PlanMakes(lampPlan)} (until 1.26.6 the cheapest plan was filled, {OldWith()}, which made {PlanMakes(oldPlan)}; the oil recipe that was clicked: {Why(lampClicked)})");
            }
            else Check(false, "the game has a recipe for an oil lamp from oil in a bucket");
        }

        void CheckAnvil()
        {
            EmcCraft craft = mod.EmcCrafting;
            if (!GridProbe.Ready || craft == null) return; // said by CheckBowStave
            List<GridRecipe> all = All();
            var nothingCarried = new List<ItemSlot>();

            // Breaking a tin bronze anvil into ingots takes 1,000 durability off the chisel: a copper chisel hasn't got it.
            GridRecipe ingots = all.FirstOrDefault(r => r.Output.Code.Path == "ingot-tinbronze" && Uses(r, "anvil-tinbronze"));
            if (ingots != null)
            {
                var (_, weakPlan, weakClicked, _) = craft.Choose(null, ingots, new[] { K("game:chisel-copper"), K("game:anvil-tinbronze") }, nothingCarried, 1e9);
                var (_, toughPlan, toughClicked, _) = craft.Choose(null, ingots, new[] { K("game:chisel-copper"), K("game:chisel-steel"), K("game:anvil-tinbronze") }, nothingCarried, 1e9);
                string toughTool = toughPlan?.Cells.FirstOrDefault(c => c != null && c.Attributes.GetString(EmcCraft.MadeFromEmc) != null)?.Collectible.Code.Path;
                var wornChisel = S("game:chisel-steel");
                wornChisel?.Attributes.SetInt("durability", 5);
                var (_, wornPlan, _, _) = craft.Choose(null, ingots, new[] { K("game:chisel-steel"), K("game:anvil-tinbronze") }, new List<ItemSlot> { new DummySlot(wornChisel) }, 1e9);
                Check(weakPlan == null && weakClicked != null && (weakClicked.Unfit.Count > 0 && weakClicked.Unfit[0] != "metal" || weakClicked.WontCraft) && PlanMakes(toughPlan) == "ingot-tinbronze" && toughTool == "chisel-steel"
                      && PlanMakes(wornPlan) == "ingot-tinbronze" && wornPlan.FromInventory.All(sl => sl == null),
                    $"Emc Craft only takes a tool tough enough for the recipe (ingots from a tin bronze anvil: with a copper chisel, {Why(weakClicked)}; with a steel one learned too it makes {PlanMakes(toughPlan)} with the {toughTool}; "
                    + $"a carried chisel with 5 durability left is passed over for one made from EMC: {PlanMakes(wornPlan)}; {Why(toughPlan ?? toughClicked)})");
            }
            else Check(false, "the game has a recipe that breaks a tin bronze anvil into ingots");
        }

        /// <summary>
        /// The same question as <see cref="CheckBowStave"/> for a sample spread over all of the game's grid recipes,
        /// with a tool and without: what Emc Craft would put in the grid makes what was asked for, or it refuses.
        /// A quick test, so it is over before the live ones begin (it holds the game thread for a few seconds).
        /// </summary>
        void CheckGridSample()
        {
            EmcCraft craft = mod.EmcCrafting;
            if (!GridProbe.Ready || craft == null) return; // said by CheckBowStave
            List<GridRecipe> all = All();
            string[] toolbox = new[] { "game:saw-copper", "game:hammer-copper", "game:knife-generic-copper", "game:chisel-copper", "game:axe-felling-copper", "game:shears-copper",
                "game:pickaxe-copper", "game:shovel-copper", "game:scythe-copper", "game:hoe-copper" }.Select(K).Where(k => k != "?").ToArray();
            int step = Math.Max(1, all.Count / 2500), tried = 0, withTool = 0, skipped = 0, made = 0, moved = 0, unfit = 0, wont = 0;
            var wrong = new List<string>();
            var unfitSeen = new List<string>();
            var wontSeen = new List<string>();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int n = 0; n < all.Count && clock.ElapsedMilliseconds < 15000; n += step)
            {
                GridRecipe r = all[n];
                var keys = new List<string>(toolbox);
                foreach (CraftingRecipeIngredient ing in r.ResolvedIngredients)
                {
                    if (ing?.ResolvedItemStack?.Collectible != null) keys.Add(PlayerEmc.KeyOf(ing.ResolvedItemStack.Collectible));
                }
                // This recipe's own plan (Choose would take a cheaper recipe that makes the same thing).
                EmcCraft.Plan p = craft.MakePlan(r, keys.Distinct().ToArray(), null);
                if (p.Missing.Count > 0 || p.NotMakeable.Count > 0) { skipped++; continue; }
                tried++;
                if (r.ResolvedIngredients.Any(i => i != null && EmcCraft.Kept(i))) withTool++;
                if (p.Unfit.Count > 0) { unfit++; if (unfitSeen.Count < 4) unfitSeen.Add(r.Output.Code.Path + ": " + string.Join(", ", p.Unfit)); continue; }
                ItemStack[] first = p.Cells;
                if (!craft.LayOut(r, p)) { wont++; if (wontSeen.Count < 4) wontSeen.Add(r.Output.Code.Path + " would be " + (p.GridMade?.Collectible?.Code?.Path ?? "nothing")); continue; }
                if (!ReferenceEquals(first, p.Cells)) moved++;
                GridRecipe found = GridProbe.Find(sapi.World, p.Cells);
                if (found?.Output?.ResolvedItemStack?.Collectible != r.Output.ResolvedItemStack.Collectible) wrong.Add(r.Output.Code + " made " + Made(found));
                else made++;
            }
            Check(wrong.Count == 0 && made > 100 && withTool > 20,
                $"what Emc Craft puts in the grid makes what was asked for ({tried} of the {all.Count} grid recipes tried, {withTool} of them with a tool, in {clock.ElapsedMilliseconds} ms: {made} make it, {moved} of those after another layout; "
                + $"{unfit} refused for an ingredient that won't do as it is ({string.Join("; ", unfitSeen)}); {wont} refused because the grid would make something else ({string.Join("; ", wontSeen)}); "
                + $"{skipped} skipped, an ingredient without a value or not one exact thing)"
                + (wrong.Count > 0 ? "; " + wrong.Count + " made something else: " + string.Join(", ", wrong.Distinct().Take(20)) : ""));
        }

        ItemStack S(string code)
        {
            var loc = new AssetLocation(code);
            CollectibleObject c = (CollectibleObject)sapi.World.GetItem(loc) ?? sapi.World.GetBlock(loc);
            return c?.Code == null ? null : new ItemStack(c);
        }
        string Made(GridRecipe r) => r?.Output?.ResolvedItemStack?.Collectible?.Code?.Path ?? "nothing";
        string Makes(params (int cell, ItemStack stack)[] put)
        {
            var cells = new ItemStack[9];
            foreach (var (cell, stack) in put) cells[cell] = stack?.Clone();
            return Made(GridProbe.Find(sapi.World, cells));
        }
        string PlanMakes(EmcCraft.Plan p) => p == null ? "no plan" : Made(GridProbe.Find(sapi.World, p.Cells));
        /// <summary>The recipes of the game's grid that can be made.</summary>
        List<GridRecipe> All() => sapi.World.GridRecipes.Where(r => r != null && r.Enabled && r.ResolvedIngredients != null && r.Output?.ResolvedItemStack != null).ToList();
        string K(string code) { ItemStack st = S(code); return st == null ? "?" : PlayerEmc.KeyOf(st.Collectible); }
        bool Uses(GridRecipe r, string path) => r.ResolvedIngredients.Any(i => i?.ResolvedItemStack?.Collectible?.Code?.Path == path);
        string CellsOf(EmcCraft.Plan p) => p == null ? "no plan" : string.Join(",", Enumerable.Range(0, p.Cells.Length).Where(i => p.Cells[i] != null));
        string Why(EmcCraft.Plan p) => p == null ? "no plan" : p.Missing.Count > 0 ? "not learned: " + string.Join(", ", p.Missing) : p.Unfit.Count > 0 ? "won't do as it is: " + string.Join(", ", p.Unfit)
            : p.NotMakeable.Count > 0 ? "can't be made: " + string.Join(", ", p.NotMakeable) : p.WontCraft ? "the grid would make " + (p.GridMade?.Collectible?.Code?.Path ?? "nothing") : "fine";
    }
}
