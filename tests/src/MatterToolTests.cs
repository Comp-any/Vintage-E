using System;
using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace VintageE
{
    /// <summary>Matter versions of the game's knife, saw, chisel, scythe, prospecting pick, smithing hammer, spear and bow.</summary>
    public sealed class MatterToolTests : VeTest
    {
        MatterToolTests(Ctx c) : base(c) { }

        [QuickTest] static void MatterToolsAreTheRightTools(Ctx c) => new MatterToolTests(c).CheckClasses();
        [QuickTest] static void MatterToolsCountInRecipes(Ctx c) => new MatterToolTests(c).CheckInRecipes();
        [QuickTest] static void MatterToolsNeverWear(Ctx c) => new MatterToolTests(c).CheckDurability();
        [QuickTest] static void EmcCraftWindowAndThePausedGame(Ctx c) => new MatterToolTests(c).CheckPause();
        [QuickTest] static void SledgehammerIsNoSmithingHammer(Ctx c) => new MatterToolTests(c).CheckSledge();

        void CheckClasses()
        {
            var expected = new (string code, EnumTool tool, string cls)[]
            {
                ("matterknife", EnumTool.Knife, "ItemKnife"), ("mattersaw", EnumTool.Saw, null), ("matterchisel", EnumTool.Chisel, "ItemChisel"),
                ("matterscythe", EnumTool.Scythe, "ItemMatterScythe"), ("matterpropick", EnumTool.Pickaxe, "ItemMatterPropick"),
                ("mattersmithinghammer", EnumTool.Hammer, "ItemMatterHammer"), ("matterspear", EnumTool.Spear, "ItemSpear"), ("matterbow", EnumTool.Bow, "ItemBow"),
            };
            var problems = new List<string>();
            foreach (var (code, tool, cls) in expected)
                foreach (string mat in new[] { "dark", "red" })
                {
                    Item item = sapi.World.GetItem(new AssetLocation("vintagee:" + code + "-" + mat));
                    if (item == null) { problems.Add(code + "-" + mat + " missing"); continue; }
                    if (item.Tool != tool) problems.Add($"{item.Code} is a {item.Tool}, not a {tool}");
                    if (cls != null && item.GetType().Name != cls) problems.Add($"{item.Code} is a {item.GetType().Name}, not {cls}");
                    if (mod.Emc.GetValue(new ItemStack(item)) <= 0) problems.Add($"{item.Code} has no EMC value");
                    if (!sapi.World.GridRecipes.Any(r => r.Output?.Code?.ToString() == item.Code.ToString() && r.ResolvedIngredients != null)) problems.Add($"{item.Code} has no recipe");
                    var slot = new DummySlot(new ItemStack(item));
                    item.DamageItem(sapi.World, null, slot, 5);
                    if (slot.Itemstack == null || slot.Itemstack.Attributes.HasAttribute("durability") && slot.Itemstack.Attributes.GetInt("durability") < item.GetMaxDurability(slot.Itemstack)) problems.Add($"{item.Code} wore down");
                }
            Check(problems.Count == 0, "matter knife, saw, chisel, scythe, prospecting pick, smithing hammer, spear and bow: right tool and class, valued, craftable, never wear out"
                + (problems.Count > 0 ? " (" + string.Join("; ", problems.Take(6)) + ")" : ""));
            Check(sapi.World.GetItem(new AssetLocation("vintagee:matterscythe-red")) is ItemMatterScythe sc && sc.MultiBreakQuantity > 5 && sc is ItemScythe
                  && sapi.World.GetItem(new AssetLocation("vintagee:matterpropick-red")) is ItemProspectingPick
                  && sapi.World.GetItem(new AssetLocation("vintagee:mattersmithinghammer-red")) is ItemHammer,
                "red matter upgrades: the scythe sweeps wider, the prospecting pick and smithing hammer are still the game's (so the anvil and prospecting work)");
            Check(sapi.World.GetEntityType(new AssetLocation("vintagee:matterspear-dark")) != null && sapi.World.GetEntityType(new AssetLocation("vintagee:matterspear-red")) != null,
                "thrown matter spears have their entity");
        }

        void CheckInRecipes()
        {
            // Recipes: the game names a tool by code ("saw-*"), by tag ("tool-saw") or both; matter tools must count either way.
            Check(MatterToolRecipePatches.Patched, "matter tools are hooked into the recipe ingredient checks" + (MatterToolRecipePatches.Error != null ? " (" + MatterToolRecipePatches.Error + ")" : ""));
            Dictionary<string, ItemStack> tools = MatterTools(), vanilla = GameTools();
            var byCode = new Dictionary<string, string>(); var byTag = new Dictionary<string, string>(); var refused = new List<string>();
            foreach (GridRecipe r in sapi.World.GridRecipes)
            {
                if (r?.ResolvedIngredients == null || r.Output?.Code?.Domain != "game") continue;
                foreach (CraftingRecipeIngredient ing in r.ResolvedIngredients)
                {
                    if (ing == null || ing.Consume && !ing.IsTool) continue;
                    string fam = MatterToolRecipePatches.FamilyOf(ing.Code);
                    foreach (var kv in tools)
                    {
                        if (kv.Value == null) continue;
                        bool named = fam == kv.Key;
                        bool tagged = fam == null && vanilla.TryGetValue(kv.Key, out ItemStack v) && v != null && ing.SatisfiesAsIngredient(v, false);
                        if (!named && !tagged) continue;
                        bool ok = ing.SatisfiesAsIngredient(kv.Value, false);
                        if (!ok) refused.Add(kv.Value.Collectible.Code.Path + " for " + r.Output.Code.Path);
                        else if (named) byCode.TryAdd(kv.Key, r.Output.Code.Path);
                        else byTag.TryAdd(kv.Key, r.Output.Code.Path);
                    }
                }
            }
            Check(refused.Count == 0 && byCode.ContainsKey("saw") && byCode.ContainsKey("hammer"),
                $"matter tools count as the game's tools in its recipes (by code: {string.Join(", ", byCode.Select(k => k.Key + "→" + k.Value))}; by tag: {string.Join(", ", byTag.Select(k => k.Key + "→" + k.Value))})"
                + (refused.Count > 0 ? "; refused: " + string.Join(", ", refused.Distinct().Take(6)) : ""));
        }

        void CheckDurability()
        {
            // The game's second question about a recipe's tool, "has it as much durability left as the recipe
            // takes?". A matter tool has the default durability of 1 and never loses it, so it must pass whatever the
            // recipe takes (the pulverizer takes 10 from the hammer); a game tool that is nearly worn out still fails.
            Dictionary<string, ItemStack> tools = MatterTools(), vanilla = GameTools();
            var worn = new List<string>();
            int dearest = 0, toolRecipes = 0;
            string dearestWhat = "";
            CraftingRecipeIngredient dearIng = null;
            GridRecipe dearRecipe = null;
            foreach (GridRecipe r in sapi.World.GridRecipes)
            {
                if (r?.ResolvedIngredients == null || r.Output?.Code == null) continue;
                foreach (CraftingRecipeIngredient ing in r.ResolvedIngredients)
                {
                    if (ing == null || !EmcCraft.Kept(ing)) continue;
                    int cost = EmcCraft.DurabilityCost(ing);
                    foreach (var kv in tools)
                    {
                        if (kv.Value == null || !ing.SatisfiesAsIngredient(kv.Value, false)) continue;
                        toolRecipes++;
                        if (!kv.Value.Collectible.MatchesForCrafting(kv.Value, r, ing)) worn.Add(kv.Value.Collectible.Code.Path + " for " + r.Output.Code.Path + " (takes " + cost + ")");
                        else if (cost > dearest) { dearest = cost; dearestWhat = kv.Key + " for " + r.Output.Code.Path; dearIng = ing; dearRecipe = r; }
                    }
                }
            }
            Check(MatterToolRecipePatches.DurabilityPatched && worn.Count == 0 && dearest > 1,
                $"matter tools pass the game's durability check for a recipe's tool whatever it takes ({toolRecipes} tool uses checked; the most taken: {dearest}, from the {dearestWhat})"
                + (MatterToolRecipePatches.DurabilityError != null ? " (" + MatterToolRecipePatches.DurabilityError + ")" : "")
                + (worn.Count > 0 ? "; refused: " + string.Join(", ", worn.Distinct().Take(6)) : ""));
            if (dearIng != null)
            {
                string family = tools.FirstOrDefault(kv => kv.Value != null && dearIng.SatisfiesAsIngredient(kv.Value, false)).Key;
                ItemStack nearlyWorn = family != null && vanilla.TryGetValue(family, out ItemStack own) ? own?.Clone() : null;
                ItemStack matter = family != null ? tools[family] : null;
                nearlyWorn?.Attributes.SetInt("durability", 1);
                Check(nearlyWorn != null && dearIng.SatisfiesAsIngredient(nearlyWorn, false) && !nearlyWorn.Collectible.MatchesForCrafting(nearlyWorn, dearRecipe, dearIng),
                    "a game tool with 1 durability left is still refused by a recipe that takes " + dearest + " (only tools that never wear are let through)");
                Check(matter != null && mod.EmcCrafting != null && mod.EmcCrafting.WearCost(matter, dearIng) == 0,
                    "Emc Craft counts no wear for a matter tool (it priced each use at the whole tool, as if the craft broke it)");
            }
            Check(MatterToolRecipePatches.NeverWears(S("vintagee:mattersmithinghammer-dark")?.Collectible) && MatterToolRecipePatches.NeverWears(S("vintagee:matterknife-dark")?.Collectible)
                && MatterToolRecipePatches.NeverWears(sapi.World.GetItem(new AssetLocation("vintagee:mattertool-dark-hammer"))) && !MatterToolRecipePatches.NeverWears(S("game:hammer-steel")?.Collectible),
                "matter tools are known as tools that never wear; the game's own aren't");
        }

        /// <summary>The Emc Craft window and a handbook that has paused the game.</summary>
        void CheckPause()
        {
            Check(EmcCraftPause.ShouldRun(true, true) && !EmcCraftPause.ShouldRun(true, false) && !EmcCraftPause.ShouldRun(false, true),
                "the Emc Craft window un-pauses a game the handbook paused, and leaves any other pause (the Esc menu) alone");
            Check(EmcCraftPause.ShouldPauseAgain(false, true, true, false, false, false)
                && !EmcCraftPause.ShouldPauseAgain(true, true, true, false, false, false) && !EmcCraftPause.ShouldPauseAgain(false, false, true, false, false, false)
                && !EmcCraftPause.ShouldPauseAgain(false, true, false, false, false, false) && !EmcCraftPause.ShouldPauseAgain(false, true, true, true, false, false)
                && !EmcCraftPause.ShouldPauseAgain(false, true, true, false, true, false) && !EmcCraftPause.ShouldPauseAgain(false, true, true, false, false, true),
                "after the window closes the game is paused again only with the handbook still open and its Pause game on, in single player not opened to LAN");
        }

        void CheckSledge()
        {
            // The sledgehammer mines; it isn't the smith's hammer.
            ItemStack sledge = S("vintagee:mattertool-dark-hammer");
            var hammerIng = sapi.World.GridRecipes.Where(r => r?.ResolvedIngredients != null).SelectMany(r => r.ResolvedIngredients)
                .FirstOrDefault(i => i != null && i.IsTool && MatterToolRecipePatches.FamilyOf(i.Code) == "hammer");
            Check(sledge != null && hammerIng != null && !hammerIng.SatisfiesAsIngredient(sledge, false), "the sledgehammer doesn't count as a smithing hammer in recipes");
        }

        ItemStack S(string code) { Item it = sapi.World.GetItem(new AssetLocation(code)); return it == null ? null : new ItemStack(it); }

        Dictionary<string, ItemStack> MatterTools() => new Dictionary<string, ItemStack>
        {
            ["saw"] = S("vintagee:mattersaw-dark"), ["hammer"] = S("vintagee:mattersmithinghammer-red"), ["knife"] = S("vintagee:matterknife-dark"),
            ["chisel"] = S("vintagee:matterchisel-dark"), ["axe"] = S("vintagee:mattertool-dark-axe"), ["shears"] = S("vintagee:redmattertool-katar"),
        };

        Dictionary<string, ItemStack> GameTools() => new Dictionary<string, ItemStack>
        {
            ["saw"] = S("game:saw-steel"), ["hammer"] = S("game:hammer-steel"), ["knife"] = S("game:knife-generic-steel"),
            ["chisel"] = S("game:chisel-steel"), ["axe"] = S("game:axe-felling-steel"), ["shears"] = S("game:shears-iron"),
        };
    }
}
