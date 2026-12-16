using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace VintageE
{
    /// <summary>
    /// A Vintage-E bag gets all the slots its item has (1.29.17).
    ///
    /// The game makes a worn bag's slots from the stack's own record of them once the stack has one
    /// (CollectibleBehaviorHeldBag.GetOrCreateSlots, read from 1.22.7: the item's slot count is only used for a bag
    /// that has never been worn). An upgrade recipe hands the old bag's data to the new one, record included, so an
    /// Alchemical Bag that had been worn still had 32 slots as a Dark Matter one (48) and as a Red Matter one (64).
    /// The server test showed it: 32 after the upgrade, 48 for a bag never worn before it.
    ///
    /// The missing entries are added to the record of the bags a player wears; the bag slot is then marked changed, so
    /// both sides make the slots again. Only Vintage-E's own bags are touched.
    /// </summary>
    public static class BagSlots
    {
        /// <summary>Adds the slots the bag's item has and its stack's record lacks. True when any were added.</summary>
        public static bool Grow(ItemStack bag)
        {
            if (bag?.Collectible?.Code == null || bag.Collectible.Code.Domain != "vintagee") return false;
            int want = bag.Collectible.Attributes?["backpack"]["quantitySlots"].AsInt(0) ?? 0;
            // No record yet: the bag has never been worn, and the game will make every slot itself.
            ITreeAttribute slots = bag.Attributes?.GetTreeAttribute("backpack")?.GetTreeAttribute("slots");
            if (want <= 0 || slots == null) return false;
            bool grew = false;
            for (int i = 0; i < want; i++)
            {
                string key = "slot-" + i;
                if (slots.HasAttribute(key)) continue;
                slots[key] = new ItemstackAttribute(null);
                grew = true;
            }
            return grew;
        }

        /// <summary>Grows the bags worn in a backpack inventory's bag slots. Returns how many grew.</summary>
        public static int GrowWorn(IInventory backpack)
        {
            if (backpack == null) return 0;
            int grown = 0;
            for (int i = 0; i < backpack.Count; i++)
            {
                ItemSlot slot = backpack[i];
                if (slot is ItemSlotBagContent) break; // the bag slots come first
                if (slot?.Itemstack == null || !Grow(slot.Itemstack)) continue;
                slot.MarkDirty(); // the game makes the bag's slots again, and sends the bag to the player's game
                grown++;
            }
            return grown;
        }
    }
}
