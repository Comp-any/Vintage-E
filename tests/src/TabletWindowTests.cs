using System;
using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace VintageE
{
    /// <summary>The table and tablet window: it fits the screen (the long explanations fold away when it wouldn't fit with them, or as the player's Help button says, and then the grid of known items gives up rows) and stays with its tablet.</summary>
    public sealed class TabletWindowTests : VeTest
    {
        TabletWindowTests(Ctx c) : base(c) { }

        [QuickTest] static void TabletWindowFitsScreen(Ctx c) => new TabletWindowTests(c).CheckTabletWindowFitsScreen();
        [QuickTest] static void WindowFollowsItsTablet(Ctx c) => new TabletWindowTests(c).CheckWindowFollowsItsTablet();
        [QuickTest] static void SymbolsFontsLack(Ctx c) => new TabletWindowTests(c).CheckSymbolsFontsLack();
        [QuickTest] static void TabletWindowLabels(Ctx c) => new TabletWindowTests(c).CheckTabletWindowLabels();

        void CheckTabletWindowFitsScreen()
        {
            // A window like the tablet's: 300 pixels of frame and controls, 51 a row, 260 of explanations.
            System.Func<bool, int, double> height = (help, rows) => 300 + rows * 51 + (help ? 260 : 0);
            int tall = TabletLayout.Rows(false, 1080, height), small = TabletLayout.Rows(false, 520, height), tiny = TabletLayout.Rows(false, 300, height);
            int tallHelp = TabletLayout.Rows(true, 1080, height), midHelp = TabletLayout.Rows(true, 800, height);
            Check(tall == 6 && small == 4 && tiny == TabletLayout.MinRows && tallHelp == 6 && midHelp == 4,
                $"the tablet window fits the screen: all six rows where there is room, fewer on a small screen or with the explanations open ({tall}, {small}, {tiny}; with them {tallHelp}, {midHelp})");
        }

        void CheckWindowFollowsItsTablet()
        {
            // The window goes by the tablet that was opened: not by an Arcane Tablet somewhere else in the inventory, and
            // not by where the hotbar's selection has gone since.
            Item plainTablet = sapi.World.GetItem(new AssetLocation("vintagee:transmutationtablet")), arcaneTablet = sapi.World.GetItem(new AssetLocation("vintagee:arcanetablet"));
            if (plainTablet != null && arcaneTablet != null)
            {
                var bag = new DummyInventory(sapi, 4);
                bag[0].Itemstack = new ItemStack(arcaneTablet);
                bag[2].Itemstack = new ItemStack(plainTablet);
                string bagId = bag.InventoryID;
                System.Func<ItemSlot, string, int, bool> arcaneWindow = (hand, inv, id) => TabletLayout.Arcane(TabletMagnet.PickTablet(bag.Where(sl => sl.Itemstack != null), hand, inv, id)?.Itemstack);
                bool located = TabletMagnet.Locate(bag[2], out string plainInv, out int plainId) && plainInv == bagId && plainId == 2;
                bool loose = TabletMagnet.Locate(new DummySlot(new ItemStack(plainTablet)), out string noInv, out int noId) || noInv != null || noId != -1;
                Check(located && !loose, $"the tablet a window was opened from is named by its inventory and slot ({plainInv}, {plainId})");
                Check(!arcaneWindow(bag[2], null, -1) && arcaneWindow(bag[0], null, -1) && arcaneWindow(bag[1], null, -1) && !TabletLayout.Arcane(null),
                    "a Transmutation Tablet in the hand opens its own window even with an Arcane Tablet in the inventory; the Emc Craft button and the Arcane title are for the Arcane Tablet");
                // Opened from slot 2 (the plain one), then the selection moves to the Arcane Tablet, or off the tablets.
                bool stays = !arcaneWindow(bag[0], bagId, 2) && !arcaneWindow(bag[1], bagId, 2) && arcaneWindow(bag[2], bagId, 0);
                // A place that holds no tablet (an empty slot, another inventory, the tablet taken out): back to the hand, then the first carried.
                bool fallsBack = arcaneWindow(bag[0], bagId, 1) && !arcaneWindow(bag[2], bagId + "x", 0) && arcaneWindow(bag[0], bagId, 9);
                bag[2].Itemstack = null;
                fallsBack &= arcaneWindow(bag[1], bagId, 2);
                bag[0].Itemstack = null;
                fallsBack &= TabletMagnet.PickTablet(bag.Where(sl => sl.Itemstack != null), bag[1], bagId, 2) == null;
                Check(stays && fallsBack, "the tablet window stays with the tablet it was opened from when the hotbar's selection moves, and goes by the hand again once that slot holds no tablet");
            }
            else Check(false, "the two tablets exist (vintagee:transmutationtablet, vintagee:arcanetablet)");
        }

        void CheckSymbolsFontsLack()
        {
            // Characters a game font may lack (the boxes left of the doctor's cards, the arrow in the crafting window).
            string symbols = "A \u2192 B \u2713 done \u26a0 \u25b8 open \u2264 3";
            Check(Glyphs.Safe(symbols, _ => false) == "A -> B OK done ! \u00bb open <= 3" && ReferenceEquals(Glyphs.Safe(symbols, _ => true), symbols)
                && Glyphs.Safe("caf\u00e9 \u00b7 na\u00efve \u00d7 2", _ => false) == "caf\u00e9 \u00b7 na\u00efve \u00d7 2" && Glyphs.Safe(null, _ => false) == null
                && Glyphs.Safe("\u25cb off \u25cf on", _ => false) == "o off * on",
                "symbols the font can't draw are swapped for plain ones (-> OK ! <=), and text it can draw is left exactly as it is");
        }

        void CheckTabletWindowLabels()
        {
            string title = Lang.GetL("en", "vintagee:gui-arcanetablet-title");
            Check(title == "Arcane Tablet" && Lang.GetL("en", "vintagee:gui-help-show") == "Help", "the Arcane Tablet's window has its own title, and the Help button its label");
        }
    }
}
