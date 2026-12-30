using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace VintageE
{
    /// <summary>Layout helpers so windows can place each row below the text above it, however long it wraps.</summary>
    public static class GuiLayout
    {
        /// <summary>
        /// How wide a small button has to be for its words, in whatever font the player's computer writes them in
        /// (1.29.22): with a fixed width, two buttons side by side ran into each other in a wider font.
        /// </summary>
        public static double ButtonWidth(string text, double atLeast)
        {
            double scale = Vintagestory.API.Config.RuntimeEnv.GUIScale <= 0 ? 1 : Vintagestory.API.Config.RuntimeEnv.GUIScale;
            return System.Math.Max(atLeast, CairoFont.SmallButtonText(EnumButtonStyle.Normal).GetTextExtents(text ?? "").Width / scale + 24);
        }

        /// <summary>
        /// A link in a line of text, with plain text after it. Written without the square brackets it used to have
        /// ("[Go]"): the game draws a link a little narrower than its words, and in some fonts that cut the closing
        /// bracket off (1.29.22). A link is underlined and coloured, so it shows as one without them.
        /// </summary>
        public static void AddLink(ICoreClientAPI capi, System.Collections.Generic.List<RichTextComponentBase> comps, string text, CairoFont linkFont, System.Action onClick, CairoFont plainFont = null, string after = "")
        {
            comps.Add(new LinkTextComponent(capi, text, linkFont, _ => onClick()));
            if (!string.IsNullOrEmpty(after)) comps.Add(new RichTextComponent(capi, after, plainFont ?? linkFont));
        }

        /// <summary>Height (unscaled GUI units, like ElementBounds.Fixed) that <paramref name="text"/> needs when wrapped to <paramref name="width"/>.</summary>
        public static double TextHeight(ICoreClientAPI capi, CairoFont font, string text, double width)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            double scale = RuntimeEnv.GUIScale <= 0 ? 1 : RuntimeEnv.GUIScale;
            return capi.Gui.Text.GetMultilineTextHeight(font, text, GuiElement.scaled(width)) / scale + 4;
        }
    }
}
