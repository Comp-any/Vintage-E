using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace VintageE
{
    /// <summary>
    /// Window opened by /emc compat: every compatibility value file Vintage-E ships (last-resort values for other mods'
    /// raw materials: fish, foraged plants, creature drops, new ores), whether its mod is loaded, how many items it
    /// valued in the last mapping, and a switch to disable or enable it. A switch changes the DisabledCompat setting
    /// in the server config and remaps.
    /// </summary>
    public class GuiDialogEmcCompat : GuiDialog
    {
        const double ListWidth = 620;
        const double FullListHeight = 340;
        /// <summary>Shorter on a small screen or with a big GUI scale, so the window still fits (1.30.0).</summary>
        double ListHeight = FullListHeight;

        readonly Action<string, bool> onSet;   // (key, disabled)
        EmcCompatListPacket packet;

        public override string ToggleKeyCombinationCode => null;

        public GuiDialogEmcCompat(ICoreClientAPI capi, EmcCompatListPacket packet, Action<string, bool> onSet) : base(capi)
        {
            this.packet = packet;
            this.onSet = onSet;
            Compose();
        }

        /// <summary>A new list from the server (after a switch, with its message).</summary>
        public void Update(EmcCompatListPacket newPacket)
        {
            packet = newPacket;
            Compose();
        }

        int Count => packet.Keys?.Length ?? 0;

        /// <summary>
        /// The new look (1.30.0): how many files are in use, waiting or off behind three symbols, and each file a card with its
        /// state as a framed symbol, a line under its name and its one button. The explanation that stood above the list is the
        /// help mark's hint; a file's description is its card's hint.
        /// </summary>
        void Compose()
        {
            ListHeight = GuiKit.FitList(capi, FullListHeight, 186);
            ClearComposers();
            int active = 0, notLoaded = 0, disabled = 0;
            for (int i = 0; i < Count; i++)
            {
                if (Get(packet.Disabled, i)) disabled++;
                else if (!string.IsNullOrEmpty(packet.MissingMods?.ElementAtOrDefault(i))) notLoaded++;
                else active++;
            }
            double total = ListWidth + 24;
            double top = GuiStyle.TitleBarHeight + 6;
            ElementBounds headBounds = ElementBounds.Fixed(0, top, total, 34);
            double row = top + 34 + GuiKit.Gap;
            double bottom = row + ListHeight + GuiKit.GroupGap;
            string message = packet.Message ?? "";
            CairoFont messageFont = GuiKit.Small(packet.Error ? GuiKit.Bad : GuiKit.Dim);
            double messageHeight = Math.Max(24, GuiKit.Height(capi, messageFont, message, total - 110) + 4);
            ElementBounds messageBounds = ElementBounds.Fixed(0, bottom + 4, total - 110, messageHeight);
            ElementBounds closeBounds = ElementBounds.Fixed(total - 90, bottom, 90, 30);

            ElementBounds bgBounds = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
            bgBounds.BothSizing = ElementSizing.FitToChildren;
            ElementBounds dialogBounds = ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.CenterMiddle);

            GuiComposer c = capi.Gui
                .CreateCompo("vintagee-compat", dialogBounds)
                .AddShadedDialogBG(bgBounds)
                .AddDialogTitleBar(Lang.Get("vintagee:compat-title"), () => TryClose())
                .BeginChildElements(bgBounds)
                    .AddPanel(headBounds);
            double x = GuiKit.Pad;
            if (active > 0) x += c.AddCount(Sym.Ok, GuiKit.Good, active.ToString(), "ok|" + Lang.Get("vintagee:compat-count-active", active), x, top + 6);
            if (notLoaded > 0) x += c.AddCount(Sym.Clock, GuiKit.Dim, notLoaded.ToString(), "clock|" + Lang.Get("vintagee:compat-count-waiting", notLoaded), x, top + 6);
            if (disabled > 0) x += c.AddCount(Sym.Off, GuiKit.Care, disabled.ToString(), "off|" + Lang.Get("vintagee:compat-count-disabled", disabled), x, top + 6);
            // How this window works: a question mark in the title bar, with a few short rows.
            c.AddTitleHelp(total, Lang.Get("vintagee:compat-help-rows"));

            var cards = new GuiCards(c, 0, row, ListWidth, ListHeight, "scrollbar");
            string enable = Lang.Get("vintagee:compat-enable"), disable = Lang.Get("vintagee:compat-disable");
            double buttonWidth = Math.Max(GuiLayout.ButtonWidth(enable, 70), GuiLayout.ButtonWidth(disable, 70));
            const double CardHeight = 48, StateWidth = 190;
            double nameWidth = ListWidth - 46 - StateWidth - buttonWidth - 24;
            for (int i = 0; i < Count; i++)
            {
                string key = packet.Keys[i];
                string name = packet.Names?.ElementAtOrDefault(i) ?? key;
                string mods = packet.Mods?.ElementAtOrDefault(i) ?? "";
                string missing = packet.MissingMods?.ElementAtOrDefault(i) ?? "";
                string desc = packet.Descriptions?.ElementAtOrDefault(i) ?? "";
                bool off = Get(packet.Disabled, i);
                int used = Get(packet.UsedCounts, i), rules = Get(packet.RuleCounts, i);
                // The state: a symbol in a frame, a word or two beside the button, and the old sentence in the hint.
                Sym symbol; double[] colour; string word;
                if (off) { symbol = Sym.Off; colour = GuiKit.Care; word = Lang.Get("vintagee:compat-state-disabled"); }
                else if (missing.Length > 0) { symbol = Sym.Clock; colour = GuiKit.Dim; word = Lang.Get("vintagee:compat-word-waiting"); }
                else { symbol = Sym.Ok; colour = GuiKit.Good; word = Lang.Get(used == 1 ? "vintagee:compat-word-item" : "vintagee:compat-word-items", used); }
                string line = Lang.Get(rules == 1 ? "vintagee:compat-line-one" : "vintagee:compat-line", mods, rules);
                cards.Panel(CardHeight);
                c.AddLiveSymbol(symbol, cards.At(GuiKit.Pad, 11, 26, 26), colour, null, true);
                c.AddDynamicText(name, GuiKit.Text(off ? GuiKit.Dim : GuiKit.Ink).WithWeight(Cairo.FontWeight.Bold), cards.At(46, 5, nameWidth, 22));
                c.AddDynamicText(line, GuiKit.Small(GuiKit.Faint), cards.At(46, 26, nameWidth, 20));
                // (Measured and set from the left: a text box that ends where its words end shaves the last letter.)
                double wordWidth = Math.Min(StateWidth, Math.Ceiling(GuiKit.Width(GuiKit.Small(colour), word)) + 4);
                c.AddDynamicText(word, GuiKit.Small(colour), cards.At(46 + nameWidth + StateWidth - wordWidth, 15, wordWidth, 20));
                // The card says the rest; its hint is what the file is for.
                cards.Hint(desc, cards.At(0, 0, ListWidth - buttonWidth - 16, CardHeight));
                bool nowOff = off;
                c.AddSmallButton(off ? enable : disable, () => { Switch(key, !nowOff); return true; }, cards.At(ListWidth - buttonWidth - 8, 10, buttonWidth, 28), EnumButtonStyle.Small);
                cards.Next(CardHeight);
            }
            if (Count == 0) c.AddDynamicText(Lang.Get("vintagee:compat-none"), GuiKit.Text(), cards.At(4, 4, ListWidth - 8, 40));
            cards.End();
            c.AddDynamicText(message, messageFont, messageBounds, "message")
             .AddSmallButton(Lang.Get("vintagee:missing-close"), () => TryClose(), closeBounds);
            SingleComposer = c.EndChildElements().Compose();
            cards.Composed(SingleComposer);
        }

        static bool Get(bool[] arr, int i) => arr != null && i < arr.Length && arr[i];
        static int Get(int[] arr, int i) => arr != null && i < arr.Length ? arr[i] : 0;

        void Switch(string key, bool disabled)
        {
            SingleComposer?.GetDynamicText("message")?.SetNewText(Lang.Get("vintagee:compat-working"));
            onSet?.Invoke(key, disabled);
        }
    }
}
