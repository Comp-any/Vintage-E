using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace VintageE
{
    /// <summary>
    /// How fast a balance changes: kept from what the balance was over the last <see cref="WindowSeconds"/> seconds,
    /// so a burn shows as a rate for that long and then goes back to nothing. Plain numbers in, so the server's self-test
    /// can check it (1.28.0).
    /// </summary>
    public sealed class EmcRate
    {
        public const double WindowSeconds = 10;
        readonly List<(double at, decimal emc)> samples = new List<(double, decimal)>();

        /// <summary>The balance at a moment (seconds, any clock that only goes forward).</summary>
        public void Add(double at, decimal emc)
        {
            if (double.IsNaN(at) || double.IsInfinity(at)) return;
            if (samples.Count > 0 && at < samples[samples.Count - 1].at) samples.Clear(); // the clock went back (a new world): start again
            samples.Add((at, emc));
            // Keep one sample from before the window as the starting point.
            while (samples.Count > 2 && samples[1].at <= at - WindowSeconds) samples.RemoveAt(0);
        }

        public void Clear() => samples.Clear();

        /// <summary>EMC a second over the window: 0 until a second has passed, or while nothing changed.</summary>
        public double PerSecond
        {
            get
            {
                if (samples.Count < 2) return 0;
                var first = samples[0];
                var last = samples[samples.Count - 1];
                double span = last.at - first.at;
                if (span < 1) return 0;
                return (double)EmcAmount.Add(last.emc, -first.emc) / span;
            }
        }

        /// <summary>The balance as the display shows it: in full up to a trillion, the short form past that.</summary>
        public static string BalanceText(decimal emc) => emc < 1_000_000_000_000m ? EmcFormat.Total(emc) : EmcFormat.ShortTotal(emc);

        /// <summary>"+12.5 EMC/s" or "-300 EMC/s"; null when it would show as 0.</summary>
        public static string RateText(double perSecond)
        {
            if (double.IsNaN(perSecond) || double.IsInfinity(perSecond)) return null;
            double size = Math.Abs(perSecond);
            string shown = size < 1_000_000 ? EmcFormat.Format(size) : EmcFormat.Short(size);
            if (shown == "0") return null;
            return Lang.Get("vintagee:emchud-rate", (perSecond > 0 ? "+" : "-") + shown);
        }
    }

    /// <summary>
    /// Your EMC on screen, with how much it changed a second (Project Expansion's EMC Display, 1.28.0). On, place and
    /// offset are this computer's settings (<see cref="VintageEClientConfig.EmcHud"/>, in the <c>.vintagee</c> window).
    /// Hidden while you have no EMC and it isn't changing, so it stays out of the way of anyone not using EMC. The
    /// balance is the one the server sends this game; nothing is asked of the server for it.
    /// </summary>
    public class HudEmcDisplay : HudElement
    {
        const double TextWidth = 260;
        readonly VintageEModSystem mod;
        readonly EmcRate rate = new EmcRate();
        long listener;
        string shownBalance, shownRate, shownLayout;

        public override string ToggleKeyCombinationCode => null;
        public override bool Focusable => false;
        public override bool ShouldReceiveMouseEvents() => false;
        public override bool ShouldReceiveKeyboardEvents() => false;
        public override double DrawOrder => 0.05;

        public HudEmcDisplay(ICoreClientAPI capi, VintageEModSystem mod) : base(capi)
        {
            this.mod = mod;
            listener = capi.Event.RegisterGameTickListener(Guard.Tick(capi.Logger, "the EMC display", () => Update()), 250);
        }

        /// <summary>Opens, closes or redraws it to match the balance and the settings.</summary>
        public void Update(bool force = false)
        {
            VintageEClientConfig cfg = mod.ClientConfig;
            IPlayer player = capi.World?.Player;
            if (cfg == null || !cfg.EmcHud || player == null || !PlayerEmc.ClientHasEmc)
            {
                Hide();
                rate.Clear();
                return;
            }
            decimal emc = PlayerEmc.GetEmc(player);
            rate.Add(capi.World.ElapsedMilliseconds / 1000.0, emc);
            string rateText = EmcRate.RateText(rate.PerSecond);
            if (emc <= 0 && rateText == null) { Hide(); return; }

            // The new look (1.30.0): the EMC symbol and the number; under it what comes in or goes out a second, behind an
            // arrow, green when it rises and red when it falls.
            string balanceText = EmcRate.BalanceText(emc);
            double perSecond = rateText == null ? 0 : rate.PerSecond;
            string layout = cfg.EmcHudPosition + "|" + cfg.EmcHudOffsetX + "|" + cfg.EmcHudOffsetY;
            bool composed = force || layout != shownLayout || SingleComposer == null;
            shownPerSecond = perSecond;
            if (composed) Compose(cfg, balanceText, rateText ?? "");
            else if (balanceText != shownBalance || (rateText ?? "") != shownRate)
            {
                if (balanceText != shownBalance) SingleComposer.GetDynamicText("balance")?.SetNewText(balanceText);
                SingleComposer.GetDynamicText("rateup")?.SetNewText(perSecond > 0 ? rateText ?? "" : "");
                SingleComposer.GetDynamicText("ratedown")?.SetNewText(perSecond < 0 ? rateText ?? "" : "");
            }
            if (composed || balanceText != shownBalance || (rateText ?? "") != shownRate)
            {
                shownBalance = balanceText;
                shownRate = rateText ?? "";
                SingleComposer?.GetCustomDraw("symbols")?.Redraw();
            }
            shownLayout = layout;
            if (!IsOpened()) TryOpen();
        }

        void Hide()
        {
            if (IsOpened()) TryClose();
            shownBalance = shownRate = null;
        }

        const double SymbolRoom = 24;
        double shownPerSecond;
        EnumTextOrientation side;

        static readonly double[] Stroke = { 0, 0, 0, 0.8 };
        CairoFont Big() => CairoFont.WhiteSmallText().WithOrientation(side).WithStroke(Stroke, 2);
        CairoFont Small(double[] colour) => CairoFont.WhiteDetailText().WithColor(colour).WithOrientation(side).WithStroke(Stroke, 2);

        void Compose(VintageEClientConfig cfg, string balanceText, string rateText)
        {
            // Text lines up with the side of the screen it sits on.
            string pos = cfg.EmcHudPosition;
            side = pos.EndsWith("Left", StringComparison.Ordinal) ? EnumTextOrientation.Left
                : pos.EndsWith("Right", StringComparison.Ordinal) ? EnumTextOrientation.Right : EnumTextOrientation.Center;

            ElementBounds symbols = ElementBounds.Fixed(0, 0, SymbolRoom + TextWidth, 42);
            ElementBounds balanceBounds = ElementBounds.Fixed(SymbolRoom, 0, TextWidth, 22);
            ElementBounds rateBounds = ElementBounds.Fixed(SymbolRoom, 22, TextWidth, 18);

            ElementBounds bgBounds = ElementBounds.Fill.WithFixedPadding(4);
            bgBounds.BothSizing = ElementSizing.FitToChildren;
            bgBounds.WithChildren(symbols, balanceBounds, rateBounds);
            ElementBounds dialogBounds = ElementStdBounds.AutosizedMainDialog
                .WithAlignment(cfg.EmcHudArea)
                .WithFixedAlignmentOffset(cfg.EmcHudOffsetX, cfg.EmcHudOffsetY);

            SingleComposer?.Dispose();
            SingleComposer = capi.Gui
                .CreateCompo("vintagee-emchud", dialogBounds)
                .BeginChildElements(bgBounds)
                    .AddDynamicCustomDraw(symbols, DrawSymbols, "symbols")
                    .AddDynamicText(balanceText, Big(), balanceBounds, "balance")
                    .AddDynamicText(shownPerSecond > 0 ? rateText : "", Small(GuiKit.Good), rateBounds, "rateup")
                    .AddDynamicText(shownPerSecond < 0 ? rateText : "", Small(GuiKit.Bad), rateBounds.FlatCopy(), "ratedown")
                .EndChildElements()
                .Compose();
        }

        /// <summary>The symbols stand right in front of their words, wherever the words' side of the screen puts them.</summary>
        void DrawSymbols(Cairo.Context ctx, Cairo.ImageSurface surface, ElementBounds b)
        {
            double Left(CairoFont font, string text)
            {
                double width = GuiKit.Width(font, text);
                double start = side == EnumTextOrientation.Left ? 0 : side == EnumTextOrientation.Right ? TextWidth - width : (TextWidth - width) / 2;
                return GuiElement.scaled(Math.Max(0, start));
            }
            void Shadowed(Sym symbol, double x, double y, double size, double[] colour)
            {
                double d = GuiElement.scaled(1.2);
                GuiKit.DrawSymbol(ctx, symbol, x + d, y + d, size, Stroke);
                GuiKit.DrawSymbol(ctx, symbol, x, y, size, colour);
            }
            if (!string.IsNullOrEmpty(shownBalance)) Shadowed(Sym.Emc, Left(Big(), shownBalance), GuiElement.scaled(1), GuiElement.scaled(20), GuiKit.Head);
            if (!string.IsNullOrEmpty(shownRate) && shownPerSecond != 0)
                Shadowed(shownPerSecond > 0 ? Sym.Up : Sym.Down, Left(Small(GuiKit.Ink), shownRate) + GuiElement.scaled(4), GuiElement.scaled(23), GuiElement.scaled(15), shownPerSecond > 0 ? GuiKit.Good : GuiKit.Bad);
        }

        public override void Dispose()
        {
            if (listener != 0) capi.Event.UnregisterGameTickListener(listener);
            listener = 0;
            base.Dispose();
        }
    }
}
