using System;
using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.GameContent;

namespace VintageE
{
    /// <summary>What single items are worth, say and do: tooltips, divining rods, bags, clothes, a filled bucket, the philosopher's stone.</summary>
    public sealed class ItemRuleTests : VeTest
    {
        ItemRuleTests(Ctx c) : base(c) { }

        [QuickTest] static void HandbookTextsAndShortTooltips(Ctx c) => new ItemRuleTests(c).CheckTexts();
        [QuickTest] static void NovaExplosivesAreLitByHand(Ctx c) => new ItemRuleTests(c).CheckNova();
        [QuickTest] static void DiviningRodsWearAndDepth(Ctx c) => new ItemRuleTests(c).CheckDiviningRods();
        [QuickTest] static void ItemBoxShowsFreeAndBlacklisted(Ctx c) => new ItemRuleTests(c).CheckItemBox();
        [QuickTest] static void AlchemicalBagsKeepContents(Ctx c) => new ItemRuleTests(c).CheckBags();
        [QuickTest] static void ClothesAreWorthTheirCondition(Ctx c) => new ItemRuleTests(c).CheckWornClothes();
        [QuickTest] static void PhilosophersStoneStaysInRecipes(Ctx c) => new ItemRuleTests(c).CheckStoneStays();
        [QuickTest] static void BucketOfWaterBurnsWithItsContents(Ctx c) => new ItemRuleTests(c).CheckBucketBurn();
        [QuickTest] static void EmcNumbersKeepTwoDecimals(Ctx c) => new ItemRuleTests(c).CheckNumbers();
        [QuickTest] static void ThatchHasAValue(Ctx c) => new ItemRuleTests(c).CheckThatch();
        [QuickTest] static void DarkMatterCanBeBurned(Ctx c) => new ItemRuleTests(c).CheckBurnDarkMatter();

        void CheckTexts()
        {
            Check(Lang.GetMatchingIfExists("vintagee:item-handbooktext-vintagee:trinket-voidring") != null
                  && Lang.GetMatchingIfExists("vintagee:block-handbooktext-vintagee:energycollector-mk1") != null,
                "long descriptions are in the handbook");
            string tip = Lang.Get("vintagee:itemdesc-trinket-swiftwolfsrendinggale");
            Check(tip.Length < 320 && !tip.Contains("\n"), $"tooltips stay one paragraph with the numbers in ({tip.Length} characters for Swiftwolf's)");
        }

        void CheckNova()
        {
            Block nova = sapi.World.GetBlock(new AssetLocation("vintagee:novaexplosive-catalyst"));
            Check(nova?.EntityClass != null && typeof(Vintagestory.GameContent.IIgnitable).IsAssignableFrom(sapi.ClassRegistry.GetBlockEntity(nova.EntityClass)),
                "nova explosives are lit by torches and firestarters (ignitable)");
        }

        void CheckDiviningRods()
        {
            // Divining rods wear out after 10x their EMC value in uses, and look 16/32/128 deep.
            foreach (string rod in new[] { "diviningrodlow", "diviningrodmedium", "diviningrodhigh" })
            {
                Item item = sapi.World.GetItem(new AssetLocation("vintagee:gadget-" + rod));
                double rv = item == null ? 0 : mod.Emc.GetValue(item);
                Check(item != null && rv > 0 && item.Durability == (int)Math.Max(1, Math.Round(rv * 10)),
                    $"{rod}: {item?.Durability} uses for {EmcFormat.Format(rv)} EMC, {ItemEmcGadget.DiviningDepth(rod)} deep");
            }
            Check(ItemEmcGadget.DiviningDepth("diviningrodlow") == 16 && ItemEmcGadget.DiviningDepth("diviningrodmedium") == 32 && ItemEmcGadget.DiviningDepth("diviningrodhigh") == 128,
                "divining rods look 16, 32 and 128 blocks deep");
        }

        void CheckItemBox()
        {
            // What the hovered-item box (Ctrl+K) is told about an item's lists.
            CollectibleObject manifold = sapi.World.GetItem(new AssetLocation("game:tobtlocatorpart"));
            EmcItemStatePacket ms = manifold == null ? null : mod.ItemState(manifold, "i:game:tobtlocatorpart");
            Check(ms != null && ms.Free && !ms.Blacklisted && ms.FromFiles.Contains("free"), "the box shows the manifold as a free ingredient from the value files");
            CollectibleObject lore = sapi.World.GetItem(new AssetLocation("game:lore-paper"));
            EmcItemStatePacket ls = lore == null ? null : mod.ItemState(lore, "i:game:lore-paper");
            Check(ls != null && ls.Blacklisted && !ls.Free && ls.Value <= 0, "lore paper is blacklisted, and the box shows it");
        }

        void CheckBags()
        {
            foreach (var (code, slots) in new[] { ("vintagee:alchemicalbagdark-red", 48), ("vintagee:alchemicalbagred-red", 64) })
            {
                Item bag = sapi.World.GetItem(new AssetLocation(code));
                GridRecipe up = sapi.World.GridRecipes.FirstOrDefault(r => r.Output?.Code?.ToString() == code);
                Check(bag?.Attributes?["backpack"]["quantitySlots"].AsInt() == slots && up != null && up.CopyAttributesFrom == "B",
                    $"{code}: {slots} slots, upgraded from the smaller bag keeping its contents");
            }
        }

        void CheckWornClothes()
        {
            CollectibleObject coat = sapi.World.Collectibles.Where(c => c?.Code != null && c.Attributes?["warmth"].AsFloat(0) > 0 && mod.Emc.GetValue(c) > 0)
                .OrderBy(c => c.Code.ToString(), StringComparer.Ordinal).FirstOrDefault();
            if (coat != null)
            {
                var st = new ItemStack(coat);
                double fresh = mod.Emc.GetValue(st);
                st.Attributes.SetFloat("condition", 0.25f);
                double worn = mod.Emc.GetValue(st);
                Check(Math.Abs(worn - fresh * 0.25) < 1e-6 * Math.Max(1, fresh), $"{coat.Code} at 25% condition is worth a quarter ({EmcFormat.Format(worn)} of {EmcFormat.Format(fresh)})");
            }
            else Check(false, "found clothing with warmth and a value");
        }

        void CheckStoneStays()
        {
            // Once loaded, a grid recipe keeps its ingredients in ResolvedIngredients (Ingredients is emptied).
            var stoneUses = sapi.World.GridRecipes.SelectMany(r => (r.ResolvedIngredients ?? new CraftingRecipeIngredient[0]).Concat(r.Ingredients?.Values ?? Enumerable.Empty<CraftingRecipeIngredient>())
                    .Where(i => i != null).Select(i => (r, i)))
                .Where(t => t.i.Code?.ToString() == "vintagee:philosophersstone" || t.i.ResolvedItemStack?.Collectible?.Code?.ToString() == "vintagee:philosophersstone").ToList();
            Check(stoneUses.Count > 5 && stoneUses.All(t => !t.i.Consume) && stoneUses.Any(t => t.r.Output?.Code?.ToString() == "vintagee:transmutationtable"),
                $"the philosopher's stone stays in all {stoneUses.Count} recipes that use it, the table's included");
        }

        void CheckBucketBurn()
        {
            Block bucket = sapi.World.GetBlock(new AssetLocation("game:woodbucket"));
            Item waterItem = sapi.World.GetItem(new AssetLocation("game:waterportion"));
            if (bucket != null && waterItem != null)
            {
                var st = new ItemStack(bucket);
                var contents = new TreeAttribute();
                contents["0"] = new ItemstackAttribute(new ItemStack(waterItem, 1000));
                st.Attributes["contents"] = contents;
                bool before = mod.Config.ProtectContainersWithContents;
                StackDataMode modeBefore = mod.Emc.StackData.ModeOf(bucket);
                double plain, inside, guarded, open;
                try
                {
                    mod.Emc.StackData.Modes[bucket] = StackDataMode.Item; // the protection is about item-only containers
                    plain = mod.Emc.GetValue(st);
                    inside = mod.Emc.ContentsValue(st);
                    mod.Config.ProtectContainersWithContents = true;
                    guarded = mod.BurnValue(st);
                    mod.Config.ProtectContainersWithContents = false;
                    open = mod.BurnValue(st);
                }
                finally
                {
                    mod.Config.ProtectContainersWithContents = before;
                    mod.Emc.StackData.Modes[bucket] = modeBefore;
                }
                Check(Math.Abs(guarded - plain) < 1e-6 && Math.Abs(open - (plain + inside)) < 1e-6 && inside > 0,
                    $"a bucket of water burns for {EmcFormat.Format(guarded)} with containers protected, {EmcFormat.Format(open)} (with the water) without");
            }
        }

        void CheckNumbers()
        {
            Check(EmcFormat.Format(1234.567) == "1,234.56" && EmcFormat.Format(99.999) == "99.99" && EmcFormat.Format(1.15) == "1.15" && EmcFormat.Format(20480) == "20,480",
                $"EMC numbers keep two decimals, cut off: {EmcFormat.Format(1234.567)}, {EmcFormat.Format(99.999)}, {EmcFormat.Format(1.15)}, {EmcFormat.Format(20480)}");
        }

        void CheckThatch()
        {
            Item thatch = sapi.World.GetItem(new AssetLocation("game:thatch"));
            Check(thatch == null || mod.Emc.GetValue(thatch) > 0, "thatch has a value: " + (thatch == null ? "no thatch item" : EmcFormat.Format(mod.Emc.GetValue(thatch))));
        }

        void CheckBurnDarkMatter()
        {
            Item darkMatter = sapi.World.GetItem(new AssetLocation("vintagee:matter-dark"));
            string burnErr = darkMatter == null ? "missing" : mod.Transmutation.PlanBurn(null, new ItemStack(darkMatter, 3), out TransmutationService.BurnPlan dmPlan, out _);
            Check(burnErr == null, "dark matter can be burned and learned: " + (burnErr ?? "yes"));
        }
    }
}
