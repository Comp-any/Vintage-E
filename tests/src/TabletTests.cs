using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace VintageE
{
    /// <summary>The Arcane Tablet, Emc Craft's plan, the game's crafting grid under Vintage-E's ID, and the tablet's magnet.</summary>
    public sealed class TabletTests : VeTest
    {
        TabletTests(Ctx c) : base(c) { }

        [QuickTest] static void ArcaneTabletValue(Ctx c) => new TabletTests(c).CheckArcaneValue();
        [QuickTest] static void EmcCraftPlansTheTablet(Ctx c) => new TabletTests(c).CheckPlan();
        [QuickTest] static void EmcCraftGridInventory(Ctx c) => new TabletTests(c).CheckGrid();
        [QuickTest] static void HandbookLinkTarget(Ctx c) => new TabletTests(c).CheckHandbookTarget();
        [QuickTest] static void EmcCraftMakesTools(Ctx c) => new TabletTests(c).CheckMadeTool();
        [QuickTest] static void EmcCraftKeptTools(Ctx c) => new TabletTests(c).CheckKeptTool();
        [QuickTest] static void EmcCraftBurnsToolsBack(Ctx c) => new TabletTests(c).CheckToolBurnedBack();
        [QuickTest] static void TabletMagnetFilter(Ctx c) => new TabletTests(c).CheckMagnet();

        Item arcane => sapi.World.GetItem(new AssetLocation("vintagee:arcanetablet"));
        Item tablet => sapi.World.GetItem(new AssetLocation("vintagee:transmutationtablet"));
        Item red => sapi.World.GetItem(new AssetLocation("vintagee:matter-red"));
        EmcCraft craft => mod.EmcCrafting;

        void CheckArcaneValue()
        {
            Check(arcane is ItemArcaneTablet && TabletMagnet.IsTablet(new ItemStack(arcane)), "the Arcane Tablet exists and counts as a tablet");
            if (arcane == null || tablet == null || red == null) return;
            double vArcane = mod.Emc.GetValue(arcane), vTablet = mod.Emc.GetValue(tablet), vRed = mod.Emc.GetValue(red);
            Check(vArcane > 0 && Math.Abs(vArcane - (vTablet + 4 * vRed)) < 0.5, $"the Arcane Tablet is worth a tablet and four red matter ({vArcane} = {vTablet} + 4 × {vRed})");
        }

        void CheckPlan()
        {
            if (arcane == null || tablet == null || red == null) { Check(false, "the tablets and red matter exist"); return; }
            double vTablet = mod.Emc.GetValue(tablet), vRed = mod.Emc.GetValue(red);
            GridRecipe recipe = sapi.World.GridRecipes.FirstOrDefault(r => r.Output?.Code?.ToString() == "vintagee:arcanetablet");
            Check(recipe != null, "the Arcane Tablet has a crafting recipe");
            if (recipe == null) return;
            EmcCraft.Plan none = craft.MakePlan(recipe, new string[0], null);
            Check(none.Missing.Count == 2, $"Emc Craft with nothing learned names both ingredients as missing ({string.Join(", ", none.Missing)})");
            var known = new[] { PlayerEmc.KeyOf(red), PlayerEmc.KeyOf(tablet) };
            EmcCraft.Plan plan = craft.MakePlan(recipe, known, null);
            int filled = plan.Cells.Count(c => c != null);
            Check(plan.Missing.Count == 0 && plan.NotMakeable.Count == 0 && filled == 5 && Math.Abs(plan.Cost - (vTablet + 4 * vRed)) < 0.5,
                $"Emc Craft plans the Arcane Tablet: 5 cells for {plan.Cost} EMC");

            // The plan's layout satisfies every ingredient where the recipe wants it, and the recipe makes the tablet from it.
            // (The game's crafting grid itself asks which player owns it while matching; the test server has none.)
            bool layoutOk = true;
            for (int row = 0; row < recipe.Height; row++)
                for (int col = 0; col < recipe.Width; col++)
                {
                    var ing = recipe.ResolvedIngredients[row * recipe.Width + col];
                    ItemStack cellStack = plan.Cells[row * EmcCraft.GridSize + col];
                    if (ing == null ? cellStack != null : cellStack == null || !ing.SatisfiesAsIngredient(cellStack)) layoutOk = false;
                }
            var slots = plan.Cells.Select(c => (ItemSlot)new DummySlot(c?.Clone())).ToArray();
            var outSlot = new DummySlot();
            recipe.GenerateOutputStack(slots, outSlot);
            Check(layoutOk && outSlot.Itemstack?.Collectible == arcane, $"Emc Craft lays the ingredients out as the recipe wants, and it makes {outSlot.Itemstack?.Collectible?.Code}");
        }

        void CheckGrid()
        {
            InventoryBase rebuilt = null;
            try { rebuilt = Vintagestory.Server.ServerMain.ClassRegistry?.CreateInventory(EmcCraft.InventoryClass, EmcCraft.InventoryClass + "-selftest", sapi); } catch { }
            Check(rebuilt is EmcCraftGrid, $"the game can rebuild a saved Emc Craft grid by its class name ({rebuilt?.GetType().Name ?? "no"})");
            var gridInv = new EmcCraftGrid(EmcCraft.InventoryClass, "selftest", sapi);
            Check(gridInv.InventoryID == EmcCraft.InventoryClass + "-selftest" && gridInv.Count == 10 && gridInv.RemoveOnClose,
                $"the game's crafting grid takes Vintage-E's ID and goes away when closed ({gridInv.InventoryID}, {gridInv.Count} slots, removed on close {gridInv.RemoveOnClose})");
        }

        void CheckHandbookTarget()
        {
            var hb = HandbookPatches.Target();
            Check(hb != null && hb.ReturnType == typeof(Vintagestory.API.Client.RichTextComponentBase[]) && hb.GetParameters()[1].Name == "capi",
                $"the game's handbook page builder is there for the Emc Craft link ({hb?.DeclaringType?.Name}.{hb?.Name}, parameter '{(hb == null ? "?" : hb.GetParameters()[1].Name)}')");
        }

        /// <summary>A recipe of the game's with a tool, where everything has a value; null if there is none.</summary>
        GridRecipe RecipeWithTool()
        {
            GridRecipe withTool = sapi.World.GridRecipes.FirstOrDefault(r => r.Enabled != false && r.ResolvedIngredients != null && r.Output?.Code?.Domain == "game"
                && r.ResolvedIngredients.Any(i => i != null && EmcCraft.Kept(i) && i.ResolvedItemStack != null && i.ResolvedItemStack.Collectible.GetMaxDurability(i.ResolvedItemStack) > 1 && mod.Emc.GetValue(i.ResolvedItemStack) > 0)
                && r.ResolvedIngredients.All(i => i == null || i.ResolvedItemStack != null && mod.Emc.GetValue(i.ResolvedItemStack) > 0));
            if (withTool == null) Check(true, "no base-game recipe with a valued tool to test Emc Craft's tools on (skipped)");
            return withTool;
        }

        static string[] KeysOf(GridRecipe withTool) => withTool.ResolvedIngredients.Where(i => i != null).Select(i => PlayerEmc.KeyOf(i.ResolvedItemStack.Collectible)).Distinct().ToArray();

        static int MadeToolIn(EmcCraft.Plan plan) => Array.FindIndex(plan.Cells, c => c != null && c.Attributes.GetString(EmcCraft.MadeFromEmc) != null);

        // A recipe with a tool: the tool is made from EMC when none is carried, marked, and burned back on closing.
        void CheckMadeTool()
        {
            GridRecipe withTool = RecipeWithTool();
            if (withTool == null) return;
            string[] toolKeys = KeysOf(withTool);
            EmcCraft.Plan tp = craft.MakePlan(withTool, toolKeys, null);
            int toolCell = MadeToolIn(tp);
            Check(tp.Missing.Count == 0 && toolCell >= 0, $"Emc Craft makes the tool for {withTool.Output.Code} from EMC and marks it ({tp.Cells[Math.Max(0, toolCell)]?.Collectible?.Code})");
            if (toolCell >= 0)
            {
                ItemStack tool = tp.Cells[toolCell];
                int maxDur = tool.Collectible.GetMaxDurability(tool);
                double wear = craft.WearCost(tool, withTool.ResolvedIngredients.First(i => i != null && EmcCraft.Kept(i)));
                Check(maxDur > 1 && Math.Abs(wear - mod.Emc.GetValue(tool) / maxDur) < 0.01 && tp.NetCost < tp.Cost,
                    $"Emc Craft counts only the tool's wear as the real cost ({wear:0.##} of {mod.Emc.GetValue(tool)}; {tp.NetCost:0.##} real vs {tp.Cost:0.##} up front)");
                var (pick, pickPlan, _, _) = craft.Choose(null, withTool, toolKeys, new List<ItemSlot>(), double.MaxValue);
                Check(pick != null && pickPlan != null && pickPlan.NetCost <= tp.NetCost + 1e-6,
                    $"Emc Craft picks the cheapest recipe for {withTool.Output.Code} ({pickPlan?.NetCost:0.##} EMC, {pick?.Name})");
            }
        }

        void CheckKeptTool()
        {
            GridRecipe withTool = RecipeWithTool();
            if (withTool == null) return;
            string[] toolKeys = KeysOf(withTool);
            // The recipe as a player's game has it. Recipes reach the game without IsTool (only Consume and
            // DurabilityChange are sent), and 1.22 recipes written the new way never set it: a kept tool must still
            // be the carried one, never need learning, and cost only its wear.
            CraftingRecipeIngredient toolIng = withTool.ResolvedIngredients.First(i => i != null && EmcCraft.Kept(i));
            bool wasTool = toolIng.IsTool;
            try
            {
                using (var ms = new MemoryStream())
                {
                    using (var w = new BinaryWriter(ms, Encoding.UTF8, true)) toolIng.ToBytes(w);
                    ms.Position = 0;
                    var sent = new CraftingRecipeIngredient();
                    using (var r = new BinaryReader(ms)) sent.FromBytes(r, sapi.World);
                    Check(!sent.IsTool && EmcCraft.Kept(sent) && EmcCraft.DurabilityCost(sent) == EmcCraft.DurabilityCost(toolIng) && EmcCraft.DurabilityCost(sent) > 0,
                        $"a tool in a recipe as a player's game gets it (no IsTool) still counts as kept, with its wear ({EmcCraft.DurabilityCost(sent)} durability a craft)");
                }
                toolIng.IsTool = false;
                string toolKey = PlayerEmc.KeyOf(toolIng.ResolvedItemStack.Collectible);
                string[] withoutTool = withTool.ResolvedIngredients.Where(i => i != null && i != toolIng).Select(i => PlayerEmc.KeyOf(i.ResolvedItemStack.Collectible)).Where(k => k != toolKey).Distinct().ToArray();
                var carriedTool = new DummySlot(toolIng.ResolvedItemStack.Clone());
                EmcCraft.Plan clientPlan = craft.MakePlan(withTool, withoutTool, new[] { (ItemSlot)carriedTool });
                int fromInv = Array.FindIndex(clientPlan.FromInventory, f => f == carriedTool);
                Check(clientPlan.Missing.Count == 0 && clientPlan.NotMakeable.Count == 0 && fromInv >= 0,
                    $"without IsTool, Emc Craft uses the carried {toolIng.ResolvedItemStack.Collectible.Code} and doesn't ask for it to be learned (missing: {string.Join(", ", clientPlan.Missing)})");
                EmcCraft.Plan madePlan = craft.MakePlan(withTool, toolKeys, null);
                int madeCell = Array.FindIndex(madePlan.Cells, c => c != null && c.Attributes.GetString(EmcCraft.MadeFromEmc) != null);
                Check(madeCell >= 0 && madePlan.NetCost < madePlan.Cost, $"without IsTool, a tool made from EMC is still marked to burn back and costs only its wear ({madePlan.NetCost:0.##} of {madePlan.Cost:0.##})");
            }
            finally { toolIng.IsTool = wasTool; }
        }

        void CheckToolBurnedBack()
        {
            GridRecipe withTool = RecipeWithTool();
            if (withTool == null) return;
            EmcCraft.Plan tp = craft.MakePlan(withTool, KeysOf(withTool), null);
            int toolCell = MadeToolIn(tp);
            // One item per grid: taking one out of a grid that still holds something makes the game match
            // recipes for the grid's player, and the test server has none.
            var g2 = new EmcCraftGrid(EmcCraft.InventoryClass, "selftest2", sapi);
            var g3 = new EmcCraftGrid(EmcCraft.InventoryClass, "selftest3", sapi);
            double back = 0, strayBack = -1;
            if (toolCell >= 0)
            {
                // A made tool (recorded) is burned; a tool carrying the same attribute that this grid never made
                // (one that left the grid earlier, say) isn't, and loses the attribute.
                g2[0].Itemstack = tp.Cells[toolCell].Clone(); // no MarkDirty: matching would ask for the (absent) player
                craft.RecordMade("selftest2", g2[0].Itemstack);
                back = craft.Empty(null, g2, burnMadeTools: true, ownerUid: "selftest2");
                ItemStack stray = tp.Cells[toolCell].Clone();
                stray.Attributes.SetString(EmcCraft.MadeFromEmc, "not-made-here");
                g3[0].Itemstack = stray;
                strayBack = craft.Empty(null, g3, burnMadeTools: true, ownerUid: "selftest3");
            }
            Check(toolCell >= 0 && Math.Abs(back - mod.BurnValue(tp.Cells[toolCell])) < 0.01 && g2[0].Empty && strayBack == 0,
                $"closing burns only the tools Emc Craft made, back into EMC ({back}); one it didn't make gives back {strayBack}");
        }

        void CheckMagnet()
        {
            CollectibleObject granite = sapi.World.GetBlock(new AssetLocation("game:rock-granite"));
            CollectibleObject andesite = sapi.World.GetBlock(new AssetLocation("game:rock-andesite"));
            var tablet = new ItemStack(this.tablet);
            Check(!TabletMagnet.Passes(tablet, granite), "magnet: an empty 'only these' filter pulls nothing");
            ((TreeAttribute)tablet.Attributes).SetStringArray(TabletMagnet.FilterKey, new[] { PlayerEmc.KeyOf(granite), "", "" });
            Check(TabletMagnet.Passes(tablet, granite) && !TabletMagnet.Passes(tablet, andesite), "magnet: 'only these' pulls just the filtered item");
            tablet.Attributes.SetBool(TabletMagnet.ExcludeKey, true);
            Check(!TabletMagnet.Passes(tablet, granite) && TabletMagnet.Passes(tablet, andesite), "magnet: 'all except these' skips the filtered item");
            Check(TabletMagnet.IsMagnet(new ItemStack(sapi.World.GetItem(new AssetLocation("vintagee:trinket-blackholeband")))) && !TabletMagnet.IsMagnet(new ItemStack(granite)),
                "magnet: Black Hole Band fits, a rock doesn't");
        }
    }
}
