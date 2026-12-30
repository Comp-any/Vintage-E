using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace VintageE
{
    /// <summary>
    /// Window opened by /emc recipe: hand-written recipes for things the mapper can't see being made (a modded boat
    /// built in stages, a multiblock, a ritual). Put the result in the first slot and what it takes in the others by
    /// clicking them with an item held on the mouse; the recipe line underneath can also be edited by hand (wildcards
    /// such as game:plank-* work there). The server checks each recipe, saves it to the CustomRecipes setting and remaps.
    /// </summary>
    public class GuiDialogEmcRecipe : GuiDialog
    {
        const double Width = 560;
        const int IngredientSlots = 12;

        readonly Action<string, string> onAdd;   // (line, line it replaces or null)
        readonly Action<string> onRemove;
        readonly DisplayInventory outputInv;
        readonly DisplayInventory ingredientInv;

        EmcRecipeListPacket packet;
        int selectedSlot = -1;        // 0 = output, 1.. = ingredient slot + 1
        int pickedRecipe;
        string editing;               // the saved line being changed, or null for a new one
        bool composing;

        public override string ToggleKeyCombinationCode => null;

        public GuiDialogEmcRecipe(ICoreClientAPI capi, EmcRecipeListPacket packet, Action<string, string> onAdd, Action<string> onRemove) : base(capi)
        {
            this.packet = packet;
            this.onAdd = onAdd;
            this.onRemove = onRemove;
            string id = Guid.NewGuid().ToString("N");
            outputInv = new DisplayInventory(capi, "recipe-out-" + id, 1);
            ingredientInv = new DisplayInventory(capi, "recipe-in-" + id, IngredientSlots);
            Compose();
        }

        /// <summary>New list from the server (after an add or remove): keeps the slots unless the recipe went in.</summary>
        public void Update(EmcRecipeListPacket newPacket)
        {
            packet = newPacket;
            string line = LineText();
            if (adding && !newPacket.Error)
            {
                editing = null;
                ClearSlots();
                line = "";
            }
            adding = false;
            pickedRecipe = Math.Min(pickedRecipe, Math.Max(0, (packet.Lines?.Length ?? 0) - 1));
            Compose();
            SetLine(line);
        }

        /// <summary>An add (or save) is on its way to the server.</summary>
        bool adding;

        string LineText() => SingleComposer?.GetTextInput("line")?.GetText() ?? "";

        void SetLine(string text)
        {
            GuiElementTextInput input = SingleComposer?.GetTextInput("line");
            if (input == null) return;
            composing = true;
            input.SetValue(text ?? "");
            composing = false;
        }

        /// <summary>
        /// The new look (1.30.0): two groups, "a new recipe" and "on this server". The paragraph and the label that stood here
        /// are the hints of two help marks; what a saved recipe's result is worth stands behind the EMC symbol, and only a
        /// recipe that isn't used says why in words.
        /// </summary>
        void Compose()
        {
            CairoFont small = CairoFont.WhiteSmallText();
            string T(string key) => Lang.Get("vintagee:" + key);
            double slot = GuiElementPassiveItemSlot.unscaledSlotSize + GuiElementItemSlotGridBase.unscaledSlotPadding;

            // (A narrower edge than usual, 12 for 20: with it the window fits a screen of 1280 by 720 at GUI scale 1.5.)
            ElementBounds bgBounds = ElementBounds.Fill.WithFixedPadding(12);
            bgBounds.BothSizing = ElementSizing.FitToChildren;
            ElementBounds dialogBounds = ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.CenterMiddle);

            string[] lines = packet.Lines ?? Array.Empty<string>();
            string[] pickValues = lines.Length == 0 ? new[] { "" } : lines.Select((_, i) => i.ToString(CultureInfo.InvariantCulture)).ToArray();
            string[] pickNames = lines.Length == 0 ? new[] { T("recipe-none") }
                : lines.Select((l, i) => (string.IsNullOrEmpty(packet.Problems?.ElementAtOrDefault(i)) ? "" : "(!) ") + l).ToArray();

            composing = true;
            SingleComposer?.Dispose();
            GuiComposer c = capi.Gui
                .CreateCompo("vintagee-recipe", dialogBounds)
                .AddShadedDialogBG(bgBounds)
                .AddDialogTitleBar(T("recipe-title"), () => TryClose())
                .BeginChildElements(bgBounds);

            // A new recipe (or the one being changed).
            var make = new GuiGroup(capi, c, 0, GuiStyle.TitleBarHeight + 6, Width, T(editing == null ? "recipe-new" : "recipe-changing"), T("recipe-intro"));
            double x = make.Left, y = make.Y;
            c.AddStaticText(T("recipe-makes"), GuiKit.Small(), ElementBounds.Fixed(x, y, 90, 20))
             .AddStaticText(T("recipe-from"), GuiKit.Small(), ElementBounds.Fixed(x + 100, y, 200, 20));
            y += 22;
            c.AddItemSlotGrid(outputInv, p => OnSlotClick(p, true), 1, ElementStdBounds.SlotGrid(EnumDialogArea.None, x, y, 1, 1), "output")
             .AddStaticText("=", CairoFont.WhiteMediumText(), ElementBounds.Fixed(x + 62, y + 12, 30, 24))
             .AddItemSlotGrid(ingredientInv, p => OnSlotClick(p, false), 6, ElementStdBounds.SlotGrid(EnumDialogArea.None, x + 100, y, 6, 2), "ingredients");
            // Beside the slots: the picked slot, how many, and taking it out.
            double sideX = x + 100 + 6 * slot + 12, sideWidth = make.Inner - (100 + 6 * slot + 12);
            c.AddDynamicText(SelectedText(), GuiKit.Small(), ElementBounds.Fixed(sideX, y, sideWidth, 38), "selected")
             .AddStaticText(T("recipe-amount"), GuiKit.Small(), ElementBounds.Fixed(sideX, y + 46, 60, 20))
             .AddTextInput(ElementBounds.Fixed(sideX + 62, y + 40, sideWidth - 62, 30), OnAmountChanged, small, "amount")
             .AddSmallButton(T("recipe-takeout"), OnTakeOut, ElementBounds.Fixed(sideX, y + 2 * slot - 32, sideWidth, 30));
            make.Y = y + 2 * slot + GuiKit.Gap;
            // The recipe as a line of text, which can be edited too: the label that said so is the help mark's hint.
            ElementBounds line = make.Row(30);
            c.AddTextInput(line.WithFixedWidth(line.fixedWidth - 28), null, small, "line")
             .AddHelp(ElementBounds.Fixed(make.X + make.Width - GuiKit.Pad - 20, line.fixedY + 5, 20, 20), T("recipe-line"));
            ElementBounds buttons = make.Row(30);
            c.AddSmallButton(T(editing == null ? "recipe-add" : "recipe-save"), OnAdd, ElementBounds.Fixed(buttons.fixedX, buttons.fixedY, 200, 30))
             .AddSmallButton(T("recipe-clear"), OnClear, ElementBounds.Fixed(buttons.fixedX + 200 + GuiKit.Gap, buttons.fixedY, 120, 30));
            double next = make.End();

            // The recipes this server has: how many behind a symbol, and how many more the value files bring.
            var saved = new GuiGroup(capi, c, 0, next, Width, T("recipe-server"));
            double countX = saved.Left + GuiKit.Width(GuiKit.Title(), T("recipe-server")) + GuiKit.GroupGap;
            if (lines.Length > 0) countX += c.AddCount(Sym.Known, GuiKit.Dim, lines.Length.ToString(), Lang.Get("vintagee:recipe-saved", lines.Length), countX, next + GuiKit.Pad);
            if (packet.FromFiles > 0) c.AddCount(Sym.File, GuiKit.Dim, "+" + packet.FromFiles, Lang.Get("vintagee:recipe-fromfiles", packet.FromFiles), countX, next + GuiKit.Pad);
            c.AddDropDown(pickValues, pickNames, Math.Min(pickedRecipe, pickValues.Length - 1), OnPickRecipe, saved.Row(30), "pick");
            ElementBounds info = saved.Row(30);
            double editWidth = GuiLayout.ButtonWidth(T("recipe-edit"), 90), removeWidth = GuiLayout.ButtonWidth(T("recipe-remove"), 90);
            double infoWidth = info.fixedWidth - editWidth - removeWidth - 2 * GuiKit.Gap - 28;
            c.AddDynamicCustomDraw(ElementBounds.Fixed(info.fixedX, info.fixedY + 4, 22, 22), DrawPickedSymbol, "pickedsymbol")
             .AddDynamicText("", GuiKit.Small(GuiKit.Ink), ElementBounds.Fixed(info.fixedX + 28, info.fixedY + 6, infoWidth, 30), "pickedinfo")
             .AddAutoSizeHoverText("", CairoFont.WhiteDetailText(), 380, ElementBounds.Fixed(info.fixedX, info.fixedY, 28 + infoWidth, 30), "pickedtip")
             .AddSmallButton(T("recipe-edit"), OnEdit, ElementBounds.Fixed(info.fixedX + info.fixedWidth - removeWidth - GuiKit.Gap - editWidth, info.fixedY, editWidth, 30))
             .AddSmallButton(T("recipe-remove"), OnRemove, ElementBounds.Fixed(info.fixedX + info.fixedWidth - removeWidth, info.fixedY, removeWidth, 30));
            next = saved.End();

            string message = packet.Message ?? "";
            CairoFont messageFont = GuiKit.Small(packet.Error ? GuiKit.Bad : GuiKit.Dim);
            double messageHeight = Math.Max(30, GuiKit.Height(capi, messageFont, message, Width - 130));
            c.AddDynamicText(message, messageFont, ElementBounds.Fixed(0, next - 4, Width - 130, messageHeight), "message")
             .AddSmallButton(T("missing-close"), () => TryClose(), ElementBounds.Fixed(Width - 120, next - 4, 120, 30));
            SingleComposer = c.EndChildElements().Compose();
            ShowPicked();
            composing = false;
            ShowSelection();
        }

        string PickedInfo()
        {
            string[] lines = packet.Lines ?? Array.Empty<string>();
            if (pickedRecipe < 0 || pickedRecipe >= lines.Length) return "";
            string problem = packet.Problems?.ElementAtOrDefault(pickedRecipe);
            if (!string.IsNullOrEmpty(problem)) return Lang.Get("vintagee:recipe-problem", problem);
            string value = packet.Values?.ElementAtOrDefault(pickedRecipe);
            return string.IsNullOrEmpty(value) ? Lang.Get("vintagee:recipe-outnovalue") : Lang.Get("vintagee:recipe-outvalue", value);
        }

        ItemSlot SlotOf(int selected) => selected == 0 ? outputInv[0] : selected > 0 ? ingredientInv[selected - 1] : null;

        string SelectedText()
        {
            ItemStack s = SlotOf(selectedSlot)?.Itemstack;
            return s == null ? Lang.Get("vintagee:recipe-noselection") : Lang.Get("vintagee:recipe-selected", s.GetName());
        }

        void ShowSelection()
        {
            if (SingleComposer == null) return;
            ItemStack s = SlotOf(selectedSlot)?.Itemstack;
            if (s == null) selectedSlot = -1;
            SingleComposer.GetDynamicText("selected")?.SetNewText(SelectedText());
            GuiElementItemSlotGrid outGrid = SingleComposer.GetSlotGrid("output");
            GuiElementItemSlotGrid inGrid = SingleComposer.GetSlotGrid("ingredients");
            if (outGrid != null) outGrid.highlightSlotId = selectedSlot == 0 ? 0 : -1;
            if (inGrid != null) inGrid.highlightSlotId = selectedSlot > 0 ? selectedSlot - 1 : -1;
            composing = true;
            SingleComposer.GetTextInput("amount")?.SetValue(s == null ? "" : s.StackSize.ToString(CultureInfo.InvariantCulture));
            composing = false;
        }

        /// <summary>
        /// Holding an item: puts a copy of it (as many as are held) in the slot, nothing is taken from you. Right click
        /// adds one more of the held item. Empty hand: picks the slot, to change its amount or take it out.
        /// </summary>
        void OnSlotClick(object p, bool output)
        {
            if (!(p is DisplaySlotClick click) || click.Button == EnumMouseButton.Wheel) return;
            int index = output ? 0 : click.SlotId + 1;
            ItemSlot slot = SlotOf(index);
            if (slot == null) return;
            ItemStack held = capi.World.Player?.InventoryManager?.MouseItemSlot?.Itemstack;
            if (held != null)
            {
                if (click.Button == EnumMouseButton.Right && slot.Itemstack != null && slot.Itemstack.Equals(capi.World, held, GlobalConstants.IgnoredStackAttributes))
                {
                    slot.Itemstack.StackSize++;
                }
                else
                {
                    ItemStack copy = held.Clone();
                    copy.StackSize = click.Button == EnumMouseButton.Right ? 1 : Math.Max(1, held.StackSize);
                    slot.Itemstack = copy;
                }
                slot.MarkDirty();
                selectedSlot = index;
                RebuildLine();
            }
            else selectedSlot = slot.Itemstack == null ? -1 : index;
            ShowSelection();
        }

        void OnAmountChanged(string text)
        {
            if (composing) return;
            ItemSlot slot = SlotOf(selectedSlot);
            if (slot?.Itemstack == null) return;
            if (!int.TryParse(text?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) || n < 1) return;
            slot.Itemstack.StackSize = Math.Min(n, 1000000);
            slot.MarkDirty();
            RebuildLine();
        }

        bool OnTakeOut()
        {
            ItemSlot slot = SlotOf(selectedSlot);
            if (slot?.Itemstack == null) return true;
            slot.Itemstack = null;
            slot.MarkDirty();
            selectedSlot = -1;
            RebuildLine();
            ShowSelection();
            return true;
        }

        static string CodeOf(ItemStack s) => (s.Class == EnumItemClass.Block ? "block:" : "item:") + s.Collectible.Code;

        static string Term(ItemStack s) => (s.StackSize == 1 ? "" : s.StackSize.ToString(CultureInfo.InvariantCulture) + " ") + CodeOf(s);

        /// <summary>Writes the slots out as a recipe line (the same ingredient in two slots is added up).</summary>
        void RebuildLine()
        {
            ItemStack output = outputInv[0].Itemstack;
            var amounts = new List<(string code, int n)>();
            for (int i = 0; i < IngredientSlots; i++)
            {
                ItemStack s = ingredientInv[i].Itemstack;
                if (s == null) continue;
                string code = CodeOf(s);
                int at = amounts.FindIndex(a => a.code == code);
                if (at >= 0) amounts[at] = (code, amounts[at].n + s.StackSize);
                else amounts.Add((code, s.StackSize));
            }
            string left = output == null ? "?" : Term(output);
            string right = amounts.Count == 0 ? "?" : string.Join(" + ", amounts.Select(a => (a.n == 1 ? "" : a.n + " ") + a.code));
            SetLine(left + " = " + right);
        }

        bool OnAdd()
        {
            string line = LineText().Trim();
            if (line.Length == 0 || line.Contains("?"))
            {
                ShowMessage(Lang.Get("vintagee:recipe-incomplete"), true);
                return true;
            }
            if (CustomRecipe.Parse(line, out string error) == null)
            {
                ShowMessage(Lang.Get("vintagee:recipe-bad", error), true);
                return true;
            }
            ShowMessage(Lang.Get("vintagee:recipe-working"), false);
            adding = true;
            onAdd(line, editing);
            return true;
        }

        bool OnClear()
        {
            editing = null;
            ClearSlots();
            Recompose(() => SetLine(""));
            return true;
        }

        void ClearSlots()
        {
            outputInv[0].Itemstack = null;
            for (int i = 0; i < IngredientSlots; i++) ingredientInv[i].Itemstack = null;
            selectedSlot = -1;
        }

        void OnPickRecipe(string code, bool selected)
        {
            if (int.TryParse(code, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i)) pickedRecipe = i;
            ShowPicked();
        }

        /// <summary>
        /// The picked recipe's state: its result's worth behind the EMC symbol, or a warning sign and why it isn't used.
        /// The sentence is the hint either way.
        /// </summary>
        void ShowPicked()
        {
            string[] lines = packet.Lines ?? Array.Empty<string>();
            string sentence = PickedInfo(), shown = sentence;
            pickedState = 0;
            if (pickedRecipe >= 0 && pickedRecipe < lines.Length)
            {
                string value = packet.Values?.ElementAtOrDefault(pickedRecipe);
                if (!string.IsNullOrEmpty(packet.Problems?.ElementAtOrDefault(pickedRecipe))) pickedState = 3;
                else if (string.IsNullOrEmpty(value)) pickedState = 2;
                else { pickedState = 1; shown = value; }
            }
            SingleComposer.GetDynamicText("pickedinfo")?.SetNewText(shown);
            SingleComposer.GetHoverText("pickedtip")?.SetNewText(sentence);
            SingleComposer.GetCustomDraw("pickedsymbol")?.Redraw();
        }

        /// <summary>0 nothing picked, 1 worth something, 2 no value yet, 3 not used.</summary>
        int pickedState;

        void DrawPickedSymbol(Cairo.Context ctx, Cairo.ImageSurface surface, ElementBounds b)
        {
            if (pickedState == 0) return;
            GuiKit.DrawSymbol(ctx, pickedState == 1 ? Sym.Emc : Sym.Warn, 0, 0, b.OuterWidth, pickedState == 1 ? GuiKit.Head : pickedState == 2 ? GuiKit.Care : GuiKit.Bad);
        }

        string PickedLine()
        {
            string[] lines = packet.Lines ?? Array.Empty<string>();
            return pickedRecipe >= 0 && pickedRecipe < lines.Length ? lines[pickedRecipe] : null;
        }

        /// <summary>Loads a saved recipe into the slots (where its codes are plain blocks/items) and the line, to change it.</summary>
        bool OnEdit()
        {
            string line = PickedLine();
            if (line == null) return true;
            CustomRecipe r = CustomRecipe.Parse(line, out _);
            ClearSlots();
            if (r != null)
            {
                outputInv[0].Itemstack = StackOf(r.Output, r.OutputQuantity);
                int slot = 0;
                foreach (var (code, qty) in r.Ingredients)
                {
                    if (slot >= IngredientSlots) break;
                    ItemStack s = StackOf(code, qty);
                    if (s != null) ingredientInv[slot++].Itemstack = s;
                }
            }
            editing = line;
            packet.Message = Lang.Get("vintagee:recipe-editing");
            packet.Error = false;
            Recompose(() => SetLine(line));
            return true;
        }

        ItemStack StackOf(string code, double qty)
        {
            if (code == null || code.Contains('*') || code.StartsWith("@")) return null;
            CollectibleObject c;
            if (code.StartsWith("item:")) c = capi.World.GetItem(new AssetLocation(code.Substring(5)));
            else if (code.StartsWith("block:")) c = capi.World.GetBlock(new AssetLocation(code.Substring(6)));
            else c = (CollectibleObject)capi.World.GetItem(new AssetLocation(code)) ?? capi.World.GetBlock(new AssetLocation(code));
            if (c == null || c.Id == 0 && c is Block) return null;
            int n = Math.Max(1, (int)Math.Round(qty));
            return new ItemStack(c, n);
        }

        bool OnRemove()
        {
            string line = PickedLine();
            if (line == null) return true;
            ShowMessage(Lang.Get("vintagee:recipe-working"), false);
            adding = false;
            onRemove(line);
            return true;
        }

        void ShowMessage(string text, bool error)
        {
            packet.Message = text;
            packet.Error = error;
            string line = LineText();
            Recompose(() => SetLine(line));
        }

        /// <summary>Rebuilds the window a frame later (these run from clicks on elements the rebuild tears down), then runs <paramref name="then"/>.</summary>
        void Recompose(Action then = null)
        {
            capi.Event.EnqueueMainThreadTask(() =>
            {
                if (!IsOpened()) return;
                Compose();
                then?.Invoke();
            }, "vintagee-recipe-recompose");
        }

        public override void OnGuiClosed()
        {
            base.OnGuiClosed();
            ClearSlots();
        }
    }
}
