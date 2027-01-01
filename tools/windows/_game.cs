// What the examples in this folder share: a made-up game with some blocks and items in it. For Base's tools/windows/window.sh.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using VintageE;
using WindowPreview;

static class Ve
{
    public static string Here([CallerFilePath] string file = "") => Path.GetDirectoryName(file);

    /// <summary>Puts the mouse on the hint of the newest window that has these words, so the picture shows its card.</summary>
    public static void HintWith(Preview p, GuiDialog dialog, string words)
    {
        foreach (var field in typeof(GuiComposer).GetFields(BindingFlags.NonPublic | BindingFlags.Instance))
        {
            if (!(field.GetValue(dialog.SingleComposer) is System.Collections.IEnumerable all) || field.FieldType == typeof(string)) continue;
            foreach (object o in all)
            {
                object e = o is KeyValuePair<string, GuiElement> pair ? pair.Value : o;
                if (e is HintCard card && card.GetText().Contains(words, StringComparison.OrdinalIgnoreCase)) { p.MouseOver(card); return; }
            }
        }
        throw new Exception("no hint says: " + words);
    }

    static readonly Dictionary<Preview, Dictionary<string, CollectibleObject>> worlds = new Dictionary<Preview, Dictionary<string, CollectibleObject>>();
    static readonly Dictionary<Preview, (System.Func<object[], object> item, System.Func<object[], object> block)> reals = new Dictionary<Preview, (System.Func<object[], object>, System.Func<object[], object>)>();

    /// <summary>The preview's own item or block of this code, if it has one. A name that is there to try a long name stays made up.</summary>
    static T Real<T>(Preview p, AssetLocation loc, string name, bool block) where T : CollectibleObject
    {
        if (name != null && name.Contains("very long name")) return null;
        try { return (block ? reals[p].block : reals[p].item)?.Invoke(new object[] { loc }) as T; } catch { return null; }
    }

    /// <summary>The game's things by "i:domain:path" / "b:domain:path". Made on first use.</summary>
    public static Dictionary<string, CollectibleObject> World(Preview p)
    {
        if (worlds.TryGetValue(p, out var known)) return known;
        var things = worlds[p] = new Dictionary<string, CollectibleObject>();
        var world = (Fake)(object)p.Api.World;
        // The preview knows the game's own items and blocks, and the mod's, with their pictures: those are used where there are any, and only the rest is made up.
        var handlers = typeof(Fake).GetField("on", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(world) as System.Collections.IDictionary;
        var realItem = handlers != null && handlers.Contains("GetItem") ? handlers["GetItem"] as System.Func<object[], object> : null;
        var realBlock = handlers != null && handlers.Contains("GetBlock") ? handlers["GetBlock"] as System.Func<object[], object> : null;
        reals[p] = (realItem, realBlock);
        world.On("GetItem", a => a[0] is AssetLocation l ? (things.TryGetValue("i:" + l, out var c) ? c as Item : realItem?.Invoke(a)) : (things.Values.OfType<Item>().FirstOrDefault(i => i.Id == (int)a[0]) ?? realItem?.Invoke(a)));
        world.On("GetBlock", a => a[0] is AssetLocation l ? (things.TryGetValue("b:" + l, out var c) ? c as Block : realBlock?.Invoke(a)) : a[0] is int id ? (things.Values.OfType<Block>().FirstOrDefault(b => b.Id == id) ?? realBlock?.Invoke(a)) : null);
        world.On("Items", _ => things.Values.OfType<Item>().ToList());
        world.On("Blocks", _ => things.Values.OfType<Block>().ToList());
        world.On("Collectibles", _ => things.Values.ToList());
        foreach (var (code, name) in new[]
        {
            ("game:ingot-copper", "Copper ingot"), ("game:ingot-iron", "Iron ingot"), ("game:ingot-tinbronze", "Tin bronze ingot"), ("game:ingot-gold", "Gold ingot"),
            ("game:ingot-stainlesssteel", "Stainless steel ingot"), ("game:flint", "Flint"), ("game:stick", "Stick"), ("game:nugget-nativecopper", "Native copper nugget"),
            ("game:gear-temporal", "Temporal gear"), ("game:gear-rusty", "Rusty gear"), ("game:bucket", "Wooden bucket"), ("game:waterskin-pelt", "Pelt waterskin"),
            ("game:arrow-flint", "Flint arrow"), ("game:honeycomb", "Honeycomb"), ("game:resin", "Resin"), ("game:charcoal", "Charcoal"), ("game:coal-anthracite", "Anthracite"),
            ("game:gem-diamond-rough", "Rough diamond"), ("game:gem-emerald-rough", "Rough emerald"), ("game:metalbit-stainlesssteel", "Stainless steel bits"),
            ("game:figurehead-eidolon", "Eidolon figurehead"), ("game:creature-trader-female-artisan-cold", "Artisan trader (creature)"), ("game:book-normal-cherryred", "Cherry red book"),
            ("game:shield-woodmetal-gold", "Gold round shield with a very long name that goes on"), ("game:clothes-nadiya-waist-miner-accessories", "Miner's accessories"),
            ("vinteng:temporalmatrix-matrix", "Temporal Matrix"), ("vinteng:vecncprogram-grid-blank", "Blank CNC Program (Grid)"), ("expandedfoods:breadedcutlet-raw", "Raw breaded cutlet"),
        }) Item(p, code, name);
        foreach (string path in new[] { "philosophersstone", "transmutationtablet", "arcanetablet", "alchemicalfuel-alchemicalcoal", "alchemicalfuel-mobiusfuel", "alchemicalfuel-aeternalisfuel",
            "matter-dark", "matter-red", "covalencedust-low", "covalencedust-medium", "covalencedust-high", "kleinstar-ein", "kleinstar-omega", "ironband", "trinket-blackholeband",
            "trinket-gemofeternaldensity", "mattertool-dark-pickaxe", "matterbow-red" })
            Item(p, "vintagee:" + path, null);
        foreach (var (code, name) in new[]
        {
            ("game:rock-granite", "Granite"), ("game:planks-oak-hor", "Oak planks"), ("game:soil-medium-normal", "Medium fertility soil"), ("game:glass-vintage", "Vintage glass"),
            ("game:chest-east", "Chest"), ("game:anvil-copper", "Copper anvil"), ("game:crock-burned-raw", "Crock"), ("game:log-placed-oak-ud", "Oak log"),
        }) Block(p, code, name);
        foreach (string path in new[] { "transmutationtable", "energycollector-mk1", "energycondenser-mk1", "energycondenser-mk2", "matterblock-dark", "alchemicalchest", "antimatterrelay-mk1", "matterfurnace-dark" })
            Block(p, "vintagee:" + path, null);
        return things;
    }

    static void Api(CollectibleObject c, Preview p) => typeof(CollectibleObject).GetField("api", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(c, p.Api);

    public static Item Item(Preview p, string code, string name)
    {
        var things = World(p);
        if (things.TryGetValue("i:" + code, out var have)) return (Item)have;
        var loc = new AssetLocation(code);
        Item item = Real<Item>(p, loc, name, false);
        name ??= Lang.Get(loc.Domain + ":item-" + loc.Path);
        item ??= p.MakeItem(name, code);
        things["i:" + code] = item;
        return item;
    }

    public static Block Block(Preview p, string code, string name)
    {
        var things = World(p);
        if (things.TryGetValue("b:" + code, out var have)) return (Block)have;
        var loc = new AssetLocation(code);
        Block real = Real<Block>(p, loc, name, true);
        if (real != null) { things["b:" + code] = real; return real; }
        if (name != null) p.AddText(loc.Domain + ":block-" + loc.Path, name);
        var block = new Block { Code = loc, BlockId = 1000 + things.Count, MaxStackSize = 64, Textures = new Dictionary<string, CompositeTexture>() };
        Api(block, p);
        things["b:" + code] = block;
        return block;
    }

    public static ItemStack Stack(Preview p, string key, int size = 1) => new ItemStack(World(p)[key], size);

    public static string[] AllKeys(Preview p) => World(p).Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();

    // ---- saved report pages (the doctor's pages as text), read back into what the windows are sent ----

    static readonly Regex Button = new Regex(@" \((/emc diagnose[^()]*|/emc set, holding it|in the window)\)", RegexOptions.Compiled);
    static readonly Regex Named = new Regex(@"((?:[A-Z][\w'’-]*|[a-z][\w-]*-[\w-]+)(?: [\w'’()-]+)*?) \(([a-z0-9_]+:[a-z0-9_./-]+)\)", RegexOptions.Compiled);

    static string Buttons(string text)
    {
        MatchCollection found = Button.Matches(text);
        if (found.Count == 0 || found[found.Count - 1].Index + found[found.Count - 1].Length != text.Length) return text;
        var tokens = new List<string>();
        int at = 0;
        foreach (Match m in found)
        {
            string label = text.Substring(at, m.Index - at).Trim();
            if (label.Length == 0) return text;
            string cmd = m.Groups[1].Value;
            at = m.Index + m.Length;
            string action = "overview", arg = "";
            if (cmd.StartsWith("/emc diagnose", StringComparison.Ordinal))
            {
                string[] words = cmd.Substring(13).Trim().Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length > 0) action = words[0];
                if (words.Length > 1) arg = words[1];
            }
            else action = cmd.StartsWith("/emc set", StringComparison.Ordinal) ? "setvalue" : "fix-something";
            tokens.Add("{{" + action + "|" + EmcReport.TokenSafe(arg) + "|" + EmcReport.TokenSafe(label) + "}}");
        }
        return string.Join("", tokens);
    }

    /// <summary>A page the test server saved as text ("pages/name.txt"), as the packet the server sends for it.</summary>
    public static EmcReportPacket Page(Preview p, string name, string kind, string key, string title = null)
    {
        World(p);
        var texts = new List<string>(); var indents = new List<byte>(); var styles = new List<byte>();
        foreach (string raw in File.ReadAllLines(Path.Combine(Here(), "pages", name)))
        {
            if (raw.Trim().Length == 0) continue;
            Match heading = Regex.Match(raw, "^== (.*) ==$");
            if (heading.Success) { texts.Add(heading.Groups[1].Value); indents.Add(0); styles.Add((byte)EmcLineStyle.Heading); continue; }
            int indent = (raw.Length - raw.TrimStart(' ').Length) / 2;
            string t = Buttons(raw.Trim());
            t = Named.Replace(t, m =>
            {
                Item(p, m.Groups[2].Value, m.Groups[1].Value);
                return "[[i:" + m.Groups[2].Value + "]]";
            });
            bool marked = t.Length > 0 && "✓⚠✖•".IndexOf(t[0]) >= 0;
            texts.Add(t); indents.Add((byte)indent); styles.Add((byte)(indent == 0 && marked ? EmcLineStyle.Check : EmcLineStyle.Text));
        }
        return new EmcReportPacket { Kind = kind, Title = title, Key = key, File = "vintagee-" + Path.GetFileNameWithoutExtension(name) + ".txt", Texts = texts.ToArray(), Indents = indents.ToArray(), Styles = styles.ToArray() };
    }

    /// <summary>Calls something of a window that the mod keeps to itself (what a click on its own drawing does).</summary>
    public static object Do(object on, string method, params object[] args)
    {
        MethodInfo m = on.GetType().GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly).First(x => x.Name == method && x.GetParameters().Length == args.Length);
        ParameterInfo[] ps = m.GetParameters();
        for (int i = 0; i < args.Length; i++) if (ps[i].ParameterType.IsEnum && args[i] is string s) args[i] = Enum.Parse(ps[i].ParameterType, s);
        return m.Invoke(on, args);
    }

    public static T Get<T>(object on, string field) => (T)on.GetType().GetField(field, BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).GetValue(on is Type ? null : on);
}
