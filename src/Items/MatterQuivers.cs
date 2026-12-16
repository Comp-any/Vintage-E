using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace VintageE
{
    /// <summary>
    /// The Ever-full Quiver and the Ever-full Pouch (1.29.17): bags for a bag slot whose slots are kept stocked from
    /// the wearer's EMC.
    ///
    /// Both are ordinary game bags (the game's HeldBag behaviour; the quiver has four slots, the pouch eight), so nothing
    /// about how a player's bags are saved or sent changes. The quiver's slots take what the game's quiver takes
    /// (the arrow storage flag); the pouch's take anything. The slots have their own colour (the bag's slotBgColor).
    ///
    /// A slot is kept at the most it has held since the stack in it was put there, and never at fewer than two (the
    /// item's emcQuiverAtLeast): whenever it holds fewer, the missing ones are made for their EMC value (what burning
    /// one gives, so nothing is gained), as many as the wearer can pay for. An empty slot is kept at nothing, so taking
    /// the whole stack out stops it. Only things the wearer has learned are made (the setting QuiversNeedLearned), and
    /// nothing without a value or barred from transmuting.
    ///
    /// Why two (1.29.18): the game's bow takes its arrow with ItemSlot.TakeOut(1), which empties a slot that holds
    /// one. A single arrow put in was shot and never made again, since an empty slot says nothing of what it held.
    ///
    /// "The stack that was put there" is the stack object itself, not the kind of thing (1.29.18). The game keeps a
    /// slot's stack object while it is added to, taken from or shot from, and puts another object there when a player
    /// swaps the stack or the whole quiver for another. Going by the kind, a slot kept at 64 arrows went on being kept
    /// at 64 when a quiver holding ten of the same arrows was swapped in within one look, and 54 were bought unasked.
    ///
    /// The bow needs no change: the game's bow takes the first arrow it finds in the shooter's slots, bags included
    /// (ItemBow.GetNextArrow, read from 1.22.7), and the server puts another in its place within a fifth of a second.
    ///
    /// What a slot is kept at is remembered while the server runs, not saved: after a restart a slot is kept at what
    /// it holds then.
    /// </summary>
    public class MatterQuivers
    {
        /// <summary>The item attribute that marks a bag whose slots are kept stocked.</summary>
        public const string Marker = "emcQuiver";

        /// <summary>How often the worn quivers are looked at (ms). A bow takes far longer than this between two arrows.</summary>
        public const int TickMs = 200;

        /// <summary>Why a slot wasn't filled up.</summary>
        public enum Why
        {
            None,
            /// <summary>The wearer hasn't learned what is in the slot.</summary>
            NotLearned,
            /// <summary>It has no EMC value, or may not be transmuted.</summary>
            NoValue,
            /// <summary>The wearer's EMC doesn't cover even one.</summary>
            CantPay
        }

        /// <summary>The item attribute for the fewest a slot is kept at (2: one to use, one to copy).</summary>
        public const string AtLeast = "emcQuiverAtLeast";

        /// <summary>What one slot is kept at.</summary>
        public class Kept
        {
            /// <summary>The stack in the slot (the object the game holds there); null for nothing.</summary>
            public object What;
            /// <summary>The most it has held since that was put in.</summary>
            public int Mark;
            /// <summary>What the wearer was last told about this slot, so it is said once and not five times a second.</summary>
            public Why Told;
        }

        readonly VintageEModSystem mod;
        readonly ICoreServerAPI sapi;
        /// <summary>By player, then by slot (<see cref="KeyOf"/>).</summary>
        readonly Dictionary<string, Dictionary<int, Kept>> kept = new Dictionary<string, Dictionary<int, Kept>>();

        /// <summary>Things made since the server started (the doctor's line, the self-test).</summary>
        public long Made { get; private set; }

        public MatterQuivers(VintageEModSystem mod, ICoreServerAPI sapi)
        {
            this.mod = mod;
            this.sapi = sapi;
        }

        public static bool IsQuiver(ItemStack stack) => stack?.Collectible?.Attributes?[Marker].AsBool(false) == true;

        /// <summary>The fewest a slot of this bag is kept at.</summary>
        public static int AtLeastOf(ItemStack bag) => Math.Max(1, bag?.Collectible?.Attributes?[AtLeast].AsInt(1) ?? 1);

        public static int KeyOf(int bagIndex, int slotIndex) => bagIndex * 1000 + slotIndex;

        // ---------------------------------------------------------------- the rule (no game objects: the self-test runs it)

        /// <summary>
        /// Looks at one slot: brings what it is kept at up to date and returns how many are missing.
        /// An empty slot is kept at nothing; another stack in the slot starts again at what is there, or at
        /// <paramref name="atLeast"/> if that is more; more than before raises the mark (never past a full stack);
        /// fewer than the mark is what is missing.
        /// </summary>
        /// <param name="what">The stack in the slot, as the object it is; null for an empty slot.</param>
        public static int Missing(Kept slot, object what, int count, int maxStack, int atLeast = 1)
        {
            if (slot == null) return 0;
            if (what == null || count <= 0)
            {
                slot.What = null; slot.Mark = 0; slot.Told = Why.None;
                return 0;
            }
            int full = Math.Max(1, maxStack);
            if (!ReferenceEquals(slot.What, what))
            {
                slot.What = what;
                slot.Mark = Math.Max(Math.Min(count, full), Math.Min(Math.Max(1, atLeast), full));
                slot.Told = Why.None;
            }
            else if (count >= slot.Mark) slot.Mark = Math.Min(count, full);
            return Math.Max(0, slot.Mark - count);
        }

        /// <summary>How many of the missing ones the wearer's EMC covers at <paramref name="unit"/> each.</summary>
        public static int Affordable(int missing, double unit, decimal balance)
        {
            if (missing <= 0 || !(unit > 0) || double.IsInfinity(unit) || balance <= 0) return 0;
            decimal each;
            try { each = (decimal)unit; }
            catch (OverflowException) { return 0; }
            if (each <= 0) return 0;
            decimal can = Math.Floor(balance / each);
            return can >= missing ? missing : (int)can;
        }

        /// <summary>
        /// Goes through a backpack inventory's bag-content slots and fills up the ones that belong to a quiver.
        /// The wallet, the rules and the telling are handed in, so the server test can run it on a real inventory
        /// with no player. Returns how many things were made.
        /// </summary>
        public static int Process(IInventory inv, Dictionary<int, Kept> state, System.Func<ItemStack, Why> allowed, System.Func<ItemStack, double> unitValue,
            System.Func<decimal> balance, System.Func<double, bool> pay, System.Action<Why, ItemStack, double> tell)
        {
            if (inv == null || state == null) return 0;
            int count = inv.Count;
            // Most players wear no quiver: nothing is remembered and nothing more is looked at.
            bool any = false;
            for (int i = 0; i < count && !any; i++)
            {
                ItemSlot s = inv[i];
                if (s is ItemSlotBagContent) break; // the bag slots come first
                any = IsQuiver(s?.Itemstack);
            }
            if (!any)
            {
                if (state.Count > 0) state.Clear();
                return 0;
            }

            int made = 0;
            HashSet<int> seen = new HashSet<int>();
            for (int i = 0; i < count; i++)
            {
                if (!(inv[i] is ItemSlotBagContent slot)) continue;
                if (slot.BagIndex < 0 || slot.BagIndex >= count || !IsQuiver(inv[slot.BagIndex]?.Itemstack)) continue;
                int key = KeyOf(slot.BagIndex, slot.SlotIndex);
                seen.Add(key);
                if (!state.TryGetValue(key, out Kept k)) state[key] = k = new Kept();

                ItemStack stack = slot.Itemstack;
                int have = stack?.StackSize ?? 0;
                int missing = Missing(k, have > 0 ? stack : null, have, stack?.Collectible?.MaxStackSize ?? 0, AtLeastOf(inv[slot.BagIndex].Itemstack));
                if (missing <= 0) continue;

                Why why = allowed(stack);
                double unit = why == Why.None ? unitValue(stack) : 0;
                if (why == Why.None && !(unit > 0)) why = Why.NoValue;
                int buy = why == Why.None ? Affordable(missing, unit, balance()) : 0;
                if (why == Why.None && buy <= 0) why = Why.CantPay;
                if (why == Why.None && !pay(unit * buy))
                {
                    // The wallet rounds a sum its own way, so it can refuse what the count above said it covers: one fewer may go through.
                    if (buy > 1 && pay(unit * (buy - 1))) buy--;
                    else { why = Why.CantPay; buy = 0; }
                }
                if (buy > 0)
                {
                    stack.StackSize += buy;
                    slot.MarkDirty();
                    made += buy;
                    if (buy < missing) why = Why.CantPay;
                }
                if (why == Why.None) k.Told = Why.None;
                else if (k.Told != why)
                {
                    k.Told = why;
                    tell(why, stack, unit);
                }
            }
            // A quiver that was taken off, or moved to another bag slot: its slots are kept at nothing.
            if (seen.Count < state.Count)
            {
                List<int> gone = null;
                foreach (int key in state.Keys) if (!seen.Contains(key)) (gone ??= new List<int>()).Add(key);
                if (gone != null) foreach (int key in gone) state.Remove(key);
            }
            return made;
        }

        // ---------------------------------------------------------------- the server

        public void Tick()
        {
            // Once a second: a Vintage-E bag upgraded after it was worn gets the slots it should have (see BagSlots).
            bool grow = ++ticks % 5 == 0;
            bool restock = mod.Config?.QuiversRestock == true && mod.Emc != null;
            if (!grow && !restock) return;
            foreach (IPlayer p in sapi.World.AllOnlinePlayers)
            {
                if (!(p is IServerPlayer player) || player.ConnectionState != EnumClientState.Playing || player.Entity?.Alive != true) continue;
                try
                {
                    if (grow) BagsGrown += BagSlots.GrowWorn(player.InventoryManager?.GetOwnInventory(GlobalConstants.backpackInvClassName));
                    if (restock) Restock(player);
                }
                catch (Exception e)
                {
                    if (!failed.Add(player.PlayerUID)) continue;
                    sapi.Logger.Warning("Vintage-E: looking after {0}'s bags failed ({1}: {2}). Said once for this player.", player.PlayerName, e.GetType().Name, e.Message);
                }
            }
        }

        readonly HashSet<string> failed = new HashSet<string>();
        int ticks;
        /// <summary>Worn Vintage-E bags given their missing slots since the server started.</summary>
        public int BagsGrown { get; private set; }

        Dictionary<int, Kept> StateOf(string uid)
        {
            if (!kept.TryGetValue(uid, out var state)) kept[uid] = state = new Dictionary<int, Kept>();
            return state;
        }

        void Restock(IServerPlayer player)
        {
            IInventory inv = player.InventoryManager?.GetOwnInventory(GlobalConstants.backpackInvClassName);
            if (inv == null) return;
            Made += Process(inv, StateOf(player.PlayerUID),
                allowed: stack => Allowed(player, stack),
                unitValue: stack => mod.Emc.GetValue(stack),
                balance: () => EmcWallet.Balance(player),
                pay: cost => EmcWallet.TryPay(player, cost),
                tell: (why, stack, unit) => Tell(player, why, stack, unit));
        }

        /// <summary>Whether the quiver may make more of this for this player.</summary>
        public Why Allowed(IPlayer player, ItemStack stack)
        {
            if (stack?.Collectible == null || mod.Emc == null) return Why.NoValue;
            if (stack.Collectible is IEmcStorageItem || mod.Emc.IsNoTransmute(stack.Collectible)) return Why.NoValue;
            if (mod.Config?.QuiversNeedLearned != false && !PlayerEmc.Knows(player, EmcCommands.KnowledgeKey(mod, stack))) return Why.NotLearned;
            return Why.None;
        }

        void Tell(IServerPlayer player, Why why, ItemStack stack, double unit)
        {
            string name = EmcCommands.ChatSafe(stack?.GetName() ?? "?");
            string key = why == Why.NotLearned ? "vintagee:quiver-notlearned" : why == Why.NoValue ? "vintagee:quiver-novalue" : "vintagee:quiver-cantpay";
            player.SendIngameError("vintagee-quiver", Lang.GetL(player.LanguageCode, key, name, EmcFormat.Format(unit)));
        }

        /// <summary>The player left: nothing of theirs is remembered.</summary>
        public void Forget(string uid)
        {
            if (uid == null) return;
            kept.Remove(uid);
            failed.Remove(uid);
        }

        /// <summary>
        /// Whether one of the player's quivers holds this thing and its slot is as full as it is kept. A matter arrow
        /// that comes back then (the quiver has already made the one that replaced it) is turned back into EMC
        /// instead of being added, or every shot would cost a whole arrow and the arrows would pile up.
        /// </summary>
        public bool HoldsFull(IServerPlayer player, ItemStack stack)
        {
            if (player == null || stack?.Collectible == null || mod.Config?.QuiversRestock != true) return false;
            if (!kept.TryGetValue(player.PlayerUID, out var state) || state.Count == 0) return false;
            IInventory inv = player.InventoryManager?.GetOwnInventory(GlobalConstants.backpackInvClassName);
            return inv != null && HoldsFull(inv, state, stack.Collectible);
        }

        public static bool HoldsFull(IInventory inv, Dictionary<int, Kept> state, CollectibleObject what)
        {
            if (inv == null || state == null || what == null) return false;
            int count = inv.Count;
            for (int i = 0; i < count; i++)
            {
                if (!(inv[i] is ItemSlotBagContent slot) || slot.Itemstack?.Collectible != what) continue;
                if (slot.BagIndex < 0 || slot.BagIndex >= count || !IsQuiver(inv[slot.BagIndex]?.Itemstack)) continue;
                if (state.TryGetValue(KeyOf(slot.BagIndex, slot.SlotIndex), out Kept k) && ReferenceEquals(k.What, slot.Itemstack) && k.Mark > 0 && slot.Itemstack.StackSize >= k.Mark) return true;
            }
            return false;
        }
    }
}
