using System;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace VintageE
{
    /// <summary>The symbols the windows draw. Shapes, never characters: a font without a character shows an empty box.</summary>
    public enum Sym { Emc, Known, Help, Warn, Ok, No, Off, Dot, Ring, Magnet, Pick, Go, Bin, Pin, Person, Clock, Storm, Plus, File, Free, Gray, Lock, Up, Down }

    /// <summary>
    /// What Vintage-E's windows are put together from since the new look (1.30.0): panels, bars, drawn symbols, and hints that
    /// hold the words. The rule: show it, and keep the sentence for the hint. Colours mean one thing everywhere: green good,
    /// amber take care, red wrong, and never by colour alone.
    /// </summary>
    public static class GuiKit
    {
        public static readonly double[] Good = { 0.52, 0.74, 0.38, 1 };
        public static readonly double[] Care = { 0.92, 0.68, 0.26, 1 };
        public static readonly double[] Bad = { 0.88, 0.40, 0.34, 1 };
        public static readonly double[] Dim = { 0.74, 0.71, 0.66, 1 };
        public static readonly double[] Faint = { 0.58, 0.56, 0.52, 1 };
        public static readonly double[] Head = { 0.90, 0.76, 0.46, 1 };
        public static readonly double[] Ink = { 0.94, 0.91, 0.85, 1 };
        public static readonly double[] Link = { 0.62, 0.82, 1, 1 };

        /// <summary>The gaps every window uses: inside a group, between groups, and a panel's own edge.</summary>
        public const double Gap = 6, GroupGap = 14, Pad = 10;

        static double Scale => RuntimeEnv.GUIScale <= 0 ? 1 : RuntimeEnv.GUIScale;

        public static CairoFont Text(double[] colour = null) => CairoFont.WhiteSmallText().WithColor(colour ?? Ink);
        public static CairoFont Small(double[] colour = null) => CairoFont.WhiteDetailText().WithColor(colour ?? Dim);
        public static CairoFont Title() => CairoFont.WhiteSmallishText().WithColor(Head);

        public static double Width(CairoFont font, string text) => font.GetTextExtents(text ?? "").Width / Scale;

        /// <summary>The height a text needs in this width, measured: a guessed height is a gap with a short text and an overlap with a long one.</summary>
        public static double Height(ICoreClientAPI capi, CairoFont font, string text, double width) =>
            string.IsNullOrEmpty(text) ? 0 : capi.Gui.Text.GetMultilineTextHeight(font, text, GuiElement.scaled(width)) / Scale;

        /// <summary>
        /// Room round a text that stands right against the edge of its box (a number at the right, say): without it the game
        /// shaves the last point off the last letter. The words stay where they were.
        /// </summary>
        public static ElementBounds Roomy(this ElementBounds b)
        {
            b.fixedX -= 2;
            return b.WithFixedPadding(2, 0);
        }

        /// <summary>
        /// How high a list can be so that its window still fits the screen: its full height on a big screen, less on a small one
        /// or with a big GUI scale. <paramref name="rest"/> is what the window has besides the list.
        /// </summary>
        public static double FitList(ICoreClientAPI capi, double full, double rest, double least = 110)
        {
            double screen = capi.Render.FrameHeight / Scale;
            return screen <= 0 ? full : Math.Max(least, Math.Min(full, screen - rest));
        }

        // ---------------------------------------------------------------- shapes

        internal static void Round(Context ctx, double x, double y, double w, double h, double r)
        {
            r = Math.Min(r, Math.Min(w, h) / 2);
            ctx.NewPath();
            ctx.Arc(x + w - r, y + r, r, -Math.PI / 2, 0);
            ctx.Arc(x + w - r, y + h - r, r, 0, Math.PI / 2);
            ctx.Arc(x + r, y + h - r, r, Math.PI / 2, Math.PI);
            ctx.Arc(x + r, y + r, r, Math.PI, Math.PI * 1.5);
            ctx.ClosePath();
        }

        /// <summary>A group's box: a little darker than the window, a thin edge, round corners.</summary>
        public static void DrawPanel(Context ctx, ElementBounds b, double[] edge = null) => DrawPanel(ctx, b.drawX, b.drawY, b.OuterWidth, b.OuterHeight, edge);

        public static void DrawPanel(Context ctx, double x, double y, double w, double h, double[] edge = null)
        {
            double r = GuiElement.scaled(5);
            Round(ctx, x + 0.5, y + 0.5, w - 1, h - 1, r);
            ctx.SetSourceRGBA(0, 0, 0, 0.22);
            ctx.FillPreserve();
            double[] e = edge ?? new[] { 1, 1, 1, 0.10 };
            ctx.SetSourceRGBA(e[0], e[1], e[2], edge == null ? e[3] : 0.55);
            ctx.LineWidth = GuiElement.scaled(1);
            ctx.Stroke();
        }

        /// <summary>A bar: how much of the whole, in the colour that says how good that is. About 70% strong, so white words on it can be read.</summary>
        public static void DrawBar(Context ctx, ElementBounds b, double part, double[] colour) => DrawBar(ctx, b.drawX, b.drawY, b.OuterWidth, b.OuterHeight, part, colour);

        /// <summary>
        /// The same at a place given in pixels. A drawing that changes while the window stands (AddDynamicCustomDraw) has a
        /// surface of its own: it draws at 0, 0 with the bounds' size, not at the bounds' place in the window.
        /// </summary>
        public static void DrawBar(Context ctx, double x, double y, double w, double h, double part, double[] colour)
        {
            part = double.IsNaN(part) ? 0 : Math.Max(0, Math.Min(1, part));
            double r = GuiElement.scaled(4);
            Round(ctx, x, y, w, h, r);
            ctx.SetSourceRGBA(0, 0, 0, 0.45);
            ctx.Fill();
            if (part > 0)
            {
                ctx.Save();
                Round(ctx, x, y, w, h, r);
                ctx.Clip();
                ctx.SetSourceRGBA(colour[0], colour[1], colour[2], 0.70);
                ctx.Rectangle(x, y, Math.Max(GuiElement.scaled(3), w * part), h);
                ctx.Fill();
                ctx.Restore();
            }
            Round(ctx, x + 0.5, y + 0.5, w - 1, h - 1, r);
            ctx.SetSourceRGBA(1, 1, 1, 0.14);
            ctx.LineWidth = GuiElement.scaled(1);
            ctx.Stroke();
        }

        /// <summary>A symbol on its square of 24 by 24, scaled to the size asked for. <paramref name="framed"/>: in a box of its colour, for "this is how it stands".</summary>
        public static void DrawSymbol(Context ctx, Sym symbol, double x, double y, double size, double[] c, bool framed = false)
        {
            ctx.Save();
            ctx.Translate(x, y);
            ctx.Scale(size / 24, size / 24);
            // "In a frame" is a solid tile in the colour with the symbol dark on it. Never an outlined square: that looks just
            // like the empty box a font shows for a sign it doesn't have.
            double[] dark = { 0.11, 0.10, 0.08, 0.92 };
            if (framed)
            {
                Round(ctx, 0.5, 0.5, 23, 23, 5);
                ctx.SetSourceRGBA(c[0], c[1], c[2], 0.82);
                ctx.Fill();
                ctx.Translate(4, 4);
                ctx.Scale(16.0 / 24, 16.0 / 24);
                c = dark;
            }
            void Ink() => ctx.SetSourceRGBA(c[0], c[1], c[2], c[3]);
            void Dark() => ctx.SetSourceRGBA(dark[0], dark[1], dark[2], framed ? 0 : dark[3]);
            Ink();
            ctx.LineWidth = framed ? 2.8 : 2.2;
            ctx.LineCap = LineCap.Round;
            ctx.LineJoin = LineJoin.Round;
            ctx.NewPath();
            void Line(params double[] p) { ctx.MoveTo(p[0], p[1]); for (int i = 2; i < p.Length; i += 2) ctx.LineTo(p[i], p[i + 1]); }
            void Circle(double cx, double cy, double r) { ctx.NewSubPath(); ctx.Arc(cx, cy, r, 0, Math.PI * 2); }
            switch (symbol)
            {
                case Sym.Emc: // a four-pointed star in a ring: energy
                    Circle(12, 12, 9.5); ctx.Stroke();
                    ctx.MoveTo(12, 4.5); ctx.CurveTo(12.6, 9.5, 14.5, 11.4, 19.5, 12); ctx.CurveTo(14.5, 12.6, 12.6, 14.5, 12, 19.5);
                    ctx.CurveTo(11.4, 14.5, 9.5, 12.6, 4.5, 12); ctx.CurveTo(9.5, 11.4, 11.4, 9.5, 12, 4.5); ctx.Fill();
                    break;
                case Sym.Known: // an open book
                    Line(12, 7, 12, 20); ctx.Stroke();
                    ctx.MoveTo(12, 7); ctx.CurveTo(9, 4.5, 5, 4.5, 3, 5.5); ctx.LineTo(3, 18.5); ctx.CurveTo(5, 17.5, 9, 17.5, 12, 20);
                    ctx.CurveTo(15, 17.5, 19, 17.5, 21, 18.5); ctx.LineTo(21, 5.5); ctx.CurveTo(19, 4.5, 15, 4.5, 12, 7); ctx.Stroke();
                    break;
                case Sym.Help:
                    Circle(12, 12, 9.5); ctx.Stroke();
                    ctx.NewSubPath(); ctx.Arc(12, 9.6, 3.2, Math.PI, Math.PI * 2.35); ctx.LineTo(12, 14.2); ctx.Stroke();
                    Circle(12, 17.6, 1.3); ctx.Fill();
                    break;
                case Sym.Warn:
                    Line(12, 3.5, 21.5, 20, 2.5, 20); ctx.ClosePath(); ctx.Stroke();
                    Line(12, 9.5, 12, 14.5); ctx.Stroke();
                    Circle(12, 17.3, 1.2); ctx.Fill();
                    break;
                case Sym.Ok: Line(4.5, 12.5, 10, 18, 19.5, 6.5); ctx.Stroke(); break;
                case Sym.No: Line(6, 6, 18, 18); Line(18, 6, 6, 18); ctx.Stroke(); break;
                case Sym.Off: Circle(12, 12, 8.5); Line(6, 18, 18, 6); ctx.Stroke(); break;
                case Sym.Dot: Circle(12, 12, 6); ctx.Fill(); break;
                case Sym.Ring: Circle(12, 12, 6.5); ctx.Stroke(); break;
                case Sym.Magnet:
                    ctx.MoveTo(5, 4); ctx.LineTo(5, 12); ctx.ArcNegative(12, 12, 7, Math.PI, 0); ctx.LineTo(19, 4); ctx.Stroke(); // a horseshoe, open to the top
                    Line(2.8, 7.5, 7.2, 7.5); Line(16.8, 7.5, 21.2, 7.5); ctx.Stroke();
                    break;
                case Sym.Pick:
                    ctx.MoveTo(3.5, 10.5); ctx.CurveTo(8, 3.5, 16, 3.5, 20.5, 10.5); ctx.Stroke();
                    Line(12, 6, 12, 21); ctx.Stroke();
                    break;
                case Sym.Go: Line(4, 12, 19, 12); Line(13, 6, 19.5, 12, 13, 18); ctx.Stroke(); break;
                case Sym.Bin: // solid, with dark lines on it
                    Line(4.5, 7, 19.5, 7); Line(9.5, 7, 9.5, 4.5, 14.5, 4.5, 14.5, 7); ctx.Stroke();
                    Line(6.5, 8.5, 7.5, 20.5, 16.5, 20.5, 17.5, 8.5); ctx.ClosePath(); ctx.Fill();
                    Dark(); Line(10.2, 11.5, 10.5, 17.5); Line(13.8, 11.5, 13.5, 17.5); ctx.Stroke(); Ink();
                    break;
                case Sym.Pin:
                    Line(8, 4, 16, 4); Line(9.5, 4, 9, 11, 6, 14, 18, 14, 15, 11, 14.5, 4); ctx.Stroke();
                    Line(12, 14, 12, 21); ctx.Stroke();
                    break;
                case Sym.Person:
                    Circle(12, 8, 3.8); ctx.Stroke();
                    ctx.NewSubPath(); ctx.Arc(12, 21, 7.5, Math.PI * 1.08, Math.PI * 1.92); ctx.Stroke();
                    break;
                case Sym.Clock: Circle(12, 12, 9); Line(12, 7, 12, 12, 15.5, 14.5); ctx.Stroke(); break;
                case Sym.Storm: Line(14, 3, 6.5, 13.5, 11.5, 13.5, 9.5, 21, 17.5, 10, 12.5, 10); ctx.ClosePath(); ctx.Fill(); break;
                case Sym.Plus: Line(12, 5, 12, 19); Line(5, 12, 19, 12); ctx.Stroke(); break;
                case Sym.File: // a solid page with a cut corner and dark lines of writing
                    Line(5.5, 3, 14, 3, 19, 8, 19, 21, 5.5, 21); ctx.ClosePath(); ctx.Fill();
                    Dark(); Line(8.5, 10, 15.5, 10); Line(8.5, 13.5, 15.5, 13.5); Line(8.5, 17, 13, 17); ctx.Stroke(); Ink();
                    break;
                case Sym.Free: Circle(12, 12, 9); ctx.Stroke(); Line(8, 12, 16, 12); ctx.Stroke(); break; // costs nothing
                case Sym.Gray: Circle(12, 12, 8.5); ctx.Stroke(); ctx.NewSubPath(); ctx.Arc(12, 12, 8.5, Math.PI / 2, Math.PI * 1.5); ctx.Fill(); break; // half: between the lists
                case Sym.Lock: // a solid body with its shackle, and a dark keyhole
                    ctx.NewSubPath(); ctx.Arc(12, 10.5, 4.4, Math.PI, 0); ctx.Stroke();
                    Round(ctx, 5, 10.5, 14, 10.5, 2.2); ctx.Fill();
                    Dark(); Circle(12, 15, 1.5); ctx.Fill(); Line(12, 15, 12, 18); ctx.Stroke(); Ink();
                    break;
                case Sym.Up: Line(5, 15, 12, 8, 19, 15); ctx.Stroke(); break;
                case Sym.Down: Line(5, 9, 12, 16, 19, 9); ctx.Stroke(); break;
            }
            ctx.Restore();
        }

        // ---------------------------------------------------------------- in a window

        /// <summary>
        /// What a symbol or a few words stand for, shown when the mouse is on them: a card of a few short rows (see
        /// <see cref="HintCard"/>), one row a line, "ok|On: shows at once". Never the paragraph that stood in the window, and
        /// nothing that stands in the window already.
        /// </summary>
        public static GuiComposer AddHint(this GuiComposer c, string text, ElementBounds over, int width = 0)
        {
            if (string.IsNullOrEmpty(text)) return c;
            HintCard.Add(c, c.Api, over.FlatCopy(), () => text);
            return c;
        }

        /// <summary>The same for a hint that changes while the window is open: it is asked for while it shows.</summary>
        public static GuiComposer AddHint(this GuiComposer c, Func<string> text, ElementBounds over)
        {
            HintCard.Add(c, c.Api, over.FlatCopy(), text);
            return c;
        }

        public static GuiComposer AddPanel(this GuiComposer c, ElementBounds bounds, double[] edge = null) =>
            c.AddStaticCustomDraw(bounds, (ctx, surface, b) => DrawPanel(ctx, b, edge));

        /// <summary>A symbol, with its hint. Its bounds are a square.</summary>
        public static GuiComposer AddSymbol(this GuiComposer c, Sym symbol, ElementBounds bounds, double[] colour, string hint = null, bool framed = false)
        {
            c.AddStaticCustomDraw(bounds, (ctx, surface, b) => DrawSymbol(ctx, symbol, b.drawX, b.drawY, Math.Min(b.InnerWidth, b.InnerHeight), colour, framed));
            return c.AddHint(hint, bounds);
        }

        /// <summary>
        /// A panel and a symbol for a list that scrolls. What is drawn "static" is baked into the window's background and stays
        /// where it is when the list moves; these are drawn each frame at their bounds, so they move with it.
        /// </summary>
        public static GuiComposer AddLivePanel(this GuiComposer c, ElementBounds bounds, double[] edge = null) =>
            c.AddDynamicCustomDraw(bounds, (ctx, surface, b) => DrawPanel(ctx, 0, 0, b.OuterWidth, b.OuterHeight, edge));

        public static GuiComposer AddLiveSymbol(this GuiComposer c, Sym symbol, ElementBounds bounds, double[] colour, string hint = null, bool framed = false)
        {
            c.AddDynamicCustomDraw(bounds, (ctx, surface, b) => DrawSymbol(ctx, symbol, 0, 0, Math.Min(b.OuterWidth, b.OuterHeight), colour, framed));
            return c.AddHint(hint, bounds);
        }

        /// <summary>
        /// A count: its symbol and the number, with the words as the hint. Gives how much room it took, so the next one can
        /// follow it. (Leave out a count of nothing: "0 disabled" tells nobody anything.)
        /// </summary>
        public static double AddCount(this GuiComposer c, Sym symbol, double[] colour, string number, string hint, double x, double y, double[] ink = null)
        {
            CairoFont font = Text(ink);
            double width = Math.Ceiling(Width(font, number)) + 4;
            c.AddSymbol(symbol, ElementBounds.Fixed(x, y, 22, 22), colour);
            c.AddStaticText(number, font, ElementBounds.Fixed(x + 28, y + 1, width, 22));
            c.AddHint(hint, ElementBounds.Fixed(x, y - 2, 28 + width, 26));
            return 28 + width + GroupGap;
        }

        /// <summary>
        /// The question mark for "how does this window work", in the title bar left of the menu: it takes no room in the window
        /// and is in the same place in every one. <paramref name="inner"/> is how wide the window is inside its edge.
        /// </summary>
        public static GuiComposer AddTitleHelp(this GuiComposer c, double inner, string rows, double edge = -1)
        {
            if (edge < 0) edge = GuiStyle.ElementToDialogPadding;
            return c.AddSymbol(Sym.Help, ElementBounds.Fixed(inner + edge - 86, 6 - edge, 19, 19), Ink, rows);
        }

        /// <summary>A question mark in a ring: the explanation that used to stand in the window is its hint.</summary>
        public static GuiComposer AddHelp(this GuiComposer c, ElementBounds bounds, string text, int width = 420) =>
            c.AddStaticCustomDraw(bounds, (ctx, surface, b) => DrawSymbol(ctx, Sym.Help, b.drawX, b.drawY, Math.Min(b.InnerWidth, b.InnerHeight), Dim)).AddHint(text, bounds, width);

        /// <summary>A bar that doesn't change while the window stands, with its words on it and the whole story as its hint.</summary>
        public static GuiComposer AddBar(this GuiComposer c, ElementBounds bounds, double part, double[] colour, string words, string hint)
        {
            c.AddStaticCustomDraw(bounds, (ctx, surface, b) => DrawBar(ctx, b, part, colour));
            if (!string.IsNullOrEmpty(words))
                c.AddStaticText(words, CairoFont.WhiteDetailText().WithOrientation(EnumTextOrientation.Center).WithColor(Ink), bounds.FlatCopy().WithFixedOffset(0, Math.Max(0, (bounds.fixedHeight - 18) / 2)));
            return c.AddHint(hint, bounds);
        }

        /// <summary>The colour for "how much of what is wanted is there": red, amber, green.</summary>
        public static double[] ByPart(double part) => part >= 0.999 ? Good : part >= 0.34 ? Care : Bad;
    }

    /// <summary>
    /// A group of a window: a panel filled from the top down with a heading and rows. Every group is made with it, so the gaps,
    /// the edges and the place of a label are the same in every window. Add the rows, then call <see cref="End"/>.
    /// </summary>
    public sealed class GuiGroup
    {
        public readonly GuiComposer C;
        readonly ICoreClientAPI capi;
        readonly ElementBounds panel;
        public readonly double X, Top, Width;
        /// <summary>Where the next row starts.</summary>
        public double Y;
        /// <summary>How wide the labels in front of the controls are.</summary>
        public double LabelWidth = 120;

        public GuiGroup(ICoreClientAPI capi, GuiComposer c, double x, double top, double width, string title = null, string help = null, double[] edge = null)
        {
            this.capi = capi; C = c; X = x; Top = top; Width = width;
            panel = ElementBounds.Fixed(x, top, width, 10);
            c.AddPanel(panel, edge);
            Y = top + GuiKit.Pad - 2;
            if (title == null) return;
            // (A heading can need two lines in a wide font: what follows starts under it, however high it is.)
            double titleWidth = Inner - (help != null ? 28 : 0);
            double titleHeight = Math.Max(24, GuiKit.Height(capi, GuiKit.Title(), title, titleWidth));
            c.AddStaticText(title, GuiKit.Title(), ElementBounds.Fixed(Left, Y, titleWidth, titleHeight));
            if (help != null) c.AddHelp(ElementBounds.Fixed(x + width - GuiKit.Pad - 20, Y + 2, 20, 20), help);
            Y += titleHeight + 6;
        }

        public double Left => X + GuiKit.Pad;
        public double Inner => Width - 2 * GuiKit.Pad;

        /// <summary>A switch with a few words. The sentence it stood for is the hint of the words, or of a help mark at the row's end.</summary>
        public GuiGroup Switch(string label, string sentence, Action<bool> onToggle, string key, double indent = 0, bool mark = false)
        {
            double width = Inner - indent - 40 - (mark ? 26 : 0);
            double tall = Math.Max(20, GuiKit.Height(capi, GuiKit.Text(), label, width));
            double row = Math.Max(30, tall + 6);
            C.AddSwitch(onToggle, ElementBounds.Fixed(Left + indent, Y, 30, 30), key);
            C.AddStaticText(label, GuiKit.Text(), ElementBounds.Fixed(Left + indent + 40, Y + 5, width, tall));
            if (mark) C.AddHelp(ElementBounds.Fixed(X + Width - GuiKit.Pad - 20, Y + 5, 20, 20), sentence);
            else if (!string.IsNullOrEmpty(sentence) && sentence != label) C.AddHint(sentence, ElementBounds.Fixed(Left + indent + 40, Y, width, row));
            Y += row + GuiKit.Gap;
            return this;
        }

        /// <summary>A label in front of a control: gives the place of the control (to the label's right, to the row's end).</summary>
        public ElementBounds Labelled(string label, string hint = null, double height = 30)
        {
            C.AddStaticText(label, GuiKit.Text(), ElementBounds.Fixed(Left, Y + 5, LabelWidth - 6, 22));
            if (!string.IsNullOrEmpty(hint)) C.AddHint(hint, ElementBounds.Fixed(Left, Y, LabelWidth - 6, height));
            ElementBounds control = ElementBounds.Fixed(Left + LabelWidth, Y, Inner - LabelWidth, height);
            Y += height + GuiKit.Gap;
            return control;
        }

        /// <summary>A row of its own: gives its place, as wide as the group's inside.</summary>
        public ElementBounds Row(double height)
        {
            ElementBounds row = ElementBounds.Fixed(Left, Y, Inner, height);
            Y += height + GuiKit.Gap;
            return row;
        }

        /// <summary>Closes the group: the panel gets its height. Gives where the next group may start.</summary>
        public double End()
        {
            panel.fixedHeight = Y - GuiKit.Gap + GuiKit.Pad - Top;
            return Top + panel.fixedHeight + GuiKit.GroupGap;
        }
    }

    /// <summary>
    /// A list of cards that scrolls. Everything on a card has to be a thing that is drawn each frame (AddDynamicText,
    /// AddLivePanel, AddLiveSymbol, buttons, hints): what is drawn "static" is baked into the window's background and stays
    /// where it is when the list moves. Make it, add the cards with <see cref="At"/> and <see cref="Next"/>, call
    /// <see cref="End"/>, and after Compose() call <see cref="Composed"/>.
    /// </summary>
    public sealed class GuiCards
    {
        readonly GuiComposer c;
        readonly ElementBounds box;
        readonly double x, y, height;
        readonly string scrollKey;
        public readonly double Width;
        /// <summary>The top of the card that is being added, inside the list.</summary>
        public double Y;

        public GuiCards(GuiComposer c, double x, double y, double width, double height, string scrollKey)
        {
            this.c = c; this.x = x; this.y = y; this.height = height; this.scrollKey = scrollKey; Width = width;
            ElementBounds clip = ElementBounds.Fixed(x, y, width, height);
            box = ElementBounds.Fixed(0, 0, width, 10);
            c.BeginClip(clip).BeginChildElements(box);
        }

        /// <summary>A place on the card being added.</summary>
        public ElementBounds At(double left, double top, double width, double height) => ElementBounds.Fixed(left, Y + top, width, height);

        /// <summary>The card's own panel, as wide as the list.</summary>
        public GuiCards Panel(double cardHeight, double[] edge = null)
        {
            c.AddLivePanel(At(0, 0, Width, cardHeight), edge);
            return this;
        }

        public void Next(double cardHeight) => Y += cardHeight + GuiKit.Gap;

        readonly System.Collections.Generic.List<(string text, ElementBounds over, int width)> hints = new System.Collections.Generic.List<(string, ElementBounds, int)>();

        /// <summary>A hint for a place on the card being added. Hints are put in last: what is added after a hint is drawn over it.</summary>
        public GuiCards Hint(string text, ElementBounds over, int width = 380)
        {
            if (!string.IsNullOrEmpty(text)) hints.Add((text, over, width));
            return this;
        }

        public void End()
        {
            foreach (var (text, over, width) in hints) c.AddHint(text, over, width);
            box.fixedHeight = Math.Max(height, Y);
            c.EndChildElements().EndClip()
             .AddVerticalScrollbar(value => { box.fixedY = -value; box.CalcWorldBounds(); }, ElementBounds.Fixed(x + Width + 4, y, 20, height), scrollKey);
        }

        /// <summary>After Compose(): tells the scrollbar how long the list is.</summary>
        public void Composed(GuiComposer composed) => composed.GetScrollbar(scrollKey)?.SetHeights((float)height, (float)box.fixedHeight);
    }

    /// <summary>
    /// A drawn symbol in running text (a list of links, say). It takes the room of a letter of the font it stands in, so a
    /// list can mark a row without a character the player's font may not have.
    /// </summary>
    public class SymbolComponent : RichTextComponentBase
    {
        readonly Sym symbol;
        readonly double[] colour;
        readonly bool framed;
        readonly double size;
        /// <summary>Moves the symbol down (unscaled pixels), to stand level with the words beside it.</summary>
        public double OffY;

        public SymbolComponent(ICoreClientAPI capi, Sym symbol, double[] colour, CairoFont font, bool framed = false, double grow = 1.1) : base(capi)
        {
            this.symbol = symbol; this.colour = colour; this.framed = framed;
            size = GuiElement.scaled(font.UnscaledFontsize * grow);
            PaddingRight = 5;
            BoundsPerLine = new[] { new LineRectangled(0, 0, size + GuiElement.scaled(PaddingRight), size) };
        }

        public override void ComposeElements(Context ctx, ImageSurface surface) =>
            GuiKit.DrawSymbol(ctx, symbol, BoundsPerLine[0].X, BoundsPerLine[0].Y + GuiElement.scaled(OffY), size, colour, framed);

        public override EnumCalcBoundsResult CalcBounds(TextFlowPath[] flowPath, double currentLineHeight, double offsetX, double lineY, out double nextOffsetX)
        {
            TextFlowPath section = GetCurrentFlowPathSection(flowPath, lineY);
            offsetX += GuiElement.scaled(PaddingLeft);
            bool wrap = offsetX + BoundsPerLine[0].Width > section.X2;
            BoundsPerLine[0].X = wrap ? 0 : offsetX;
            BoundsPerLine[0].Y = lineY + (wrap ? currentLineHeight : 0);
            nextOffsetX = (wrap ? 0 : offsetX) + BoundsPerLine[0].Width;
            return wrap ? EnumCalcBoundsResult.Nextline : EnumCalcBoundsResult.Continue;
        }
    }
}
