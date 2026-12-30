using System;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace VintageE
{
    public class GuiDialogCondenser : GuiDialogBlockEntity
    {
        const int Cols = 10;
        readonly BEEnergyCondenser be;
        long tickListener;

        public GuiDialogCondenser(string title, InventoryBase inventory, BlockPos pos, ICoreClientAPI capi, BEEnergyCondenser be)
            : base(title, inventory, pos, capi)
        {
            this.be = be;
            if (IsDuplicate) return;
            Compose();
        }

        void Compose()
        {
            double slot = GuiElementPassiveItemSlot.unscaledSlotSize + GuiElementItemSlotGridBase.unscaledSlotPadding;
            int storage = Inventory.Count - 1;
            int rows = (storage + Cols - 1) / Cols;
            double width = Cols * slot;
            double top = GuiStyle.TitleBarHeight + 4;

            // The new look (1.30.0): beside the target a bar for how far the next one is, the EMC in it and what comes in, each
            // behind its symbol. The sentences that stood here are the hints.
            double right = slot + 12, rightWidth = width - right;
            ElementBounds targetBounds = ElementStdBounds.SlotGrid(EnumDialogArea.None, 0, top, 1, 1);
            ElementBounds barBounds = ElementBounds.Fixed(right, top + 2, rightWidth, 22);
            ElementBounds barText = ElementBounds.Fixed(right, top + 4, rightWidth, 20);
            ElementBounds emcSymbol = ElementBounds.Fixed(right, top + 30, 18, 18);
            ElementBounds infoBounds = ElementBounds.Fixed(right + 24, top + 29, rightWidth - 190, 20);
            ElementBounds rateSymbol = ElementBounds.Fixed(width - 160, top + 31, 16, 16);
            ElementBounds rateBounds = ElementBounds.Fixed(width - 140, top + 29, 140, 20);
            ElementBounds storageBounds = ElementStdBounds.SlotGrid(EnumDialogArea.None, 0, top + slot + 14, Cols, rows);

            ElementBounds bgBounds = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
            bgBounds.BothSizing = ElementSizing.FitToChildren;
            bgBounds.WithChildren(targetBounds, barBounds, infoBounds, rateBounds, storageBounds);

            ElementBounds dialogBounds = ElementStdBounds.AutosizedMainDialog
                .WithAlignment(EnumDialogArea.RightMiddle)
                .WithFixedAlignmentOffset(-GuiStyle.DialogToScreenPadding, 0);

            ClearComposers();
            shown = null;
            SingleComposer = capi.Gui
                .CreateCompo("vintagee-condenser" + BlockEntityPosition, dialogBounds)
                .AddShadedDialogBG(bgBounds)
                .AddDialogTitleBar(DialogTitle, () => TryClose())
                .BeginChildElements(bgBounds)
                    .AddItemSlotGrid(Inventory, DoSendPacket, 1, new[] { BEEnergyCondenser.TargetSlot }, targetBounds, "target")
                    .AddDynamicCustomDraw(barBounds, (ctx, surface, b) => GuiKit.DrawBar(ctx, 0, 0, b.OuterWidth, b.OuterHeight, shownPart, GuiKit.ByPart(shownPart)), "bar")
                    .AddDynamicText("", CairoFont.WhiteDetailText().WithOrientation(EnumTextOrientation.Center).WithColor(GuiKit.Ink), barText, "bartext")
                    .AddAutoSizeHoverText("", CairoFont.WhiteDetailText(), 360, barBounds.FlatCopy(), "bartip")
                    .AddSymbol(Sym.Emc, emcSymbol, GuiKit.Head)
                    .AddDynamicText("", GuiKit.Small(GuiKit.Ink), infoBounds, "info")
                    .AddDynamicCustomDraw(rateSymbol, (ctx, surface, b) => { if (shownIncoming > 0) GuiKit.DrawSymbol(ctx, Sym.Up, 0, 0, b.OuterWidth, GuiKit.Good); }, "ratesymbol")
                    .AddDynamicText("", GuiKit.Small(GuiKit.Good), rateBounds, "rate")
                    .AddAutoSizeHoverText("", CairoFont.WhiteDetailText(), 360, ElementBounds.Fixed(right, top + 28, rightWidth, 22), "infotip")
                    .AddItemSlotGrid(Inventory, DoSendPacket, Cols, Enumerable.Range(1, storage).ToArray(), storageBounds, "storage")
                .EndChildElements()
                .Compose();
            UpdateInfo();
        }

        public override void OnGuiOpened()
        {
            base.OnGuiOpened();
            tickListener = capi.Event.RegisterGameTickListener(Guard.Tick(capi.Logger, "the condenser window", UpdateInfo), 250);
        }

        public override void OnGuiClosed()
        {
            base.OnGuiClosed();
            if (tickListener != 0) capi.Event.UnregisterGameTickListener(tickListener);
            tickListener = 0;
        }

        public void UpdateInfo()
        {
            if (SingleComposer == null || be == null) return;
            double target = be.TargetValue;
            // What stood here as a sentence, and is the hint now.
            string sentence = target > 0
                ? Lang.Get("vintagee:condenser-progress", EmcFormat.Total(be.Stored), EmcFormat.Format(target), (int)Math.Min(100, (double)be.Stored / target * 100))
                : Lang.Get("vintagee:condenser-notarget", EmcFormat.Total(be.Stored));
            string incoming = be.IncomingPerSecond > 0 ? Lang.Get("vintagee:condenser-incoming", EmcFormat.Format(be.IncomingPerSecond)) : "";
            double part = target > 0 ? Math.Min(1, (double)be.Stored / target) : 0;
            // On the bar: how far, in a word. Without a target the bar is empty and says what to do.
            string onBar = target > 0 ? (int)(part * 100) + "%" : Lang.Get("vintagee:condenser-notarget-short");
            string amount = target > 0 ? Lang.Get("vintagee:condenser-amount", EmcFormat.Total(be.Stored), EmcFormat.Format(target)) : EmcFormat.Total(be.Stored);
            string rate = be.IncomingPerSecond > 0 ? Lang.Get("vintagee:condenser-rate", EmcFormat.Format(be.IncomingPerSecond)) : "";
            string all = onBar + "|" + amount + "|" + rate;
            if (all == shown) return;
            shown = all;
            shownPart = part;
            shownIncoming = be.IncomingPerSecond;
            SingleComposer.GetDynamicText("bartext")?.SetNewText(onBar);
            SingleComposer.GetDynamicText("info")?.SetNewText(amount);
            SingleComposer.GetDynamicText("rate")?.SetNewText(rate);
            SingleComposer.GetHoverText("bartip")?.SetNewText(Lang.Get("vintagee:condenser-targetlabel") + "\n" + sentence);
            SingleComposer.GetHoverText("infotip")?.SetNewText(sentence + (incoming.Length > 0 ? "\n" + incoming : ""));
            SingleComposer.GetCustomDraw("bar")?.Redraw();
            SingleComposer.GetCustomDraw("ratesymbol")?.Redraw();
        }

        double shownPart, shownIncoming;
        string shown;
    }
}
