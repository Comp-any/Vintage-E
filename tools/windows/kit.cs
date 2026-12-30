// Every symbol, the bars and a panel of the new look, on one sheet: to see them at the sizes the windows use.
using System;
using Vintagestory.API.Client;
using VintageE;
using WindowPreview;

static class KitSheet
{
    sealed class Sheet : GuiDialogGeneric
    {
        public Sheet(ICoreClientAPI api) : base("Symbols, bars and panels", api)
        {
            Sym[] all = (Sym[])Enum.GetValues(typeof(Sym));
            ElementBounds bg = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
            bg.BothSizing = ElementSizing.FitToChildren;
            ElementBounds area = ElementBounds.Fixed(0, 30, 560, 330);
            bg.WithChildren(area);
            GuiComposer c = api.Gui.CreateCompo("kitsheet", ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.CenterMiddle)).AddShadedDialogBG(bg).AddDialogTitleBar("Symbols, bars and panels", () => TryClose()).BeginChildElements(bg);
            c.AddPanel(ElementBounds.Fixed(0, 30, 560, 150));
            for (int i = 0; i < all.Length; i++)
            {
                double x = 10 + (i % 12) * 45, y = 40 + (i / 12) * 70;
                c.AddSymbol(all[i], ElementBounds.Fixed(x, y, 24, 24), GuiKit.Ink, all[i].ToString());
                c.AddSymbol(all[i], ElementBounds.Fixed(x + 26, y + 4, 16, 16), GuiKit.Dim);
                c.AddStaticText(all[i].ToString(), CairoFont.WhiteDetailText().WithFontSize(10), ElementBounds.Fixed(x - 4, y + 28, 48, 14));
            }
            double[][] colours = { GuiKit.Good, GuiKit.Care, GuiKit.Bad, GuiKit.Faint };
            Sym[] framed = { Sym.Ok, Sym.Warn, Sym.No, Sym.Off };
            for (int i = 0; i < 4; i++) c.AddSymbol(framed[i], ElementBounds.Fixed(10 + i * 40, 192, 30, 30), colours[i], null, true);
            c.AddBar(ElementBounds.Fixed(180, 194, 180, 20), 0.05, GuiKit.ByPart(0.05), "5%", "A bar nearly empty");
            c.AddBar(ElementBounds.Fixed(370, 194, 180, 20), 0.62, GuiKit.ByPart(0.62), "62 of 100", "A bar in between");
            c.AddBar(ElementBounds.Fixed(180, 222, 180, 20), 1, GuiKit.ByPart(1), "Full", "A full bar");
            c.AddBar(ElementBounds.Fixed(370, 222, 180, 20), 0, GuiKit.ByPart(0), "Nothing yet", "An empty bar");
            c.AddPanel(ElementBounds.Fixed(0, 256, 270, 74)).AddStaticText("A panel", GuiKit.Title(), ElementBounds.Fixed(10, 262, 250, 24)).AddStaticText("What matters less is dimmer.", GuiKit.Small(), ElementBounds.Fixed(10, 290, 250, 20));
            c.AddPanel(ElementBounds.Fixed(290, 256, 270, 74), GuiKit.Bad).AddSymbol(Sym.Warn, ElementBounds.Fixed(300, 268, 24, 24), GuiKit.Bad).AddStaticText("What is wrong is said in words, with what to do about it.", GuiKit.Text(), ElementBounds.Fixed(332, 264, 220, 60));
            SingleComposer = c.EndChildElements().Compose();
        }
    }

    [Window("kit")]
    static void Kit(Preview p) => p.Show(new Sheet(p.Api));
}
