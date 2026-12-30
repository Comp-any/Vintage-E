using System;
using System.Globalization;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace VintageE
{
    /// <summary>
    /// Window opened by the <c>.vintagee</c> command: this computer's Vintage-E settings (<see cref="VintageEClientConfig"/>).
    /// Every change shows at once and is saved straight away.
    /// </summary>
    public class GuiDialogClientSettings : GuiDialog
    {
        const double Width = 398;
        /// <summary>The EMC settings (1.28.0) sit in a second column, so the window doesn't grow taller than small screens.</summary>
        const double Column2 = Width + 14;
        static readonly (string name, string hex)[] Colors =
        {
            ("sky", "#66CCFF"), ("gold", "#FFCC33"), ("green", "#66FF88"), ("purple", "#CC88FF"),
            ("red", "#FF5555"), ("white", "#FFFFFF"), ("custom", null)
        };

        readonly VintageEModSystem mod;
        bool composing;

        public override string ToggleKeyCombinationCode => null;

        public GuiDialogClientSettings(ICoreClientAPI capi, VintageEModSystem mod) : base(capi)
        {
            this.mod = mod;
            Compose();
        }

        VintageEClientConfig Cfg => mod.ClientConfig;

        /// <summary>
        /// The new look (1.30.0): three groups, each on its panel, with a few words by every switch. The sentences that stood
        /// here are the hints of those words and of the help marks.
        /// </summary>
        void Compose()
        {
            CairoFont label = GuiKit.Text();
            string T(string key) => Lang.Get("vintagee:" + key);

            string[] posNames = VintageEClientConfig.Positions.Select(p => T("clientcfg-pos-" + p.ToLowerInvariant())).ToArray();
            int posIndex = Math.Max(0, Array.IndexOf(VintageEClientConfig.Positions, Cfg.WatchIconPosition));
            int hudPosIndex = Math.Max(0, Array.IndexOf(VintageEClientConfig.Positions, Cfg.EmcHudPosition));
            string[] colorValues = Colors.Select(c => c.hex ?? "custom").ToArray();
            string[] colorNames = Colors.Select(c => T("clientcfg-color-" + c.name)).ToArray();
            int colorIndex = Array.FindIndex(Colors, c => c.hex != null && c.hex.Equals(Cfg.WatchGlowColor, StringComparison.OrdinalIgnoreCase));
            if (colorIndex < 0) colorIndex = Colors.Length - 1;
            string[] lookNames = VintageEClientConfig.Looks.Select(l => T("clientcfg-look-" + l.ToLowerInvariant())).ToArray();
            int lookIndex = Math.Max(0, Array.IndexOf(VintageEClientConfig.Looks, Cfg.Look));
            string lookNote = Lang.Get("vintagee:clientcfg-look-note", ProjectELook.NormalizeLook(capi.World?.Config?.GetString(VintageEModSystem.WorldLookKey, null) ?? ProjectELook.LookDefault), mod.ActiveLook);

            ElementBounds bgBounds = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
            bgBounds.BothSizing = ElementSizing.FitToChildren;
            ElementBounds dialogBounds = ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.CenterMiddle);

            composing = true;
            SingleComposer?.Dispose();
            GuiComposer c = capi.Gui
                .CreateCompo("vintagee-clientsettings", dialogBounds)
                .AddShadedDialogBG(bgBounds)
                .AddDialogTitleBar(T("clientcfg-title"), () => TryClose())
                .BeginChildElements(bgBounds);
            double top = GuiStyle.TitleBarHeight + 6;

            // Two columns of about the same height, so the window is low enough for a small screen: at the left the watch and
            // what I've learned, at the right the look and the EMC display.
            // The watch's icon and glow.
            var watch = new GuiGroup(capi, c, 0, top, Width, T("clientcfg-watch"));
            watch.Switch(T("clientcfg-icon"), null, on => { Cfg.WatchIcon = on; Changed(); }, "icon");
            c.AddSlider(v => { if (!composing) { Cfg.WatchIconSize = v; Changed(); } return true; }, watch.Labelled(T("clientcfg-size")).WithFixedOffset(0, 4).WithFixedHeight(22), "size");
            c.AddDropDown(VintageEClientConfig.Positions, posNames, posIndex, (code, sel) => { Cfg.WatchIconPosition = code; Changed(); }, watch.Labelled(T("clientcfg-position")), "position");
            ElementBounds off = watch.Labelled(T("clientcfg-offset"));
            c.AddStaticText("x", label, ElementBounds.Fixed(off.fixedX, off.fixedY + 5, 16, 22))
             .AddNumberInput(ElementBounds.Fixed(off.fixedX + 18, off.fixedY, 100, 30), t => { if (!composing && int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) { Cfg.WatchIconOffsetX = n; Changed(); } }, label, "offx")
             .AddStaticText("y", label, ElementBounds.Fixed(off.fixedX + 134, off.fixedY + 5, 16, 22))
             .AddNumberInput(ElementBounds.Fixed(off.fixedX + 152, off.fixedY, 100, 30), t => { if (!composing && int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) { Cfg.WatchIconOffsetY = n; Changed(); } }, label, "offy");
            watch.Switch(T("clientcfg-glow"), null, on => { Cfg.WatchGlow = on; Changed(); }, "glow");
            ElementBounds colour = watch.Labelled(T("clientcfg-color"));
            c.AddDropDown(colorValues, colorNames, colorIndex, OnColorPick, ElementBounds.Fixed(colour.fixedX, colour.fixedY, 150, 30), "colorpick")
             .AddTextInput(ElementBounds.Fixed(colour.fixedX + 158, colour.fixedY, colour.fixedWidth - 158, 30), OnColorTyped, label, "color");
            double y = watch.End();

            // The learned line, with "in colour" under it and set in a little, as a part of it (1.29.8).
            var learned = new GuiGroup(capi, c, 0, y, Width, T("clientcfg-learned"));
            learned.Switch(T("clientcfg-learnedtip-short"), T("clientcfg-learnedtip"), on => { if (!composing) { Cfg.LearnedTooltip = on; Changed(); } }, "learnedtip");
            learned.Switch(T("clientcfg-learnedtip-color-short"), T("clientcfg-learnedtip-color"), on => { if (!composing) { Cfg.LearnedTooltipColors = on; Changed(); } }, "learnedtipcolor", 20);
            double leftEnd = learned.End();

            // The look (applied when joining a world).
            var look = new GuiGroup(capi, c, Column2, top, Width, T("clientcfg-look"), lookNote);
            c.AddDropDown(VintageEClientConfig.Looks, lookNames, lookIndex, (code, sel) => { if (!composing && sel) { Cfg.Look = code; Changed(); } }, look.Row(30), "look");
            look.Switch(T("clientcfg-hotreload-short"), T("clientcfg-hotreload"), on => { if (!composing) { Cfg.HotLooksReload = on; Changed(); } }, "hotreload");
            look.Switch(T("clientcfg-lookhooks-short"), T("clientcfg-lookhooks"), on => { if (!composing) { Cfg.LookHooks = on; Changed(); } }, "lookhooks");
            double y2 = look.End();

            // The EMC display (1.28.0).
            var emc = new GuiGroup(capi, c, Column2, y2, Width, T("clientcfg-emc"));
            emc.Switch(T("clientcfg-emchud"), T("clientcfg-emchud") + "\n" + T("clientcfg-emchud-note"), on => { if (!composing) { Cfg.EmcHud = on; Changed(); } }, "emchud", 0, true);
            c.AddDropDown(VintageEClientConfig.Positions, posNames, hudPosIndex, (code, sel) => { if (!composing) { Cfg.EmcHudPosition = code; Changed(); } }, emc.Labelled(T("clientcfg-position")), "emchudposition");
            ElementBounds hudOff = emc.Labelled(T("clientcfg-offset"));
            c.AddStaticText("x", label, ElementBounds.Fixed(hudOff.fixedX, hudOff.fixedY + 5, 16, 22))
             .AddNumberInput(ElementBounds.Fixed(hudOff.fixedX + 18, hudOff.fixedY, 100, 30), t => { if (!composing && int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) { Cfg.EmcHudOffsetX = n; Changed(); } }, label, "emchudoffx")
             .AddStaticText("y", label, ElementBounds.Fixed(hudOff.fixedX + 134, hudOff.fixedY + 5, 16, 22))
             .AddNumberInput(ElementBounds.Fixed(hudOff.fixedX + 152, hudOff.fixedY, 100, 30), t => { if (!composing && int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) { Cfg.EmcHudOffsetY = n; Changed(); } }, label, "emchudoffy");
            double rightEnd = emc.End();
            // Where this is kept, as a file with a hint, and Done.
            double bottom = Math.Max(leftEnd - GuiKit.GroupGap - 30, rightEnd);
            c.AddSymbol(Sym.File, ElementBounds.Fixed(Column2 + 4, bottom + 4, 22, 22), GuiKit.Dim, T("clientcfg-note"))
             .AddStaticText(".vintagee", GuiKit.Small(GuiKit.Faint), ElementBounds.Fixed(Column2 + 32, bottom + 7, 120, 20))
             .AddSmallButton(T("clientcfg-done"), () => TryClose(), ElementBounds.Fixed(Column2 + Width - 120, bottom, 120, 30));
            SingleComposer = c.EndChildElements().Compose();

            SingleComposer.GetSwitch("hotreload").SetValue(Cfg.HotLooksReload);
            SingleComposer.GetSwitch("lookhooks").SetValue(Cfg.LookHooks);
            SingleComposer.GetSwitch("icon").SetValue(Cfg.WatchIcon);
            SingleComposer.GetSwitch("glow").SetValue(Cfg.WatchGlow);
            SingleComposer.GetSlider("size").SetValues(Cfg.WatchIconSize, 16, 128, 4, "px");
            SingleComposer.GetNumberInput("offx").SetValue(Cfg.WatchIconOffsetX.ToString(CultureInfo.InvariantCulture));
            SingleComposer.GetNumberInput("offy").SetValue(Cfg.WatchIconOffsetY.ToString(CultureInfo.InvariantCulture));
            SingleComposer.GetTextInput("color").SetValue(Cfg.WatchGlowColor);
            SingleComposer.GetSwitch("emchud").SetValue(Cfg.EmcHud);
            SingleComposer.GetNumberInput("emchudoffx").SetValue(Cfg.EmcHudOffsetX.ToString(CultureInfo.InvariantCulture));
            SingleComposer.GetNumberInput("emchudoffy").SetValue(Cfg.EmcHudOffsetY.ToString(CultureInfo.InvariantCulture));
            SingleComposer.GetSwitch("learnedtip").SetValue(Cfg.LearnedTooltip);
            SingleComposer.GetSwitch("learnedtipcolor").SetValue(Cfg.LearnedTooltipColors);
            composing = false;
        }

        void OnColorPick(string code, bool selected)
        {
            if (composing || code == "custom") return;
            Cfg.WatchGlowColor = code;
            composing = true;
            SingleComposer.GetTextInput("color").SetValue(code);
            composing = false;
            Changed();
        }

        void OnColorTyped(string text)
        {
            if (composing || !VintageEClientConfig.TryParseColor(text, out _)) return;
            Cfg.WatchGlowColor = text.Trim();
            Changed();
        }

        void Changed()
        {
            if (composing) return;
            mod.OnClientConfigChanged();
        }
    }
}
