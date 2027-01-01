using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;

namespace VintageE
{
    /// <summary>
    /// 1.29.17: the Ever-full Quiver and the Ever-full Pouch. The server test has no player to wear one, so it
    /// builds the game's own backpack inventory (the class a player's bag slots are), wears the bags in it and runs
    /// the restocking on it with a stand-in wallet: the slots the game makes for the bags, what they take, their
    /// colour, and every case of the rule.
    /// </summary>
    public sealed class QuiverTests : VeTest
    {
        QuiverTests(Ctx c) : base(c) { }

        [QuickTest] static void EverfullBagsAndTheirRecipes(Ctx c) => new QuiverTests(c).CheckItemsAndRecipes();
        [QuickTest] static void RestockingRuleByItself(Ctx c) => new QuiverTests(c).CheckRule();
        [QuickTest] static void WornQuiverIsRestocked(Ctx c) => new QuiverTests(c).CheckRestocking();
        [QuickTest] static void EverfullPouchFromAQuiver(Ctx c) => new QuiverTests(c).CheckPouch();
        [QuickTest] static void UpgradedAlchemicalBagGrows(Ctx c) => new QuiverTests(c).CheckAlchemicalBag();

        Item dark, red, arrow, stick;
        /// <summary>The game's own backpack inventory, as a player's bag slots are.</summary>
        InventoryBase inv;
        // Restocking, with a stand-in wallet.
        readonly Dictionary<int, MatterQuivers.Kept> state = new Dictionary<int, MatterQuivers.Kept>();
        decimal wallet = 1000m;
        MatterQuivers.Why may = MatterQuivers.Why.None;
        readonly List<MatterQuivers.Why> told = new List<MatterQuivers.Why>();

        int Run() => MatterQuivers.Process(inv, state, _ => may, _ => 5,
            () => wallet, cost => { if ((decimal)cost > wallet) return false; wallet -= (decimal)cost; return true; }, (why, st, unit) => told.Add(why));
        int Count(int slot) => inv[slot]?.Itemstack?.StackSize ?? 0;
        void Take(int slot, int n) { inv[slot].TakeOut(n); inv[slot].MarkDirty(); }
        void Wear(ItemStack bag) { inv[0].Itemstack = bag; inv[0].MarkDirty(); }
        void Put(int slot, ItemStack stack) { inv[slot].Itemstack = stack; inv[slot].MarkDirty(); }
        bool Takes(int slot, Item what) => inv[slot] != null && inv[slot].CanHold(new DummySlot(new ItemStack(what)));
        string SlotColour(int slot) => inv[slot]?.HexBackgroundColor;
        string Colour(Item i) => i.Attributes?["backpack"]["slotBgColor"].AsString(null);

        bool Ready()
        {
            dark = sapi.World.GetItem(new AssetLocation("vintagee:matterquiver-dark")); red = sapi.World.GetItem(new AssetLocation("vintagee:matterquiver-red"));
            arrow = sapi.World.GetItem(new AssetLocation("game:arrow-flint")); stick = sapi.World.GetItem(new AssetLocation("game:stick"));
            if (dark == null || red == null || arrow == null || stick == null) { Check(false, "the quiver, the pouch, a flint arrow and a stick exist"); return false; }
            return true;
        }

        bool ReadyToWear()
        {
            if (!Ready()) return false;
            Type type = AccessTools.TypeByName("Vintagestory.Common.InventoryPlayerBackpacks");
            try { inv = type == null ? null : Activator.CreateInstance(type, "backpack", "vintagee-selftest-quiver", sapi) as InventoryBase; }
            catch (Exception e) { Line("  the game's backpack inventory couldn't be made: " + e.GetType().Name + ": " + e.Message); }
            if (inv == null) { Check(false, "the game's backpack inventory can be made for the test (Vintagestory.Common.InventoryPlayerBackpacks)"); return false; }
            return true;
        }

        void CheckItemsAndRecipes()
        {
            if (!Ready()) return;
            // The items: the game's kind of bag, four slots and eight, the quiver's for arrows only, each with its own slot colour.
            int Slots(Item i) => i.Attributes?["backpack"]["quantitySlots"].AsInt(0) ?? 0;
            int Flags(Item i) => i.Attributes?["backpack"]["storageFlags"].AsInt(0) ?? 0;
            bool Bag(Item i) => i.GetCollectibleInterface<IHeldBag>() != null && MatterQuivers.IsQuiver(new ItemStack(i)) && i.MaxStackSize == 1
                && (i.StorageFlags & EnumItemStorageFlags.Backpack) != 0 && i.CreativeInventoryTabs != null && i.CreativeInventoryTabs.Contains("vintagee");
            Check(Bag(dark) && Bag(red) && Slots(dark) == 4 && Slots(red) == 8 && Flags(dark) == (int)EnumItemStorageFlags.Arrow && Flags(red) == 0
                && Colour(dark) != null && Colour(red) != null && Colour(dark) != Colour(red),
                $"both are the game's kind of bag for a bag slot, in Vintage-E's creative tab: {Slots(dark)} and {Slots(red)} slots, the quiver's for arrows only (flag {Flags(dark)}), slot colours {Colour(dark)} and {Colour(red)}");
            // 1.29.18: the parts of the item file that differ between the two were read (shape, textures and placement are
            // written "by type"), and both keep at least two.
            string ShapeOf(Item i) => i.Shape?.Base?.ToString() ?? "none";
            string TexturesOf(Item i) => i.Textures == null || i.Textures.Count == 0 ? "none" : string.Join(" ", i.Textures.Keys.OrderBy(t => t, StringComparer.Ordinal));
            // A server keeps neither an item's textures nor its placements (seen 2026-12-17: both empty), so those two
            // are only compared where there is something to compare, and the line says what wasn't looked at.
            bool noTextures = TexturesOf(dark) == "none" && TexturesOf(red) == "none";
            bool noPlacement = dark.GuiTransform == null || red.GuiTransform == null;
            bool textured = noTextures || (TexturesOf(dark) == "quiver" && TexturesOf(red) == "dark gem red");
            bool placed = noPlacement
                || (Math.Abs(dark.GuiTransform.Rotation.X + 47) < 0.01 && Math.Abs(red.GuiTransform.Rotation.X - 150) < 0.01 && Math.Abs(red.GuiTransform.Rotation.Y - 45) < 0.01);
            if (noTextures || noPlacement)
                Line($"  note: the server keeps no {(noTextures && noPlacement ? "textures and no inventory placement" : noTextures ? "textures" : "inventory placement")} for these items, so that part of the file wasn't looked at (tools/validate_assets.py checks that the textures exist)");
            Check(ShapeOf(dark).EndsWith("item/bag/quiver") && ShapeOf(red).EndsWith("item/everfullpouch") && textured && placed
                && MatterQuivers.AtLeastOf(new ItemStack(dark)) == 2 && MatterQuivers.AtLeastOf(new ItemStack(red)) == 2 && MatterQuivers.AtLeastOf(new ItemStack(stick)) == 1,
                $"the game read each one's own model from the item file ({ShapeOf(dark)}{(noTextures ? "" : " with " + TexturesOf(dark))}; {ShapeOf(red)}{(noTextures ? "" : " with " + TexturesOf(red))}), and both keep at least {MatterQuivers.AtLeastOf(new ItemStack(dark))}");
            string nameDark = Lang.Get("vintagee:item-matterquiver-dark"), nameRed = Lang.Get("vintagee:item-matterquiver-red");
            Check(nameDark == "Ever-full Quiver" && nameRed == "Ever-full Pouch", $"they are called \"{nameDark}\" and \"{nameRed}\"");

            // Recipes and values: the game's quiver in four dark matter; that in four red matter. Neither hands data on (1.29.18).
            GridRecipe makeDark = sapi.World.GridRecipes.FirstOrDefault(r => r.Output?.Code?.ToString() == "vintagee:matterquiver-dark");
            GridRecipe makeRed = sapi.World.GridRecipes.FirstOrDefault(r => r.Output?.Code?.ToString() == "vintagee:matterquiver-red");
            double V(string code) => mod.Emc.GetValue(new ItemStack(sapi.World.GetItem(new AssetLocation(code))));
            double vDark = mod.Emc.GetValue(new ItemStack(dark)), vRed = mod.Emc.GetValue(new ItemStack(red));
            double wantDark = 4 * V("vintagee:matter-dark") + V("game:quiver"), wantRed = wantDark + 4 * V("vintagee:matter-red");
            Check(makeDark != null && makeRed != null && makeRed.CopyAttributesFrom == null && Math.Abs(vDark - wantDark) < 0.01 && Math.Abs(vRed - wantRed) < 0.01,
                $"the quiver is the game's quiver in four dark matter ({vDark:0.##} EMC, expected {wantDark:0.##}); the pouch is the quiver in four red matter, made new ({vRed:0.##}, expected {wantRed:0.##})");
        }

        void CheckRule()
        {
            // The rule by itself. What is in a slot is told apart by the stack object the game holds there.
            object a = new object(), b = new object();
            var k = new MatterQuivers.Kept();
            bool rule = MatterQuivers.Missing(k, a, 10, 64) == 0 && k.Mark == 10                       // put in: kept at what is there
                && MatterQuivers.Missing(k, a, 9, 64) == 1                                              // one used
                && MatterQuivers.Missing(k, a, 10, 64) == 0 && k.Mark == 10                             // made up again
                && MatterQuivers.Missing(k, a, 16, 64) == 0 && k.Mark == 16                             // more put in: kept at more
                && MatterQuivers.Missing(k, a, 80, 64) == 0 && k.Mark == 64                             // never past a full stack
                && MatterQuivers.Missing(k, b, 5, 64) == 0 && k.Mark == 5 && ReferenceEquals(k.What, b) // another stack: starts again
                && MatterQuivers.Missing(k, null, 0, 0) == 0 && k.Mark == 0 && k.What == null           // emptied: kept at nothing
                && MatterQuivers.Missing(k, b, 3, 64) == 0 && k.Mark == 3;                              // put back: kept at what is there
            // 1.29.18: never fewer than two, or the one arrow put in is shot and nothing is left to copy.
            var two = new MatterQuivers.Kept();
            var whole = new MatterQuivers.Kept();
            var swapped = new MatterQuivers.Kept();
            bool least = MatterQuivers.Missing(two, a, 1, 64, 2) == 1 && two.Mark == 2                 // one put in: a second is made
                && MatterQuivers.Missing(two, a, 2, 64, 2) == 0 && MatterQuivers.Missing(two, a, 1, 64, 2) == 1   // and again after each one used
                && MatterQuivers.Missing(whole, a, 1, 1, 2) == 0 && whole.Mark == 1                     // a thing that doesn't stack stays one
                && MatterQuivers.Missing(swapped, a, 64, 64, 2) == 0                                    // a full stack...
                && MatterQuivers.Missing(swapped, b, 10, 64, 2) == 0 && swapped.Mark == 10;             // ...swapped for ten of the same: kept at ten, nothing bought
            bool afford = MatterQuivers.Affordable(5, 10, 1000m) == 5 && MatterQuivers.Affordable(5, 10, 25m) == 2 && MatterQuivers.Affordable(5, 10, 9.99m) == 0
                && MatterQuivers.Affordable(5, 0, 1000m) == 0 && MatterQuivers.Affordable(0, 10, 1000m) == 0 && MatterQuivers.Affordable(3, double.MaxValue, decimal.MaxValue) == 0;
            Check(rule, "a slot is kept at the most it has held since its stack was put in, never past a full stack; another stack starts again; emptied, it is kept at nothing");
            Check(least, "a slot is never kept at fewer than two: one put in gets a second at once, and each one used after that is made again; a thing that doesn't stack stays one; a stack swapped for a smaller one of the same kind is kept at the smaller, with nothing bought");
            Check(afford, "as many of the missing ones are made as the EMC covers: all five, two of five with 25 EMC at 10 each, none with less than one's worth or without a value");
        }

        void CheckRestocking()
        {
            if (!ReadyToWear()) return;
            int plain = inv.Count;

            ItemStack quiver = new ItemStack(dark);
            Wear(quiver);
            bool slots = plain == 4 && inv.Count == 8 && Enumerable.Range(4, 4).All(i => inv[i] is ItemSlotBagContent)
                && Takes(4, arrow) && !Takes(4, stick) && Enumerable.Range(4, 4).All(i => SlotColour(i) == Colour(dark));
            Check(slots, $"worn in a bag slot, the quiver gives the game's inventory 4 more slots ({plain} before, {inv.Count} with it) in its colour ({SlotColour(4)}); they take a flint arrow and refuse a stick");

            Put(4, new ItemStack(arrow, 10));
            int first = Run();
            Take(4, 3);
            bool notFull = !MatterQuivers.HoldsFull(inv, state, arrow);
            int made = Run();
            bool full = MatterQuivers.HoldsFull(inv, state, arrow) && !MatterQuivers.HoldsFull(inv, state, stick);
            ItemStack[] saved = quiver.Collectible.GetCollectibleInterface<IHeldBag>().GetContents(quiver, sapi.World);
            Check(first == 0 && made == 3 && Count(4) == 10 && wallet == 985m && told.Count == 0 && notFull && full && saved != null && saved.Length == 4 && saved[0]?.StackSize == 10,
                $"ten arrows put in are kept at ten: three taken are made again for 5 EMC each ({made} made, {Count(4)} in the slot, the wallet at {wallet}), and the bag's own record of its contents has them ({saved?[0]?.StackSize})");

            may = MatterQuivers.Why.NotLearned;
            Take(4, 2);
            int unlearned = Run() + Run();
            Check(unlearned == 0 && Count(4) == 8 && wallet == 985m && told.Count == 1 && told[0] == MatterQuivers.Why.NotLearned,
                $"something the wearer hasn't learned isn't made, and they are told once, not at every look ({told.Count} time)");

            may = MatterQuivers.Why.None;
            told.Clear();
            wallet = 6m;
            int part = Run() + Run();
            Check(part == 1 && Count(4) == 9 && wallet == 1m && told.Count == 1 && told[0] == MatterQuivers.Why.CantPay,
                $"with EMC for one of the two missing, one is made and the wearer is told once that the EMC ran out ({part} made, wallet at {wallet})");

            wallet = 1000m;
            told.Clear();
            int rest = Run();
            Put(4, null);
            int emptied = Run();
            Put(4, new ItemStack(arrow, 4));
            int back = Run();
            Put(4, new ItemStack(arrow, 20));
            int more = Run();
            Take(4, 1);
            int one = Run();
            Check(rest == 1 && emptied == 0 && back == 0 && more == 0 && one == 1 && Count(4) == 20 && told.Count == 0,
                $"with EMC again the last one is made; the whole stack taken out stops it; four put back are kept at four; twenty put in are kept at twenty ({Count(4)} after one was used)");

            // 1.29.18: a single arrow. The game's bow takes its arrow with TakeOut(1), which empties a slot that holds one.
            Put(6, new ItemStack(arrow, 1));
            int second = Run();
            Take(6, 1);
            int third = Run();
            bool held = Count(6) == 2;
            Put(6, null);
            Run();
            Check(second == 1 && third == 1 && held, $"one arrow put in gets a second at once ({second} made), so a shot leaves one to copy and is made up again ({third} made)");

            // 1.29.18: the twenty arrows swapped for ten of the same (a player's click, or a whole quiver swapped for another).
            Put(4, new ItemStack(arrow, 10));
            int unasked = Run();
            Take(4, 1);
            int ofTen = Run();
            Check(unasked == 0 && ofTen == 1 && Count(4) == 10, $"a stack swapped for a smaller one of the same arrows is kept at the smaller ({unasked} bought unasked, {Count(4)} kept)");

            // 1.29.18: a wallet that refuses the sum the count said it covers (it rounds its own way): one fewer goes through.
            Put(4, new ItemStack(arrow, 20));
            Run();
            Take(4, 3);
            decimal purse = 20m;
            int rounded = MatterQuivers.Process(inv, state, _ => MatterQuivers.Why.None, _ => 5, () => purse,
                cost => { if (cost > 12) return false; purse -= (decimal)cost; return true; }, (why, st, unit) => told.Add(why));
            bool fewer = rounded == 2 && Count(4) == 19 && purse == 10m && told.Count == 1 && told[0] == MatterQuivers.Why.CantPay;
            told.Clear();
            int topped = Run();
            Check(fewer && topped == 1 && Count(4) == 20, $"when the wallet refuses three it is asked for two ({rounded} made, the purse at {purse}), and the wearer is told once");
            told.Clear();
        }

        void CheckPouch()
        {
            if (!ReadyToWear()) return;
            ItemStack quiver = new ItemStack(dark);
            Wear(quiver);
            Put(4, new ItemStack(arrow, 20));
            Run();

            // A bag with something in it can't be crafted with: no ordinary slot takes it, the crafting grid's neither.
            // So the pouch is made from an empty quiver, and no recipe has contents to keep.
            try
            {
                ItemStack emptyQuiver = new ItemStack(dark);
                var grid = new EmcCraftGrid(EmcCraft.InventoryClass, "vintagee-selftest-quiver", sapi);
                bool fullRefused = !grid[0].CanHold(new DummySlot(quiver)), emptyTaken = grid[0].CanHold(new DummySlot(emptyQuiver));
                Check(fullRefused && emptyTaken, $"a crafting grid refuses the quiver while it holds arrows and takes an empty one (refused: {fullRefused}, taken: {emptyTaken})");
            }
            catch (Exception e) { Check(false, "whether a crafting grid takes a quiver that holds arrows couldn't be looked at: " + e.GetType().Name + ": " + e.Message); }

            // Made now: a new pouch has its eight slots at once.
            Wear(null);
            Run();
            Wear(new ItemStack(red));
            int newPouch = inv.Count - 4;
            int newGrew = BagSlots.GrowWorn(inv);
            Check(newPouch == 8 && newGrew == 0 && Takes(11, stick) && SlotColour(11) == Colour(red), $"a pouch as the recipe makes it now has its {newPouch} slots at once");
            Wear(quiver);
            Run();

            // A pouch made by 1.29.17's recipe took the quiver's data, its record of four slots included: the arrows stay, and the slots take anything.
            ItemStack pouch = new ItemStack(red);
            pouch.Attributes = (ITreeAttribute)quiver.Attributes.Clone();
            Wear(null);
            int off = inv.Count;
            int forgotten = Run();
            bool cleared = state.Count == 0;
            Wear(pouch);
            int asMade = inv.Count - 4;                 // the quiver's own record of four slots came with its data
            int grewPouch = BagSlots.GrowWorn(inv);     // what the server does within a second of it being worn
            bool upgraded = off == 4 && forgotten == 0 && cleared && asMade == 4 && grewPouch == 1 && inv.Count == 12 && Count(4) == 20 && inv[4].Itemstack?.Collectible == arrow
                && Takes(5, arrow) && Takes(5, stick) && Takes(11, stick) && SlotColour(5) == Colour(red) && SlotColour(11) == Colour(red);
            Check(upgraded, $"taken off, its slots are gone and nothing is remembered; a pouch 1.29.17 made from a worn quiver gets its eight slots ({asMade} at first, {inv.Count - 4} once the server has looked), red ({SlotColour(11)}), taking a stick too");

            Put(5, new ItemStack(stick, 12));
            Run();
            Take(5, 6);
            Take(4, 2);
            int both = Run();
            Check(both == 8 && Count(5) == 12 && Count(4) == 20, $"the pouch keeps sticks stocked as well as arrows ({both} made: back to {Count(5)} sticks and {Count(4)} arrows)");
            Wear(null);
        }

        void CheckAlchemicalBag()
        {
            if (!ReadyToWear()) return;
            // 1.29.17: an Alchemical Bag upgraded after it was worn. The game makes a bag's slots from the stack's own
            // record once it has one, and the upgrade hands that record on: 32 slots in a 48-slot bag until BagSlots adds them.
            Item bag32 = sapi.World.GetItem(new AssetLocation("vintagee:alchemicalbag-white")), bag48 = sapi.World.GetItem(new AssetLocation("vintagee:alchemicalbagdark-white"));
            if (bag32 == null || bag48 == null) { Check(false, "the Alchemical Bag and its dark matter upgrade exist"); return; }
            ItemStack small = new ItemStack(bag32);
            Wear(small);
            int worn = inv.Count - 4;
            Put(4 + 31, new ItemStack(stick, 7));
            ItemStack big = new ItemStack(bag48);
            big.Attributes = (ITreeAttribute)small.Attributes.Clone();
            Wear(big);
            int before = inv.Count - 4;
            int grew = BagSlots.GrowWorn(inv);
            int after = inv.Count - 4;
            int again = BagSlots.GrowWorn(inv);
            bool kept = Count(4 + 31) == 7 && inv[4 + 47] is ItemSlotBagContent && Takes(4 + 47, stick);
            Wear(new ItemStack(bag48));
            int fresh = inv.Count - 4;
            int freshGrew = BagSlots.GrowWorn(inv);
            Item sack = sapi.World.GetItem(new AssetLocation("game:linensack"));
            int others = 0;
            if (sack != null)
            {
                Wear(new ItemStack(sack));
                others = BagSlots.GrowWorn(inv);
            }
            Wear(null);
            Check(worn == 32 && before == 32 && grew == 1 && after == 48 && again == 0 && kept && fresh == 48 && freshGrew == 0 && others == 0,
                $"an Alchemical Bag worn ({worn} slots) and then upgraded with dark matter had {before} slots; it now gets its {after}, with what was in it kept, once ({grew}, then {again}); a bag never worn has {fresh} without help, and the game's own sack is left alone");
        }
    }
}
