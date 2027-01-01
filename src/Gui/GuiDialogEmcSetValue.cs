using System;
using System.Globalization;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace VintageE
{
    /// <summary>
    /// The small box the "Set EMC value" hotkey opens for the block or item under the mouse (see <see cref="HoveredStack"/>):
    /// its value, and boxes for the blacklist, the gray list and free ingredients, as the server has them now. Change any
    /// and press Save or Enter: the server applies them all and works the values out once. Unpin takes a value set by hand
    /// off again, so the item goes back to what recipes give it. Admins only; the server checks too.
    /// </summary>
    public class GuiDialogEmcSetValue : GuiDialog
    {
        const double Width = 360;

        readonly ItemStack stack;
        readonly EmcItemStatePacket state;
        readonly Action<EmcItemEditPacket> onSave;
        readonly Action onExplain;
        readonly DisplayInventory iconInventory;
        string initialText = "";

        public override string ToggleKeyCombinationCode => null;
        /// <summary>Above the handbook (0.2) and container windows.</summary>
        public override double DrawOrder => 0.3;
        public override double InputOrder => 0.3;
        public override bool UnregisterOnClose => true;

        public GuiDialogEmcSetValue(ICoreClientAPI capi, ItemStack stack, EmcItemStatePacket state, Action<EmcItemEditPacket> onSave, Action onExplain = null) : base(capi)
        {
            this.onExplain = onExplain;
            this.stack = stack.Clone();
            this.stack.StackSize = 1;
            this.state = state;
            this.onSave = onSave;
            iconInventory = new DisplayInventory(capi, "setvalue-" + Guid.NewGuid().ToString("N"), 1);
            iconInventory[0].Itemstack = this.stack;
            Compose();
        }

        bool FromFiles(string what) => state.FromFiles != null && state.FromFiles.Contains(what);

        /// <summary>
        /// The new look (1.30.0): what the thing is worth now behind a symbol, the value to type, and the three lists as
        /// switches with a word or two. The sentences that stood by them are their hints; the paragraph under them is the help
        /// mark's; a list that a value file decides has a lock that says so.
        /// </summary>
        void Compose()
        {
            string T(string key) => Lang.Get("vintagee:" + key);
            string name;
            try { name = stack.GetName(); } catch { name = stack.Collectible?.Code?.ToShortString() ?? "?"; }
            string code = (stack.Class == EnumItemClass.Block ? "block:" : "item:") + stack.Collectible.Code;

            ElementBounds bgBounds = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
            bgBounds.BothSizing = ElementSizing.FitToChildren;
            ElementBounds dialogBounds = ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.CenterMiddle);
            GuiComposer c = capi.Gui
                .CreateCompo("vintagee-setvalue", dialogBounds)
                .AddShadedDialogBG(bgBounds)
                .AddDialogTitleBar(T("setvalue-title"), () => TryClose())
                .BeginChildElements(bgBounds);

            // The thing: its picture, its name, its code.
            double top = GuiStyle.TitleBarHeight + 6;
            const double TextX = 60;
            double nameHeight = Math.Max(20, GuiKit.Height(capi, GuiKit.Text(), name, Width - TextX));
            double codeHeight = Math.Max(16, GuiKit.Height(capi, GuiKit.Small(GuiKit.Faint), code, Width - TextX));
            c.AddItemSlotGrid(iconInventory, _ => { }, 1, ElementStdBounds.SlotGrid(EnumDialogArea.None, 0, top, 1, 1), "icon")
             .AddStaticText(name, GuiKit.Text(), ElementBounds.Fixed(TextX, top + 2, Width - TextX, nameHeight))
             .AddStaticText(code, GuiKit.Small(GuiKit.Faint), ElementBounds.Fixed(TextX, top + 4 + nameHeight, Width - TextX, codeHeight));
            double y = top + Math.Max(52, nameHeight + codeHeight + 8) + GuiKit.Gap;

            // What it is worth now, and the value to give it.
            var value = new GuiGroup(capi, c, 0, y, Width) { LabelWidth = 70 };
            ElementBounds nowRow = value.Row(24);
            // A value is said in words ("Now: 12 EMC"), a pin beside it when it was set by hand; only a list it is on has a symbol.
            Sym? symbol = null; double[] colour = GuiKit.Ink; string words, sentence = null;
            bool pinned = state.Pinned && !state.Free && !state.Blacklisted && state.Value > 0;
            if (state.Free) { symbol = Sym.Free; colour = GuiKit.Care; words = T("setvalue-isfree-word"); sentence = T("setvalue-nowfree"); }
            else if (state.Blacklisted) { symbol = Sym.No; colour = GuiKit.Bad; words = T("setvalue-isblacklisted-word"); sentence = T("setvalue-nowblacklisted"); }
            else if (state.Value > 0) words = Lang.Get("vintagee:setvalue-now", EmcFormat.Format(state.Value));
            else words = T("setvalue-none");
            double wordsLeft = nowRow.fixedX + (symbol != null ? 30 : 0);
            double wordsWidth = Math.Min(nowRow.fixedWidth - 60, GuiKit.Width(GuiKit.Text(), words) + 6);
            if (symbol != null) c.AddSymbol(symbol.Value, ElementBounds.Fixed(nowRow.fixedX, nowRow.fixedY, 22, 22), colour);
            c.AddStaticText(words, GuiKit.Text(), ElementBounds.Fixed(wordsLeft, nowRow.fixedY + 1, wordsWidth, 22))
             .AddHint(sentence, ElementBounds.Fixed(nowRow.fixedX, nowRow.fixedY, wordsLeft - nowRow.fixedX + wordsWidth, 24));
            if (pinned) c.AddSymbol(Sym.Pin, ElementBounds.Fixed(wordsLeft + wordsWidth + 4, nowRow.fixedY + 2, 18, 18), GuiKit.Care, "pin|" + T("setvalue-pinned-row"));
            ElementBounds input = value.Labelled(T("setvalue-label"));
            c.AddTextInput(input.WithFixedWidth(input.fixedWidth - 28), null, GuiKit.Text(), "value")
             .AddHelp(ElementBounds.Fixed(value.X + value.Width - GuiKit.Pad - 20, input.fixedY + 5, 20, 20), T("setvalue-hint"));
            y = value.End();

            // The three lists. Where a value file decides one, a lock at the row's end says so.
            var lists = new GuiGroup(capi, c, 0, y, Width);
            (string key, bool fromFiles)[] rows = { ("blacklist", false), ("gray", FromFiles("gray")), ("free", FromFiles("free")) };
            foreach (var (key, fromFiles) in rows)
            {
                double rowY = lists.Y;
                lists.Switch(T("setvalue-" + key + "-short"), T("setvalue-" + key) + (fromFiles ? "\n" + T("setvalue-fromfiles") : ""), _ => { }, key);
                if (fromFiles) c.AddSymbol(Sym.Lock, ElementBounds.Fixed(lists.X + lists.Width - GuiKit.Pad - 20, rowY + 5, 20, 20), GuiKit.Care, T("setvalue-fromfiles"));
            }
            y = lists.End();

            double buttonWidth = (Width - 2 * GuiKit.Gap) / 3;
            c.AddSmallButton(T("setvalue-save"), OnSave, ElementBounds.Fixed(0, y, buttonWidth, 30))
             .AddSmallButton(T("setvalue-unpin"), OnUnpin, ElementBounds.Fixed(buttonWidth + GuiKit.Gap, y, buttonWidth, 30))
             .AddSmallButton(T("setvalue-cancel"), () => TryClose(), ElementBounds.Fixed(2 * (buttonWidth + GuiKit.Gap), y, buttonWidth, 30));
            if (onExplain != null) c.AddSmallButton(T("setvalue-explain"), () => { onExplain(); TryClose(); return true; }, ElementBounds.Fixed(0, y + 30 + GuiKit.Gap, Width, 30));
            SingleComposer = c.EndChildElements().Compose();

            initialText = !state.Blacklisted && !state.Free && state.Value > 0 ? state.Value.ToString("0.####", CultureInfo.InvariantCulture) : "";
            SingleComposer.GetTextInput("value").SetValue(initialText);
            SingleComposer.GetSwitch("blacklist").SetValue(state.Blacklisted);
            SingleComposer.GetSwitch("gray").SetValue(state.Gray);
            SingleComposer.GetSwitch("free").SetValue(state.Free);
        }

        public override void OnGuiOpened()
        {
            base.OnGuiOpened();
            GuiElementTextInput input = SingleComposer?.GetTextInput("value");
            if (input != null) SingleComposer.FocusElement(input.TabIndex);
        }

        public override void OnKeyDown(KeyEvent args)
        {
            if (args.KeyCode == (int)GlKeys.Enter || args.KeyCode == (int)GlKeys.KeypadEnter)
            {
                OnSave();
                args.Handled = true;
                return;
            }
            base.OnKeyDown(args);
        }

        EmcItemEditPacket Edit() => new EmcItemEditPacket
        {
            Blacklist = SingleComposer.GetSwitch("blacklist").On,
            Gray = SingleComposer.GetSwitch("gray").On,
            Free = SingleComposer.GetSwitch("free").On
        };

        bool OnSave()
        {
            EmcItemEditPacket edit = Edit();
            string text = SingleComposer.GetTextInput("value").GetText()?.Trim() ?? "";
            // A value is only sent when it was changed, so ticking a box doesn't also pin the value it has now.
            if (text != initialText && text.Length > 0)
            {
                if (!TryParse(text, out double value))
                {
                    capi.TriggerIngameError(this, "badvalue", Lang.Get("vintagee:setvalue-bad"));
                    return true;
                }
                edit.SetValue = true;
                edit.Value = value;
            }
            onSave(edit);
            TryClose();
            return true;
        }

        bool OnUnpin()
        {
            EmcItemEditPacket edit = Edit();
            edit.Unpin = true;
            onSave(edit);
            TryClose();
            return true;
        }

        /// <summary>"1234", "1,234.5", "1e6", "12k", "3m"; never negative.</summary>
        public static bool TryParse(string text, out double value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;
            string t = text.Trim().Replace(",", "").Replace(" ", "").Replace("_", "");
            if (t.Length == 0) return false;
            double scale = 1;
            char last = char.ToLowerInvariant(t[t.Length - 1]);
            if (last == 'k' || last == 'm' || last == 'b')
            {
                scale = last == 'k' ? 1e3 : last == 'm' ? 1e6 : 1e9;
                t = t.Substring(0, t.Length - 1);
            }
            if (!double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out value)) return false;
            value *= scale;
            return value >= 0 && !double.IsNaN(value) && !double.IsInfinity(value);
        }

        public override void OnGuiClosed()
        {
            base.OnGuiClosed();
            iconInventory[0].Itemstack = null;
        }
    }
}
