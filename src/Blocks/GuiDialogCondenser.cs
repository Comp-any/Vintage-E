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
            // What comes in stands at the right edge, its arrow right before it however long the number is.
            const double RateWidth = 190;
            ElementBounds infoBounds = ElementBounds.Fixed(right, top + 29, rightWidth - RateWidth - 22, 20);
            ElementBounds rateBounds = ElementBounds.Fixed(width - RateWidth - 22, top + 29, RateWidth + 22, 20);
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
                    .AddDynamicCustomDraw(barBounds, (ctx, surface, b) => GuiKit.DrawBar(ctx, 0, 0, b.OuterWidth, b.OuterHeight, shownPart, shownPart >= 0.999 ? GuiKit.Good : GuiKit.Head), "bar")
                    .AddDynamicText("", CairoFont.WhiteDetailText().WithOrientation(EnumTextOrientation.Center).WithColor(GuiKit.Ink), barText, "bartext")
                    .AddDynamicText("", GuiKit.Small(GuiKit.Ink), infoBounds, "info")
                    .AddDynamicCustomDraw(rateBounds, (ctx, surface, b) =>
                    {
                        if (shownIncoming <= 0) return;
                        // The words are drawn here too, two points in: in a text box at the right the last letter loses a point.
                        CairoFont font = GuiKit.Small(GuiKit.Good);
                        font.SetupContext(ctx);
                        double words = ctx.TextExtents(shownRate ?? "").XAdvance, x = Math.Max(0, b.OuterWidth - words - GuiElement.scaled(2));
                        GuiKit.DrawSymbol(ctx, Sym.Up, Math.Max(0, x - GuiElement.scaled(20)), GuiElement.scaled(2), GuiElement.scaled(15), GuiKit.Good);
                        font.SetupContext(ctx);
                        capi.Gui.Text.DrawTextLine(ctx, font, shownRate ?? "", x, 0);
                    }, "rate")
                    // Hints say only what the window doesn't: what the slot is for, and a very big amount with every digit.
                    .AddHint(Lang.Get("vintagee:condenser-target-rows"), barBounds)
                    .AddHint(() => shownWhole, infoBounds)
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
            double part = target > 0 ? Math.Min(1, (double)be.Stored / target) : 0;
            // On the bar: how far, in a word. Without a target the bar is empty and says what to do.
            string onBar = target > 0 ? (int)(part * 100) + "%" : Lang.Get("vintagee:condenser-notarget-short");
            // (Above a trillion the amount is written short, as on the screen display: the hint has every digit.)
string amount = target > 0 ? Lang.Get("vintagee:condenser-amount", EmcRate.BalanceText(be.Stored), EmcFormat.Format(target)) : Lang.Get("vintagee:condenser-amount-only", EmcRate.BalanceText(be.Stored));
            // Written short? Then the hint has every digit.
            shownWhole = EmcRate.BalanceText(be.Stored) == EmcFormat.Total(be.Stored) ? null : Lang.Get("vintagee:condenser-amount-only", EmcFormat.Total(be.Stored));
            string rate = be.IncomingPerSecond > 0 ? Lang.Get("vintagee:condenser-rate", EmcFormat.Format(be.IncomingPerSecond)) : "";
            string all = onBar + "|" + amount + "|" + rate;
            if (all == shown) return;
            shown = all;
            shownPart = part;
            shownIncoming = be.IncomingPerSecond;
            shownRate = rate;
            SingleComposer.GetDynamicText("bartext")?.SetNewText(onBar);
            SingleComposer.GetDynamicText("info")?.SetNewText(amount);
            SingleComposer.GetCustomDraw("bar")?.Redraw();
            SingleComposer.GetCustomDraw("rate")?.Redraw();
        }

        double shownPart, shownIncoming;
        string shown, shownRate, shownWhole;
    }
}
