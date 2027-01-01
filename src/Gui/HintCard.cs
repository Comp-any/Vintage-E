using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace VintageE;

/// <summary>
/// The card at the mouse while it is over something: a few short rows, each with a symbol, never a paragraph. One row a line,
/// "ok|On: a new look shows at once", the symbol by its name in <see cref="Sym"/>; without a symbol only the words; "#Words" is a
/// heading. The text is asked for while it shows, so it is never old, and null or nothing shows no card.
/// </summary>
public sealed class HintCard : GuiElement
{
    const double Widest = 270, Edge = 10, Between = 5, Symbol = 18, Beside = 26;

    static readonly ConditionalWeakTable<GuiComposer, List<HintCard>> cards = new();

    readonly Func<string> says;
    List<HintCard> others = new();
    LoadedTexture picture;
    string drawn;
    float drawnScale;

    HintCard(ICoreClientAPI capi, ElementBounds bounds, Func<string> says) : base(capi, bounds)
    {
        this.says = says;
        picture = new LoadedTexture(capi);
    }

    /// <summary>Puts a card over a place in a window. Bounds of its own: <c>bounds.FlatCopy()</c> of what it lies over.</summary>
    public static void Add(GuiComposer composer, ICoreClientAPI capi, ElementBounds bounds, Func<string> says)
    {
        var card = new HintCard(capi, bounds, says) { others = cards.GetValue(composer, _ => new List<HintCard>()) };
        card.others.Add(card);
        composer.AddInteractiveElement(card);
    }

    /// <summary>Over the window's other pieces, as the game's own hints.</summary>
    public override double DrawOrder => 0.9;

    /// <summary>What it says now, without the symbols' names.</summary>
    public string GetText()
    {
        var words = new List<string>();
        foreach (var (_, text, _) in Rows(says())) words.Add(text);
        return string.Join("\n", words);
    }

    static List<(string symbol, string text, bool heading)> Rows(string said)
    {
        var rows = new List<(string, string, bool)>();
        foreach (string line in (said ?? "").Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            int bar = line.IndexOf('|');
            string symbol = bar > 0 && Enum.TryParse(line[..bar], true, out Sym _) ? line[..bar] : null, text = symbol == null ? line : line[(bar + 1)..].Trim();
            bool heading = text.StartsWith('#');
            rows.Add((symbol, heading ? text[1..].Trim() : text, heading));
        }
        return rows;
    }

    public override void ComposeElements(Context ctx, ImageSurface surface) => Bounds.CalcWorldBounds();

    void Draw(string said)
    {
        (drawn, drawnScale) = (said, RuntimeEnv.GUIScale);
        var rows = Rows(said);
        double beside = rows.Exists(r => r.symbol != null) ? Beside : 0, wide = 0, high = 2 * Edge + (rows.Count - 1) * Between;
        var lines = new List<(List<string> words, double high, CairoFont font)>();
        foreach (var (symbol, text, heading) in rows)
        {
            CairoFont font = CairoFont.WhiteDetailText().WithColor(heading ? GuiKit.Head : GuiStyle.DialogDefaultTextColor);
            if (heading) font = font.WithWeight(FontWeight.Bold);
            List<string> words = Broken(font, text, scaled(Widest));
            foreach (string line in words) wide = Math.Max(wide, font.GetTextExtents(line).XAdvance / RuntimeEnv.GUIScale + (heading && symbol == null ? 0 : beside));
            double room = Math.Max(words.Count * font.GetFontExtents().Height / RuntimeEnv.GUIScale, symbol == null ? 0 : Symbol);
            lines.Add((words, room, font));
            high += room;
        }
        using var surface = new ImageSurface(Format.Argb32, (int)Math.Ceiling(scaled(wide + 2 * Edge + 2)), (int)Math.Ceiling(scaled(high)));
        using var ctx = new Context(surface);
        double line1 = scaled(1.2);
        GuiKit.Round(ctx, line1 / 2, line1 / 2, surface.Width - line1, surface.Height - line1, scaled(5));
        ctx.SetSourceRGBA(0.13, 0.10, 0.08, 0.97);
        ctx.FillPreserve();
        ctx.SetSourceRGBA(GuiKit.Head[0], GuiKit.Head[1], GuiKit.Head[2], 0.55);
        ctx.LineWidth = line1;
        ctx.Stroke();
        double y = Edge;
        for (int i = 0; i < rows.Count; i++)
        {
            var (words, room, font) = lines[i];
            double one = font.GetFontExtents().Height;
            if (rows[i].symbol != null && Enum.TryParse(rows[i].symbol, true, out Sym sym))
            {
                // A symbol has the colour of what it says: good, care, wrong, or the heading's for the rest.
                double[] colour = sym == Sym.Ok ? GuiKit.Good : sym == Sym.Warn || sym == Sym.Storm ? GuiKit.Care : sym == Sym.No ? GuiKit.Bad : GuiKit.Head;
                GuiKit.DrawSymbol(ctx, sym, scaled(Edge), scaled(y), scaled(Symbol), colour);
            }
            font.SetupContext(ctx);
            for (int n = 0; n < words.Count; n++) api.Gui.Text.DrawTextLine(ctx, font, words[n], scaled(Edge + (rows[i].heading && rows[i].symbol == null ? 0 : beside)), scaled(y) + n * one);
            y += room + Between;
        }
        generateTexture(surface, ref picture);
    }

    /// <summary>Lines no wider than there is room. A word that is too long by itself, a folder for one, goes on in the next.</summary>
    static List<string> Broken(CairoFont font, string text, double room)
    {
        bool Fits(string s) => font.GetTextExtents(s).XAdvance <= room;
        var lines = new List<string>();
        string line = "";
        foreach (string word in text.Split(' '))
        {
            string more = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && !Fits(more))
            {
                lines.Add(line);
                more = word;
            }
            while (more.Length > 1 && !Fits(more))
            {
                int part = more.Length - 1;
                while (part > 1 && !Fits(more[..part])) part--;
                lines.Add(more[..part]);
                more = more[part..];
            }
            line = more;
        }
        lines.Add(line);
        return lines;
    }

    bool Meant(int x, int y) => IsPositionInside(x, y) && !string.IsNullOrWhiteSpace(says());

    public override void RenderInteractiveElements(float deltaTime)
    {
        int mouseX = api.Input.MouseX, mouseY = api.Input.MouseY;
        if (!Meant(mouseX, mouseY)) return;
        // Never two at once: where one thing lies on another, the smaller one speaks.
        double size = Bounds.OuterWidth * Bounds.OuterHeight;
        foreach (HintCard other in others) if (other != this && other.Bounds.OuterWidth * other.Bounds.OuterHeight < size && other.Meant(mouseX, mouseY)) return;
        string said = says();
        if (said != drawn || drawnScale != RuntimeEnv.GUIScale) Draw(said);
        // At the screen's edge it goes to the other side of the mouse, so that it never lies under it.
        double x = mouseX + scaled(12), y = mouseY + scaled(18);
        if (x + picture.Width > api.Render.FrameWidth) x = Math.Max(0, mouseX - scaled(6) - picture.Width);
        if (y + picture.Height > api.Render.FrameHeight) y = Math.Max(0, mouseY - scaled(6) - picture.Height);
        bool cut = api.Render.ScissorStack.Count > 0;
        if (cut) api.Render.GlScissorFlag(false);
        api.Render.Render2DTexturePremultipliedAlpha(picture.TextureId, (int)x, (int)y, picture.Width, picture.Height, 1000);
        if (cut) api.Render.GlScissorFlag(true);
    }

    /// <summary>A click goes to what lies under it.</summary>
    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args) { }

    public override void Dispose()
    {
        base.Dispose();
        others.Remove(this);
        picture?.Dispose();
    }
}
