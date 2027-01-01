using System;
using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace VintageE
{
    /// <summary>Things that are more than their item: what is in them, what they are made of, which pattern they have.</summary>
    public sealed class ContentsTests : VeTest
    {
        ContentsTests(Ctx c) : base(c) { }

        [QuickTest] static void WhatCarriesData(Ctx c) => new ContentsTests(c).CheckKinds();
        [QuickTest] static void ShieldsByMetal(Ctx c) => new ContentsTests(c).CheckShields();
        [QuickTest] static void TapestryPatterns(Ctx c) => new ContentsTests(c).CheckTapestries();
        [QuickTest] static void ThingsThatNeedTheirType(Ctx c) => new ContentsTests(c).CheckNeedy();
        [QuickTest] static void ChiseledBlockValue(Ctx c) => new ContentsTests(c).CheckChiseled();
        [QuickTest] static void CrucibleOfMetal(Ctx c) => new ContentsTests(c).CheckCrucible();
        [QuickTest] static void BucketOfWater(Ctx c) => new ContentsTests(c).CheckWaterBucket();
        [QuickTest] static void LiquidContainerSweep(Ctx c) => new ContentsTests(c).CheckLiquids();
        [QuickTest] static void LiquidsThatTurn(Ctx c) => new ContentsTests(c).ShowTransitions();
        [QuickTest] static void ExactVersionData(Ctx c) => new ContentsTests(c).ShowAttributePaths();
        [QuickTest] static void BucketsOfAgedMilk(Ctx c) => new ContentsTests(c).CheckMilk();
        [QuickTest] static void BucketOfUnvaluedLiquid(Ctx c) => new ContentsTests(c).CheckUnvalued();

        StackDataTable data => mod.Emc.StackData;
        Block bucket => sapi.World.GetBlock(new AssetLocation("game:woodbucket"));
        List<Item> Liquids() => sapi.World.Items.Where(i => i?.Code != null && i.Code.Path.Contains("portion") && mod.Emc.GetValue(i) > 0).ToList();

        CollectibleObject C(string code) => (CollectibleObject)sapi.World.GetItem(new AssetLocation(code)) ?? sapi.World.GetBlock(new AssetLocation(code));

        /// <summary>The kind and mode of things that carry data.</summary>
        void CheckKinds()
        {
            Line($"contents: {data.Kinds.Count} carry data ({data.Kinds.Values.Count(k => k == StackDataKind.Contents)} containers, {data.Kinds.Values.Count(k => k == StackDataKind.Material)} material, {data.Kinds.Values.Count(k => k == StackDataKind.Chiseled)} chiseled); {data.Variants.Count} with material values");
            foreach (var (code, kind, mode) in new[] {
                ("game:shield-woodmetal", StackDataKind.Material, StackDataMode.Full),
                ("game:woodbucket", StackDataKind.Contents, StackDataMode.Full),
                ("game:chiseledblock", StackDataKind.Chiseled, StackDataMode.Full) })
            {
                CollectibleObject c = (CollectibleObject)sapi.World.GetItem(new AssetLocation(code)) ?? sapi.World.GetBlock(new AssetLocation(code));
                bool ok = c != null && data.CarriesData(c) && data.KindOf(c) == kind && data.ModeOf(c) == mode;
                Check(ok, $"{code} is {kind}, {mode} ({(c == null ? "missing" : data.CarriesData(c) ? data.KindOf(c) + ", " + data.ModeOf(c) : "not listed")})");
            }
        }

        void CheckShields()
        {
            // Round shields: each metal its own value, and an exact copy is worth the same.
            Item shield = sapi.World.GetItem(new AssetLocation("game:shield-woodmetal"));
            var shieldValues = new List<(string, double)>();
            ItemStack goldShield = null;
            foreach (var tab in shield?.CreativeInventoryStacks ?? Array.Empty<CreativeTabAndStackList>())
            {
                foreach (JsonItemStack js in tab.Stacks ?? Array.Empty<JsonItemStack>())
                {
                    ItemStack st = js.ResolvedItemstack;
                    if (st == null) continue;
                    string metal = st.Attributes.GetString("metal");
                    if (metal == null || shieldValues.Any(v => v.Item1 == metal)) continue;
                    shieldValues.Add((metal, mod.Emc.GetValue(st)));
                    if (metal == "gold") goldShield = st;
                }
            }
            Line("round shields by metal: " + string.Join(", ", shieldValues.Select(v => v.Item1 + " " + EmcFormat.Format(v.Item2))));
            Check(shieldValues.Count > 1 && shieldValues.Max(v => v.Item2) > shieldValues.Min(v => v.Item2), "round shields made of different metals are worth different amounts");
            if (goldShield != null)
            {
                var kept = StackDataUtil.KeptData(goldShield);
                string key = PlayerEmc.ExactKey(goldShield.Collectible, kept);
                ItemStack copy = TransmutationService.Prototype(mod, sapi.World, key);
                Check(copy != null && copy.Attributes.GetString("metal") == "gold" && Math.Abs(mod.Emc.GetValue(copy) - mod.Emc.GetValue(goldShield)) < 1e-6, "an exact copy of a gold shield is a gold shield at the same price");
            }
        }

        void CheckTapestries()
        {
            // Mod changes: a typed version the game no longer lists is not offered; an exact key whose contents are gone is dead.
            Block tapestryBlock = sapi.World.Blocks.FirstOrDefault(b => b?.Code?.Path == "tapestry-north" && b.Code.Domain == "game");
            if (tapestryBlock != null)
            {
                // The check needs the game's list of versions, which a dedicated server doesn't hold for every block.
                ItemStack real = StackDataUtil.CreativeVersions(tapestryBlock, sapi.World).FirstOrDefault();
                Line("tapestry versions known to this server: " + (real != null ? "yes" : "none (the version check is skipped here)"));
                if (real != null)
                {
                    var fake = new TreeAttribute(); fake.SetString("type", "nosuchpattern-from-a-removed-mod");
                    string badKey = PlayerEmc.ExactKey(tapestryBlock, fake);
                    Check(TransmutationService.Prototype(mod, sapi.World, badKey) == null, "a tapestry pattern the game no longer has is not offered or created");
                    Check(TransmutationService.Prototype(mod, sapi.World, PlayerEmc.ExactKey(tapestryBlock, StackDataUtil.KeptData(real))) != null, "a real tapestry pattern is still offered");
                }
            }

            // Typed blocks keep their type when learned: a tapestry is learned as exactly its pattern, not as a blank tapestry.
            CollectibleObject tapestry = C("game:tapestry-north");
            if (tapestry != null)
            {
                var typed = new ItemStack(tapestry);
                typed.Attributes.SetString("type", "schematic-a");
                string err = mod.Transmutation.PlanBurn(null, typed, out var tPlan, out _, learnOnly: true);
                Check(mod.Emc.StackData.KindOf(tapestry) == StackDataKind.Material && err == null && tPlan != null && PlayerEmc.IsExact(tPlan.Key),
                    "tapestry: learned as its exact pattern (kind " + mod.Emc.StackData.KindOf(tapestry) + ", key " + (tPlan?.Key ?? err ?? "?").Substring(0, Math.Min(40, (tPlan?.Key ?? err ?? "?").Length)) + ")");
            }

            // A tapestry pattern no trader sells is priced like the patterns traders do sell.
            if (tapestry != null)
            {
                var odd = new ItemStack(tapestry); odd.Attributes.SetString("type", "vintagee-nosuchpattern");
                Check(mod.Emc.GetValue(odd) > 0, "tapestry: an unsold pattern is priced like its siblings (" + EmcFormat.Format(mod.Emc.GetValue(odd)) + ")");
            }
        }

        void CheckNeedy()
        {
            // Everything that is nothing without its data, listed so the CI output shows them (cuttings, clutter, tapestries...).
            var needy = sapi.World.Collectibles.Where(c => c?.Code != null && CollectibleIndex.IsListed(c) && StackDataUtil.NeedsData(c, sapi.World)).ToList();
            var needyNotMaterial = needy.Where(c => mod.Emc.StackData.KindOf(c) != StackDataKind.Material).ToList();
            CollectibleObject cutting = C("game:fruittree-cutting");
            Check(cutting != null && StackDataUtil.NeedsData(cutting, sapi.World) && needyNotMaterial.Count == 0,
                "fruit tree cutting: " + (cutting == null ? "not found" : cutting.GetType().Name + (CollectibleIndex.IsListed(cutting) ? ", listed" : ", not in the creative inventory") + ", kind " + mod.Emc.StackData.KindOf(cutting)) + "; needs its type");
            Check(needyNotMaterial.Count == 0,
                "typed-only blocks: " + needy.Count + " need their data (" + string.Join(", ", needy.Take(12).Select(c => c.Code.ToShortString())) + (needy.Count > 12 ? ", …" : "") + "); "
                + (needyNotMaterial.Count == 0 ? "all kept as material kinds" : needyNotMaterial.Count + " not material: " + string.Join(", ", needyNotMaterial.Take(8).Select(c => c.Code.ToShortString()))));
        }

        void CheckChiseled()
        {
            // Chiseled block: a full block of granite is worth a granite block, half of one half.
            Block chiseled = sapi.World.GetBlock(new AssetLocation("game:chiseledblock"));
            Block granite = sapi.World.GetBlock(new AssetLocation("game:rock-granite"));
            if (chiseled != null && granite != null)
            {
                ItemStack Chiseled(int y2)
                {
                    var st = new ItemStack(chiseled);
                    st.Attributes["materials"] = new IntArrayAttribute(new[] { granite.Id });
                    uint cuboid = (15u << 12) | ((uint)(y2 - 1) << 16) | (15u << 20);
                    st.Attributes["cuboids"] = new IntArrayAttribute(new[] { (int)cuboid });
                    return st;
                }
                double full = mod.Emc.GetValue(Chiseled(16)), half = mod.Emc.GetValue(Chiseled(8)), rock = mod.Emc.GetValue(granite);
                Line($"chiseled granite: full {full}, half {half}, rock {rock}");
                Check(rock > 0 && Math.Abs(full - rock) < 1e-6 && Math.Abs(half - rock / 2) < 1e-6, "chiseled blocks are worth their voxels of material");
            }
        }

        void CheckCrucible()
        {
            // A crucible holding 2 ingots' worth of molten copper (200 units).
            Block crucible = sapi.World.GetBlock(new AssetLocation("game:crucible-blue-smelted"));
            Item copper = sapi.World.GetItem(new AssetLocation("game:ingot-copper"));
            if (crucible != null && copper != null)
            {
                var st = new ItemStack(crucible);
                st.Attributes.SetItemstack("output", new ItemStack(copper));
                st.Attributes.SetInt("units", 200);
                StackDataMode before = data.ModeOf(crucible);
                data.Modes[crucible] = StackDataMode.Full;
                double full;
                try { full = mod.Emc.GetValue(st); }
                finally { data.Modes[crucible] = before; }
                double expect = mod.Emc.GetValue(crucible) + 2 * mod.Emc.GetValue(copper);
                Line($"crucible with 200 units of copper, item + contents: {full} (expected {expect}); kind {data.KindOf(crucible)}");
                Check(data.CarriesData(crucible) && Math.Abs(full - expect) < 1e-6, "a crucible of molten metal counts its metal units");
            }
        }

        void CheckWaterBucket()
        {
            // A bucket of water: item + contents by default, so it can be learned and made; item only ignores the water.
            Item water = sapi.World.GetItem(new AssetLocation("game:waterportion"));
            if (bucket != null && water != null)
            {
                var st = new ItemStack(bucket);
                var contents = new TreeAttribute();
                contents["0"] = new ItemstackAttribute(new ItemStack(water, 1000));
                st.Attributes["contents"] = contents;
                StackDataMode before = data.ModeOf(bucket);
                double plain, full, price;
                try
                {
                    data.Modes[bucket] = StackDataMode.Item;
                    plain = mod.Emc.GetValue(st);
                    data.Modes[bucket] = StackDataMode.Full;
                    full = mod.Emc.GetValue(st);
                    data.Modes[bucket] = StackDataMode.ItemPrice;
                    price = mod.Emc.GetValue(st);
                }
                finally { data.Modes[bucket] = before; }
                Line($"bucket of 10 L water: item only {plain}, item + contents {full}, item price {price}");
                Check(full > plain && Math.Abs(price - plain) < 1e-6, "filled buckets count their water only in item + contents mode");

                // Learned as a full bucket, whatever was in it: a 3 L bucket teaches the 10 L version, and that one is worth bucket + 10 L.
                var part = new ItemStack(bucket);
                var partContents = new TreeAttribute();
                partContents["0"] = new ItemstackAttribute(new ItemStack(water, 300));
                part.Attributes["contents"] = partContents;
                ItemStack filled = StackDataUtil.FilledLiquid(part, sapi.World);
                int litres = filled.Attributes?.GetTreeAttribute("contents")?.GetItemstack("0")?.StackSize ?? 0;
                string learned = EmcCommands.KnowledgeKey(mod, part);
                ItemStack made = PlayerEmc.ResolveStack(sapi.World, learned);
                int madeLitres = made?.Attributes?.GetTreeAttribute("contents")?.GetItemstack("0")?.StackSize ?? 0;
                Line($"3 L bucket (capacity {StackDataUtil.CapacityLitres(bucket)} L): learned as {litres / 100.0} L ({learned.Length} chars), made as {madeLitres / 100.0} L worth {(made == null ? -1 : mod.Emc.GetValue(made))}");
                Check(litres == 1000 && madeLitres == 1000 && made != null && Math.Abs(mod.Emc.GetValue(made) - full) < 1e-6, "a part-filled bucket is learned and made as a full one");
                Check(Math.Abs(mod.Emc.GetValue(part) - (plain + 3)) < 1e-6, $"a 3 L bucket burns for the bucket plus 3 EMC ({mod.Emc.GetValue(part)} vs {plain + 3})");
            }
        }

        void CheckLiquids()
        {
            // Every liquid container with every valued liquid, part-filled and aged: what you learn from it costs at
            // least what it burned for (no profit in burn → learn → make), and comes out fresh.
            var containers = sapi.World.Collectibles.Where(c => c?.Code != null && StackDataUtil.IsLiquidContainer(c) && StackDataUtil.CapacityLitres(c) > 0).ToList();
            var liquids = Liquids();
            int tried = 0, profit = 0, aged = 0;
            var worst = new List<string>();
            foreach (CollectibleObject box in containers)
            {
                foreach (Item liq in liquids)
                {
                    double perLitre = liq.Attributes?["waterTightContainerProps"]?["itemsPerLitre"].AsDouble(1) ?? 1;
                    int n = Math.Max(1, (int)(StackDataUtil.CapacityLitres(box) * perLitre * 0.3));
                    var inner = new ItemStack(liq, n);
                    var ts = new TreeAttribute(); ts.SetDouble("createdTotalHours", 1); ts.SetDouble("lastUpdatedTotalHours", 1); ts.SetFloat("freshHoursPercent", 10);
                    inner.Attributes["transitionstate"] = ts;
                    ItemStack holder;
                    try { holder = new ItemStack(box); } catch { continue; }
                    var cc = new TreeAttribute(); cc["0"] = new ItemstackAttribute(inner); holder.Attributes["contents"] = cc;
                    double burned = mod.Emc.GetValue(holder);
                    if (burned <= 0) continue;
                    tried++;
                    string key = EmcCommands.KnowledgeKey(mod, holder);
                    ItemStack proto = TransmutationService.Prototype(mod, sapi.World, key);
                    double cost = proto == null ? 0 : mod.Emc.GetValue(proto);
                    if (proto != null && cost + 1e-6 < burned) { profit++; if (worst.Count < 5) worst.Add($"{box.Code}+{liq.Code} burns {burned} makes for {cost}"); }
                    ItemStack madeLiquid = proto?.Attributes?.GetTreeAttribute("contents")?.GetItemstack("0");
                    if (madeLiquid?.Attributes?["transitionstate"] != null) aged++;
                }
            }
            var noCapacity = sapi.World.Collectibles.Where(c => c?.Code != null && StackDataUtil.IsLiquidContainer(c) && StackDataUtil.CapacityLitres(c) <= 0).Select(c => c.Code.ToString()).ToList();
            Line($"liquid containers with no capacity (learned at whatever fill they had): {noCapacity.Count} {string.Join(", ", noCapacity.Take(15))}");

            Line($"liquid sweep: {containers.Count} containers x {liquids.Count} valued liquids, {tried} combinations valued; {profit} cheaper to make than they burn, {aged} made aged");
            foreach (string w in worst) Line(w);
            Check(tried > 0 && profit == 0 && aged == 0, "no liquid container can be burned for more than it costs to make, and made liquids are fresh");
        }

        /// <summary>For the log only.</summary>
        void ShowTransitions()
        {
            // Liquids that spoil or turn into something worth more than they are (per portion) would be free EMC by waiting.
            var gain = new List<string>();
            foreach (Item liq in Liquids())
            {
                TransitionableProperties[] props;
                try { props = liq.GetTransitionableProperties(sapi.World, new ItemStack(liq), null); } catch { continue; }
                if (props == null) continue;
                foreach (var tp in props)
                {
                    ItemStack outStack = tp?.TransitionedStack?.ResolvedItemstack;
                    if (outStack?.Collectible == null) continue;
                    double was = mod.Emc.GetValue(liq), after = mod.Emc.GetValue(outStack) * outStack.StackSize * tp.TransitionRatio;
                    if (after > was * 1.01 + 1e-6) gain.Add($"{liq.Code} ({was}) -{tp.Type}-> {outStack.Collectible.Code} x{tp.TransitionRatio} ({after})");
                }
            }
            Line($"liquid transitions worth more after than before: {gain.Count}");
            foreach (string g in gain.Take(10)) Line(g);
        }

        /// <summary>For the log only.</summary>
        void ShowAttributePaths()
        {
            // What data the things learned as exact versions carry: anything here that changes by itself (like
            // freshness did) would make a new entry every time.
            var keyCount = new Dictionary<string, int>();
            var keyExample = new Dictionary<string, string>();
            foreach (CollectibleObject c in sapi.World.Collectibles)
            {
                if (c?.Code == null || !data.CarriesData(c) || data.ModeOf(c) == StackDataMode.Item) continue;
                List<ItemStack> versions;
                try { versions = StackDataUtil.CreativeVersions(c, sapi.World).Take(4).ToList(); } catch { continue; }
                foreach (ItemStack v in versions)
                {
                    void Walk(ITreeAttribute t, string path)
                    {
                        foreach (var kv in t)
                        {
                            string p2 = path + kv.Key;
                            if (kv.Value is ITreeAttribute sub) Walk(sub, p2 + ".");
                            else if (kv.Value is ItemstackAttribute isa && isa.value?.Attributes != null) Walk(isa.value.Attributes, p2 + ">");
                            string norm = System.Text.RegularExpressions.Regex.Replace(p2, @"\d+", "#");
                            keyCount[norm] = keyCount.TryGetValue(norm, out int n) ? n + 1 : 1;
                            if (!keyExample.ContainsKey(norm)) keyExample[norm] = c.Code.ToString();
                        }
                    }
                    if (v?.Attributes != null) Walk(v.Attributes, "");
                }
            }
            Line($"attribute paths on exact-version things ({keyCount.Count}): " + string.Join("; ", keyCount.OrderByDescending(k => k.Value).Select(k => $"{k.Key} x{k.Value} ({keyExample[k.Key]})")));
        }

        void CheckMilk()
        {
            // Freshness inside doesn't make a different thing to learn: two buckets of milk at different ages share a key.
            Item milk = sapi.World.GetItem(new AssetLocation("game:milkportion"));
            if (milk != null)
            {
                ItemStack Milk(double hours)
                {
                    var liquid = new ItemStack(milk, 1000);
                    var ts = new TreeAttribute();
                    ts.SetDouble("createdTotalHours", hours);
                    ts.SetDouble("lastUpdatedTotalHours", hours);
                    ts.SetFloat("freshHoursPercent", 100);
                    liquid.Attributes["transitionstate"] = ts;
                    var b = new ItemStack(bucket);
                    var cc = new TreeAttribute();
                    cc["0"] = new ItemstackAttribute(liquid);
                    b.Attributes["contents"] = cc;
                    return b;
                }
                string k1 = EmcCommands.KnowledgeKey(mod, Milk(10)), k2 = EmcCommands.KnowledgeKey(mod, Milk(500));
                Check(k1 == k2 && !k1.Contains("transitionstate"), $"buckets of milk of different ages are one thing to learn ({k1.Length} chars)");
            }
        }

        void CheckUnvalued()
        {
            // A bucket of something with no value is worth nothing at all (else the liquid could be made for free).
            Item unvalued = sapi.World.Items.FirstOrDefault(i => i?.Code != null && i.Code.Domain == "game" && i.Code.Path.EndsWith("portion") && mod.Emc.GetValue(i) <= 0);
            if (unvalued != null)
            {
                var odd = new ItemStack(bucket);
                var oddContents = new TreeAttribute();
                oddContents["0"] = new ItemstackAttribute(new ItemStack(unvalued, 1000));
                odd.Attributes["contents"] = oddContents;
                Check(mod.Emc.GetValue(odd) <= 0, $"a bucket of an unvalued liquid ({unvalued.Code}) is unvalued as a whole ({mod.Emc.GetValue(odd)})");
            }
            else Line("(every base-game liquid has a value: the unvalued-contents check was skipped)");
        }
    }
}
