using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;

namespace VintageE
{
    /// <summary>
    /// 1.29.17: the Dark Matter Quiver and the Ever-full Pouch. The server test has no player to wear one, so it
    /// builds the game's own backpack inventory (the class a player's bag slots are), wears the bags in it and runs
    /// the restocking on it with a stand-in wallet: the slots the game makes for the bags, what they take, their
    /// colour, and every case of the rule.
    /// </summary>
    public partial class SelfTest
    {
        void CheckQuivers()
        {
            Line("The Dark Matter Quiver and the Ever-full Pouch (1.29.17)");
            Item dark = sapi.World.GetItem(new AssetLocation("vintagee:matterquiver-dark")), red = sapi.World.GetItem(new AssetLocation("vintagee:matterquiver-red"));
            Item arrow = sapi.World.GetItem(new AssetLocation("game:arrow-flint")), stick = sapi.World.GetItem(new AssetLocation("game:stick"));
            if (dark == null || red == null || arrow == null || stick == null) { Check(false, "the quiver, the pouch, a flint arrow and a stick exist"); return; }

            // The items: the game's kind of bag, four slots and eight, the quiver's for arrows only, each with its own slot colour.
            int Slots(Item i) => i.Attributes?["backpack"]["quantitySlots"].AsInt(0) ?? 0;
            int Flags(Item i) => i.Attributes?["backpack"]["storageFlags"].AsInt(0) ?? 0;
            string Colour(Item i) => i.Attributes?["backpack"]["slotBgColor"].AsString(null);
            bool Bag(Item i) => i.GetCollectibleInterface<IHeldBag>() != null && MatterQuivers.IsQuiver(new ItemStack(i)) && i.MaxStackSize == 1
                && (i.StorageFlags & EnumItemStorageFlags.Backpack) != 0 && i.CreativeInventoryTabs != null && i.CreativeInventoryTabs.Contains("vintagee");
            Check(Bag(dark) && Bag(red) && Slots(dark) == 4 && Slots(red) == 8 && Flags(dark) == (int)EnumItemStorageFlags.Arrow && Flags(red) == 0
                && Colour(dark) != null && Colour(red) != null && Colour(dark) != Colour(red),
                $"both are the game's kind of bag for a bag slot, in Vintage-E's creative tab: {Slots(dark)} and {Slots(red)} slots, the quiver's for arrows only (flag {Flags(dark)}), slot colours {Colour(dark)} and {Colour(red)}");
            string nameDark = Lang.Get("vintagee:item-matterquiver-dark"), nameRed = Lang.Get("vintagee:item-matterquiver-red");
            Check(nameDark == "Dark Matter Quiver" && nameRed == "Ever-full Pouch", $"they are called \"{nameDark}\" and \"{nameRed}\"");

            // Recipes and values: the game's quiver in four dark matter; that in four red matter, keeping what is inside.
            GridRecipe makeDark = sapi.World.GridRecipes.FirstOrDefault(r => r.Output?.Code?.ToString() == "vintagee:matterquiver-dark");
            GridRecipe makeRed = sapi.World.GridRecipes.FirstOrDefault(r => r.Output?.Code?.ToString() == "vintagee:matterquiver-red");
            double V(string code) => mod.Emc.GetValue(new ItemStack(sapi.World.GetItem(new AssetLocation(code))));
            double vDark = mod.Emc.GetValue(new ItemStack(dark)), vRed = mod.Emc.GetValue(new ItemStack(red));
            double wantDark = 4 * V("vintagee:matter-dark") + V("game:quiver"), wantRed = wantDark + 4 * V("vintagee:matter-red");
            Check(makeDark != null && makeRed != null && makeRed.CopyAttributesFrom == "Q" && Math.Abs(vDark - wantDark) < 0.01 && Math.Abs(vRed - wantRed) < 0.01,
                $"the quiver is the game's quiver in four dark matter ({vDark:0.##} EMC, expected {wantDark:0.##}); the pouch is the quiver in four red matter, keeping what is inside ({vRed:0.##}, expected {wantRed:0.##})");

            // The rule by itself.
            var k = new MatterQuivers.Kept();
            bool rule = MatterQuivers.Missing(k, 7, 10, 64) == 0 && k.Mark == 10      // put in: kept at what is there
                && MatterQuivers.Missing(k, 7, 9, 64) == 1                             // one used
                && MatterQuivers.Missing(k, 7, 10, 64) == 0 && k.Mark == 10            // made up again
                && MatterQuivers.Missing(k, 7, 16, 64) == 0 && k.Mark == 16            // more put in: kept at more
                && MatterQuivers.Missing(k, 7, 80, 64) == 0 && k.Mark == 64            // never past a full stack
                && MatterQuivers.Missing(k, 9, 5, 64) == 0 && k.Mark == 5 && k.Id == 9 // something else: starts again
                && MatterQuivers.Missing(k, 0, 0, 0) == 0 && k.Mark == 0 && k.Id == 0  // emptied: kept at nothing
                && MatterQuivers.Missing(k, 9, 3, 64) == 0 && k.Mark == 3;             // put back: kept at what is there
            bool afford = MatterQuivers.Affordable(5, 10, 1000m) == 5 && MatterQuivers.Affordable(5, 10, 25m) == 2 && MatterQuivers.Affordable(5, 10, 9.99m) == 0
                && MatterQuivers.Affordable(5, 0, 1000m) == 0 && MatterQuivers.Affordable(0, 10, 1000m) == 0 && MatterQuivers.Affordable(3, double.MaxValue, decimal.MaxValue) == 0;
            Check(rule, "a slot is kept at the most it has held since its thing was put in, never past a full stack; something else starts again; emptied, it is kept at nothing");
            Check(afford, "as many of the missing ones are made as the EMC covers: all five, two of five with 25 EMC at 10 each, none with less than one's worth or without a value");

            // The game's own backpack inventory, as a player's bag slots are.
            Type type = AccessTools.TypeByName("Vintagestory.Common.InventoryPlayerBackpacks");
            InventoryBase inv = null;
            try { inv = type == null ? null : Activator.CreateInstance(type, "backpack", "vintagee-selftest-quiver", sapi) as InventoryBase; }
            catch (Exception e) { Line("  the game's backpack inventory couldn't be made: " + e.GetType().Name + ": " + e.Message); }
            if (inv == null) { Check(false, "the game's backpack inventory can be made for the test (Vintagestory.Common.InventoryPlayerBackpacks)"); return; }

            void Wear(ItemStack bag) { inv[0].Itemstack = bag; inv[0].MarkDirty(); }
            void Put(int slot, ItemStack stack) { inv[slot].Itemstack = stack; inv[slot].MarkDirty(); }
            bool Takes(int slot, Item what) => inv[slot] != null && inv[slot].CanHold(new DummySlot(new ItemStack(what)));
            string SlotColour(int slot) => inv[slot]?.HexBackgroundColor;
            int plain = inv.Count;

            ItemStack quiver = new ItemStack(dark);
            Wear(quiver);
            bool slots = plain == 4 && inv.Count == 8 && Enumerable.Range(4, 4).All(i => inv[i] is ItemSlotBagContent)
                && Takes(4, arrow) && !Takes(4, stick) && Enumerable.Range(4, 4).All(i => SlotColour(i) == Colour(dark));
            Check(slots, $"worn in a bag slot, the quiver gives the game's inventory 4 more slots ({plain} before, {inv.Count} with it) in its colour ({SlotColour(4)}); they take a flint arrow and refuse a stick");

            // Restocking, with a stand-in wallet.
            var state = new Dictionary<int, MatterQuivers.Kept>();
            decimal wallet = 1000m;
            MatterQuivers.Why may = MatterQuivers.Why.None;
            var told = new List<MatterQuivers.Why>();
            int Run() => MatterQuivers.Process(inv, state, _ => may, _ => 5,
                () => wallet, cost => { if ((decimal)cost > wallet) return false; wallet -= (decimal)cost; return true; }, (why, st, unit) => told.Add(why));
            int Count(int slot) => inv[slot]?.Itemstack?.StackSize ?? 0;
            void Take(int slot, int n) { inv[slot].TakeOut(n); inv[slot].MarkDirty(); }

            Put(4, new ItemStack(arrow, 10));
            int first = Run();
            Take(4, 3);
            bool notFull = !MatterQuivers.HoldsFull(inv, state, MatterQuivers.IdOf(inv[4].Itemstack));
            int made = Run();
            bool full = MatterQuivers.HoldsFull(inv, state, MatterQuivers.IdOf(inv[4].Itemstack));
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

            // Upgraded to the pouch as the recipe does it (the output takes the quiver's data): the arrows stay, and the slots take anything.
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
            Check(upgraded, $"taken off, its slots are gone and nothing is remembered; made into an Ever-full Pouch it still holds the {Count(4)} arrows and gets its eight slots ({asMade} at first, {inv.Count - 4} once the server has looked), red ({SlotColour(11)}), taking a stick too");

            Put(5, new ItemStack(stick, 12));
            Run();
            Take(5, 6);
            Take(4, 2);
            int both = Run();
            Check(both == 8 && Count(5) == 12 && Count(4) == 20, $"the pouch keeps sticks stocked as well as arrows ({both} made: back to {Count(5)} sticks and {Count(4)} arrows)");
            Wear(null);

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
