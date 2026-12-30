using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Config;

namespace VintageE
{
    /// <summary>
    /// The Alchemical Book's window (1.29.3): the book's saved places with how far each is and what going there costs
    /// (Go and Delete links), a name box with Save here, and Back. Everything is done by the server
    /// (<see cref="AlchemicalBooks.OnRequest"/>); this only shows what it sends and asks for what's clicked.
    /// </summary>
    public class GuiDialogAlchemicalBook : GuiDialog
    {
        const double Width = 520;
        const double ListHeight = 300;

        static GuiDialogAlchemicalBook open;
        readonly VintageEModSystem mod;
        AlchemicalBookStatePacket state;
        string typed = "";

        public override string ToggleKeyCombinationCode => null;

        GuiDialogAlchemicalBook(ICoreClientAPI capi, VintageEModSystem mod) : base(capi)
        {
            this.mod = mod;
        }

        /// <summary>Right-click with a book: open the window and ask the server for its places.</summary>
        public static void Open(ICoreClientAPI capi)
        {
            var mod = VintageEModSystem.Of(capi);
            if (capi == null || mod == null) return;
            if (open == null || !open.IsOpened()) open = new GuiDialogAlchemicalBook(capi, mod);
            open.Compose();
            open.TryOpen();
            mod.SendAlchemicalBookRequest(new AlchemicalBookRequestPacket { Action = AlchemicalBookAction.Open });
        }

        /// <summary>What the server sent: the places, or a message (and maybe to close).</summary>
        public static void OnState(ICoreClientAPI capi, AlchemicalBookStatePacket packet)
        {
            if (packet == null) return;
            if (packet.Close)
            {
                open?.TryClose();
                if (!string.IsNullOrEmpty(packet.Message) && packet.Names == null) capi?.ShowChatMessage(packet.Message);
                return;
            }
            if (open == null || !open.IsOpened()) return;
            open.state = packet;
            open.Compose();
        }

        int Count => state?.Names?.Length ?? 0;

        ElementBounds cards;

        /// <summary>
        /// The new look (1.30.0): what you have behind its symbol, and each place as a card with how far it is, what it costs
        /// (red when you don't have it) and its two buttons. The sentences that stood here are the hints.
        /// </summary>
        void Compose()
        {
            ClearComposers();
            CairoFont detail = CairoFont.WhiteDetailText();
            ItemStack book = AlchemicalBooks.HeldBook(capi.World.Player)?.Itemstack;
            string title = book?.GetName() ?? Lang.Get("vintagee:item-alchemicalbook-basic");
            double top = GuiStyle.TitleBarHeight + 6;
            EntityPos me = capi.World.Player.Entity.Pos;
            decimal emc = state?.Emc ?? 0m;

            // What you have, what a block costs, whose places these are.
            string rate = state == null ? "" : state.PerBlock <= 0 ? Lang.Get("vintagee:abook-free") : Lang.Get("vintagee:abook-perblock", EmcFormat.Format(state.PerBlock));
            string owner = state == null ? "" : state.BoundTo != null ? Lang.Get("vintagee:abook-bound", state.BoundTo) : Lang.Get("vintagee:abook-own");
            double rateWidth = GuiKit.Width(GuiKit.Small(), rate) + 6;
            ElementBounds headBounds = ElementBounds.Fixed(0, top, Width, 34);
            ElementBounds emcBounds = ElementBounds.Fixed(38, top + 3, Width - 80 - rateWidth, 26);
            ElementBounds rateBounds = ElementBounds.Fixed(Width - 44 - rateWidth, top + 8, rateWidth, 20);
            double row = top + 34 + GuiKit.Gap;

            // A storm is the one thing wrong here: said in words, in a box of its own.
            bool storm = state?.Storm == true;
            string stormText = Lang.Get("vintagee:abook-err-storm");
            double stormHeight = storm ? Math.Max(24, GuiKit.Height(capi, GuiKit.Text(), stormText, Width - 48)) + 12 : 0;
            ElementBounds stormBounds = ElementBounds.Fixed(0, row, Width, stormHeight);
            if (storm) row += stormHeight + GuiKit.Gap;

            ElementBounds nameBounds = ElementBounds.Fixed(0, row + 4, Width - 140, 30);
            ElementBounds saveBounds = ElementBounds.Fixed(Width - 130, row + 4, 130, 30);
            row += 34 + GuiKit.GroupGap;

            double listWidth = Width - 24;
            ElementBounds listBounds = ElementBounds.Fixed(0, row, listWidth, ListHeight);
            ElementBounds clipBounds = listBounds.ForkBoundingParent();
            ElementBounds scrollbarBounds = ElementBounds.Fixed(listWidth + 4, row, 20, ListHeight);
            row += ListHeight + GuiKit.GroupGap;

            ElementBounds backBounds = ElementBounds.Fixed(0, row, 240, 30);
            ElementBounds closeBounds = ElementBounds.Fixed(Width - 100, row, 100, 30);
            row += 40;

            string message = state?.Message ?? "";
            CairoFont messageFont = state?.MessageIsError == true ? GuiKit.Small(GuiKit.Bad) : GuiKit.Small();
            ElementBounds messageBounds = ElementBounds.Fixed(0, row, Width, Math.Max(22, GuiKit.Height(capi, messageFont, message, Width) + 4));

            ElementBounds bgBounds = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
            bgBounds.BothSizing = ElementSizing.FitToChildren;
            bgBounds.WithChildren(headBounds, nameBounds, saveBounds, clipBounds, scrollbarBounds, backBounds, closeBounds, messageBounds);
            if (storm) bgBounds.WithChildren(stormBounds);
            ElementBounds dialogBounds = ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.CenterMiddle);

            string backText = Lang.Get("vintagee:abook-noback");
            if (state?.HasBack == true)
            {
                backText = state.BackDim != me.Dimension ? Lang.Get("vintagee:abook-err-dimension")
                    : Lang.Get("vintagee:abook-back", EmcFormat.Total(AlchemicalBooks.Cost(state.PerBlock, me.X, me.Y, me.Z, state.BackX, state.BackY, state.BackZ)));
            }

            GuiComposer c = capi.Gui
                .CreateCompo("vintagee-alchemicalbook", dialogBounds)
                .AddShadedDialogBG(bgBounds)
                .AddDialogTitleBar(title, () => TryClose())
                .BeginChildElements(bgBounds)
                    .AddPanel(headBounds)
                    .AddSymbol(Sym.Emc, ElementBounds.Fixed(8, top + 5, 24, 24), GuiKit.Head)
                    .AddDynamicText(EmcFormat.Total(emc), CairoFont.WhiteSmallishText(), emcBounds, "info")
                    .AddStaticText(rate, GuiKit.Small(), rateBounds)
                    .AddHint(Info(), ElementBounds.Fixed(0, top, Width - 40, 34))
                    .AddSymbol(state?.BoundTo != null ? Sym.Person : Sym.Known, ElementBounds.Fixed(Width - 32, top + 6, 22, 22), GuiKit.Dim, owner);
            if (storm)
            {
                c.AddPanel(stormBounds, GuiKit.Bad)
                 .AddSymbol(Sym.Storm, ElementBounds.Fixed(10, stormBounds.fixedY + (stormHeight - 22) / 2, 22, 22), GuiKit.Bad)
                 .AddStaticText(stormText, GuiKit.Text(), ElementBounds.Fixed(40, stormBounds.fixedY + 6, Width - 48, stormHeight - 12));
            }
            c.AddTextInput(nameBounds, t => typed = t ?? "", CairoFont.WhiteSmallText(), "name")
             .AddSmallButton(Lang.Get("vintagee:abook-save"), OnSave, saveBounds, EnumButtonStyle.Normal, "save");

            // The places, nearest first, each a card. They are in a box that moves when the list is scrolled.
            cards = ElementBounds.Fixed(0, 0, listWidth, 10);
            c.BeginClip(clipBounds).BeginChildElements(cards);
            double y = 0;
            string go = Lang.Get("vintagee:abook-go"), delete = Lang.Get("vintagee:abook-delete");
            double deleteWidth = GuiLayout.ButtonWidth(delete, 60), goWidth = GuiLayout.ButtonWidth(go, 46);
            double costLeft = listWidth - deleteWidth - goWidth - 26 - 118;
            double nameWidth = costLeft - 22;
            foreach (int i in Enumerable.Range(0, Count).OrderBy(i => Dist(me, i)))
            {
                string name = state.Names[i];
                bool otherDim = At(state.Dim, i) != me.Dimension;
                decimal cost = AlchemicalBooks.Cost(state.PerBlock, me.X, me.Y, me.Z, At(state.X, i), At(state.Y, i), At(state.Z, i));
                string blocks = ((int)Math.Round(Dist(me, i))).ToString("#,0");
                // What the row said, word for word: now the card's hint.
                string sentence = otherDim ? Lang.Get("vintagee:abook-row-otherdim", name) : Lang.Get("vintagee:abook-row", name, blocks, EmcFormat.Total(cost));
                bool tooDear = !otherDim && cost > emc;
                if (tooDear) sentence += "\n" + Lang.Get("vintagee:abook-err-emc", EmcFormat.Total(cost), EmcFormat.Total(emc));
                CairoFont nameFont = GuiKit.Text(otherDim ? GuiKit.Dim : GuiKit.Ink);
                double nameHeight = Math.Max(20, GuiKit.Height(capi, nameFont, name, nameWidth));
                double cardHeight = nameHeight + 30;
                double mid = y + (cardHeight - 28) / 2;
                ElementBounds In(ElementBounds bounds) { cards.WithChild(bounds); return bounds; }
                c.AddLivePanel(In(ElementBounds.Fixed(0, y, listWidth, cardHeight)));
                c.AddDynamicText(name, nameFont, In(ElementBounds.Fixed(GuiKit.Pad, y + 5, nameWidth, nameHeight)));
                c.AddDynamicText(otherDim ? Lang.Get("vintagee:abook-otherdim") : Lang.Get("vintagee:abook-blocks", blocks), GuiKit.Small(GuiKit.Faint), In(ElementBounds.Fixed(GuiKit.Pad, y + 6 + nameHeight, nameWidth, 18)));
                if (!otherDim)
                {
                    c.AddLiveSymbol(Sym.Emc, In(ElementBounds.Fixed(costLeft, mid + 5, 18, 18)), tooDear ? GuiKit.Bad : GuiKit.Head);
                    c.AddDynamicText(EmcFormat.ShortTotal(cost), GuiKit.Text(tooDear ? GuiKit.Bad : GuiKit.Ink), In(ElementBounds.Fixed(costLeft + 24, mid + 4, 94, 22)));
                }
                c.AddHint(sentence, In(ElementBounds.Fixed(0, y, costLeft + 118, cardHeight)));
                string target = name;
                if (!otherDim) c.AddSmallButton(go, () => { Ask(AlchemicalBookAction.Go, target); return true; }, In(ElementBounds.Fixed(listWidth - deleteWidth - goWidth - 16, mid, goWidth, 28)), EnumButtonStyle.Small);
                c.AddSmallButton(delete, () => { Ask(AlchemicalBookAction.Delete, target); return true; }, In(ElementBounds.Fixed(listWidth - deleteWidth - 8, mid, deleteWidth, 28)), EnumButtonStyle.Small);
                y += cardHeight + GuiKit.Gap;
            }
            if (Count == 0) c.AddDynamicText(Lang.Get("vintagee:abook-none"), GuiKit.Small(), ElementBounds.Fixed(4, 4, listWidth - 8, 40).WithParent(cards));
            cards.fixedHeight = Math.Max(ListHeight, y);
            c.EndChildElements().EndClip()
             .AddVerticalScrollbar(OnScroll, scrollbarBounds, "scrollbar")
             .AddSmallButton(backText, OnBack, backBounds, EnumButtonStyle.Normal, "back")
             .AddSmallButton(Lang.Get("vintagee:missing-close"), () => TryClose(), closeBounds)
             .AddDynamicText(message, messageFont, messageBounds, "message");
            SingleComposer = c.EndChildElements().Compose();

            GuiElementTextInput input = SingleComposer.GetTextInput("name");
            input?.SetPlaceHolderText(Lang.Get("vintagee:abook-name"));
            if (typed.Length > 0) input?.SetValue(typed, false);
            SingleComposer.GetScrollbar("scrollbar")?.SetHeights((float)ListHeight, (float)cards.fixedHeight);
        }

        string Info()
        {
            if (state == null) return "";
            string rate = state.PerBlock <= 0 ? Lang.Get("vintagee:abook-free") : Lang.Get("vintagee:abook-perblock", EmcFormat.Format(state.PerBlock));
            string storm = state.Storm ? "  " + Lang.Get("vintagee:abook-err-storm") : "";
            return Lang.Get("vintagee:abook-emc", EmcFormat.Total(state.Emc)) + "  ·  " + rate + storm;
        }

        static double At(double[] a, int i) => a != null && i < a.Length ? a[i] : 0;
        static int At(int[] a, int i) => a != null && i < a.Length ? a[i] : 0;

        double Dist(EntityPos me, int i)
        {
            double dx = At(state.X, i) - me.X, dy = At(state.Y, i) - me.Y, dz = At(state.Z, i) - me.Z;
            return Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        void Ask(AlchemicalBookAction action, string name)
        {
            mod.SendAlchemicalBookRequest(new AlchemicalBookRequestPacket { Action = action, Name = name });
        }

        bool OnSave()
        {
            Ask(AlchemicalBookAction.Save, typed);
            typed = "";
            return true;
        }

        bool OnBack()
        {
            if (state?.HasBack == true) Ask(AlchemicalBookAction.Back, null);
            return true;
        }

        void OnScroll(float value)
        {
            if (cards == null) return;
            cards.fixedY = -value;
            cards.CalcWorldBounds();
        }

        public override void OnGuiClosed()
        {
            base.OnGuiClosed();
            if (open == this) open = null;
        }
    }
}
