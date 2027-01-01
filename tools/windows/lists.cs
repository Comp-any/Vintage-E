// The windows an admin sets values and lists in: /emc compat, set, recipe, configure, missing, blacklist, gray, notransmute, contents.
using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using VintageE;
using WindowPreview;

static class ListWindows
{
    // ---- /emc compat ----

    static EmcCompatListPacket Compats(string message = null, bool error = false) => new EmcCompatListPacket
    {
        Keys = new[] { "butchering", "em", "fromgoldencombs", "primitivesurvival", "vintageengineering", "wildcraftfruit", "wildcrafttree", "longone" },
        Names = new[] { "Butchering", "Expanded Matter", "From Golden Combs", "Primitive Survival", "Vintage Engineering", "Wildcraft: Fruits and Nuts", "Wildcraft: Trees and Shrubs", "A Compatibility File With A Very Long Name For A Mod With A Long Name" },
        Descriptions = new[] { "", "Values for the raw stones and the decorative blocks cut from them.", "", "Fish, traps and the raft: what the mapper can't see being made.", "Machines whose recipes the mapper reads through its own crafting methods; one item is valued by hand.", "", "", "A description that goes on for a good while, to see how a long one wraps inside the list: it says which things the file gives a value to, why the mapper can't work them out by itself, and what an admin may want to change." },
        Mods = new[] { "butchering", "em", "fromgoldencombs", "primitivesurvival", "vinteng", "wildcraftfruit", "wildcrafttree", "amodwithaverylongidthatgoeson, anotherone, andathird" },
        MissingMods = new[] { "butchering", "", "fromgoldencombs", "", "", "wildcraftfruit", "wildcrafttree", "" },
        Disabled = new[] { false, false, false, true, false, false, true, false },
        RuleCounts = new[] { 14, 122, 6, 38, 1, 420, 388, 12345 },
        UsedCounts = new[] { 0, 118, 0, 0, 1, 0, 0, 12001 },
        Message = message, Error = error
    };

    [Window("compat")]
    static void Compat(Preview p) => p.Show(new GuiDialogEmcCompat(p.Api, Compats(), (k, d) => { }));

    [Window("compat-hint-help")]
    static void CompatHelp(Preview p) { var d = new GuiDialogEmcCompat(p.Api, Compats(), (k, x) => { }); p.Show(d); Ve.HintWith(p, d, "last resort"); }

    [Window("compat-hint-file")]
    static void CompatFile(Preview p) { var d = new GuiDialogEmcCompat(p.Api, Compats(), (k, x) => { }); p.Show(d); Ve.HintWith(p, d, "raw stones"); }

    [Window("compat-after-switch")]
    static void CompatSwitched(Preview p) => p.Show(new GuiDialogEmcCompat(p.Api, Compats("Primitive Survival's compatibility file is off now. The values were worked out again: 17,712 blocks and items have one (35 fewer than before)."), (k, d) => { }));

    [Window("compat-error")]
    static void CompatError(Preview p) => p.Show(new GuiDialogEmcCompat(p.Api, Compats("That didn't work: ModConfig/vintagee.json couldn't be written (it is open in another program). Nothing was changed.", true), (k, d) => { }));

    [Window("compat-none")]
    static void CompatNone(Preview p) => p.Show(new GuiDialogEmcCompat(p.Api, new EmcCompatListPacket(), (k, d) => { }));

    // ---- /emc set (the window) ----

    [Window("setvalue-plain")]
    static void SetValue(Preview p) => p.Show(new GuiDialogEmcSetValue(p.Api, Ve.Stack(p, "i:game:ingot-copper"), new EmcItemStatePacket { Key = "i:game:ingot-copper", Value = 128 }, e => { }, () => { }));

    [Window("setvalue-pinned-long-name")]
    static void SetValuePinned(Preview p) => p.Show(new GuiDialogEmcSetValue(p.Api, Ve.Stack(p, "i:game:shield-woodmetal-gold"),
        new EmcItemStatePacket { Key = "i:game:shield-woodmetal-gold", Value = 1234567.8912, Pinned = true, Gray = true, FromFiles = new[] { "gray", "free" } }, e => { }, () => { }));

    [Window("setvalue-none")]
    static void SetValueNone(Preview p) => p.Show(new GuiDialogEmcSetValue(p.Api, Ve.Stack(p, "i:game:figurehead-eidolon"), new EmcItemStatePacket { Key = "i:game:figurehead-eidolon" }, e => { }));

    [Window("setvalue-blacklisted")]
    static void SetValueBlack(Preview p) => p.Show(new GuiDialogEmcSetValue(p.Api, Ve.Stack(p, "b:game:rock-granite"), new EmcItemStatePacket { Key = "b:game:rock-granite", Blacklisted = true }, e => { }, () => { }));

    [Window("setvalue-free")]
    static void SetValueFree(Preview p) => p.Show(new GuiDialogEmcSetValue(p.Api, Ve.Stack(p, "i:vinteng:vecncprogram-grid-blank"), new EmcItemStatePacket { Key = "i:vinteng:vecncprogram-grid-blank", Free = true, FromFiles = new[] { "free" } }, e => { }, () => { }));

    // ---- /emc recipe ----

    static EmcRecipeListPacket Recipes(string message = null, bool error = false) => new EmcRecipeListPacket
    {
        Lines = new[]
        {
            "item:game:figurehead-eidolon = 40 game:planks-oak-hor + 8 game:resin",
            "item:vinteng:temporalmatrix-matrix = 4 game:gear-temporal + 2 game:ingot-gold + game:gem-diamond-rough",
            "item:expandedfoods:breadedcutlet-raw = game:nosuchthing + 2 game:stick",
            "item:game:shield-woodmetal-gold = 3 game:planks-oak-hor + 2 game:ingot-gold + 4 game:ingot-iron + 2 game:resin + 6 game:stick + game:honeycomb + 12 game:flint + 9 game:charcoal",
        },
        Problems = new[] { "", "", "game:nosuchthing isn't a block or item in this game", "" },
        Values = new[] { "356", "8,449.5", "", "1,234,567.89" },
        Message = message, Error = error, FromFiles = 3
    };

    [Window("recipe")]
    static void Recipe(Preview p) { Ve.World(p); p.Show(new GuiDialogEmcRecipe(p.Api, Recipes(), (a, b) => { }, a => { })); }

    [Window("recipe-empty")]
    static void RecipeEmpty(Preview p) { Ve.World(p); p.Show(new GuiDialogEmcRecipe(p.Api, new EmcRecipeListPacket(), (a, b) => { }, a => { })); }

    [Window("recipe-error")]
    static void RecipeError(Preview p)
    {
        Ve.World(p);
        p.Show(new GuiDialogEmcRecipe(p.Api, Recipes("That line can't be read: there is no \"=\" between what is made and what it is made of. Write it as \"output = ingredients\", like \"item:shipwright:longship-oak = 40 game:plank-oak + 8 game:rope\".", true), (a, b) => { }, a => { }));
    }

    // ---- /emc configure ----

    static EmcConfigPacket Settings(string selected, string message = null, bool error = false)
    {
        var config = new VintageEConfig();
        config.CustomRecipes.Add("item:game:figurehead-eidolon = 40 game:planks-oak-hor + 8 game:resin");
        config.CustomRecipes.Add("item:vinteng:temporalmatrix-matrix = 4 game:gear-temporal + 2 game:ingot-gold + game:gem-diamond-rough");
        var (names, values) = ConfigureCommand.Snapshot(config);
        return new EmcConfigPacket { Names = names, Values = values, Defaults = ConfigureCommand.DefaultTexts(), Selected = selected, Message = message, Error = error };
    }

    [Window("configure-first")]
    static void Configure(Preview p) => p.Show(new GuiDialogEmcConfig(p.Api, Settings(null), (a, b) => { }, a => { }));

    [Window("configure-a-list")]
    static void ConfigureList(Preview p) => p.Show(new GuiDialogEmcConfig(p.Api, Settings("CustomRecipes"), (a, b) => { }, a => { }));

    [Window("configure-a-table")]
    static void ConfigureTable(Preview p) => p.Show(new GuiDialogEmcConfig(p.Api, Settings("TransitionEmcPerDay"), (a, b) => { }, a => { }));

    [Window("configure-a-choice")]
    static void ConfigureChoice(Preview p) => p.Show(new GuiDialogEmcConfig(p.Api, Settings("CraftingMethods"), (a, b) => { }, a => { }));

    [Window("configure-saved")]
    static void ConfigureSaved(Preview p)
    {
        var d = p.Show(new GuiDialogEmcConfig(p.Api, Settings("CollectorFuels"), (a, b) => { }, a => { }));
        d.Update(Settings("CollectorFuels", "Saved CollectorFuels. The values were worked out again and sent to everyone online."));
    }

    [Window("configure-refused")]
    static void ConfigureRefused(Preview p)
    {
        var d = p.Show(new GuiDialogEmcConfig(p.Api, Settings("MachineSpeedMultiplier"), (a, b) => { }, a => { }));
        d.Update(Settings("MachineSpeedMultiplier", "MachineSpeedMultiplier has to be a number between 0.1 and 100, and \"fast\" isn't one. Nothing was changed.", true));
    }

    // ---- /emc missing and its three sister lists ----

    static EmcMissingPacket Missing(Preview p, EmcListKind kind, bool many)
    {
        Ve.World(p);
        var keys = new List<string> { "i:game:figurehead-eidolon", "i:game:ingot-stainlesssteel", "i:game:metalbit-stainlesssteel", "i:vinteng:temporalmatrix-matrix", "i:vinteng:vecncprogram-grid-blank", "i:game:creature-trader-female-artisan-cold", "i:game:shield-woodmetal-gold", "b:game:glass-vintage" };
        var why = new List<string> { "Nothing makes it and no value file gives it a value.", "Waiting on an ingredient: Stainless steel bits.", "Nothing makes it.", "Its only recipe needs Temporal gear, which is on the blacklist.", "", "A creature in an item: nothing makes it, and it is on no list.", "Every recipe for it is in a loop with Gold ingot: it would cost less to make than what it gives back.", "" };
        if (many)
            for (int i = 0; i < 130; i++)
            {
                string code = "manythings:thing-" + i.ToString("000");
                Ve.Item(p, code, "Thing number " + i + (i % 9 == 0 ? " with a longer name than the others have" : ""));
                keys.Add("i:" + code); why.Add(i % 4 == 0 ? "Nothing makes it." : "");
            }
        return new EmcMissingPacket
        {
            Kind = (byte)kind, Blacklist = kind == EmcListKind.Blacklist, Keys = keys.ToArray(), Why = why.ToArray(),
            OtherKeys = new[] { "i:game:gear-temporal", "i:game:gear-rusty", "b:game:chest-east" }, OtherWhy = new[] { "On the blacklist (ModConfig/vintagee.json).", "", "" },
            CreativeTotal = 8870, ValueCount = 17747, Version = "1.29.21", File = "vintagee-missing.txt"
        };
    }

    [Window("missing")]
    static void MissingList(Preview p) => p.Show(new GuiDialogEmcMissing(p.Api, Missing(p, EmcListKind.Missing, false), null, (k, v) => { }, (k, b) => { }, (m, b) => { }, (k, b) => { }));

    [Window("missing-many-some-picked")]
    static void MissingMany(Preview p)
    {
        EmcMissingPacket packet = Missing(p, EmcListKind.Missing, true);
        var d = p.Show(new GuiDialogEmcMissing(p.Api, packet, null, (k, v) => { }, (k, b) => { }, (m, b) => { }, (k, b) => { }));
        var picked = Ve.Get<HashSet<string>>(d, "selected");
        foreach (string k in packet.Keys.Take(5)) picked.Add(k);
        Ve.Do(d, "Compose");
    }

    [Window("missing-none")]
    static void MissingNone(Preview p) => p.Show(new GuiDialogEmcMissing(p.Api, new EmcMissingPacket { CreativeTotal = 8870, ValueCount = 17747, Version = "1.29.21" }, null, (k, v) => { }, (k, b) => { }, (m, b) => { }, (k, b) => { }));

    [Window("blacklist")]
    static void Blacklist(Preview p) => p.Show(new GuiDialogEmcMissing(p.Api, Missing(p, EmcListKind.Blacklist, false), null, (k, v) => { }, (k, b) => { }, (m, b) => { }, (k, b) => { }));

    [Window("graylist")]
    static void Gray(Preview p) => p.Show(new GuiDialogEmcMissing(p.Api, Missing(p, EmcListKind.GrayList, false), null, (k, v) => { }, (k, b) => { }, (m, b) => { }, (k, b) => { }));

    [Window("notransmute")]
    static void NoTransmute(Preview p) => p.Show(new GuiDialogEmcMissing(p.Api, Missing(p, EmcListKind.NoTransmute, false), null, (k, v) => { }, (k, b) => { }, (m, b) => { }, (k, b) => { }));

    // ---- /emc contents ----

    static EmcContentsPacket Contents(Preview p)
    {
        Ve.World(p);
        string[] keys = { "i:game:bucket", "i:game:waterskin-pelt", "b:game:crock-burned-raw", "i:game:shield-woodmetal-gold", "i:game:clothes-nadiya-waist-miner-accessories", "b:game:chest-east", "i:game:arrow-flint", "i:vintagee:kleinstar-ein" };
        return new EmcContentsPacket
        {
            Keys = keys, Kinds = new byte[] { 0, 0, 0, 1, 1, 0, 1, 0 }, Modes = new byte[] { 1, 0, 2, 1, 0, 0, 2, 1 }, DefaultModes = new byte[] { 1, 1, 1, 1, 0, 0, 0, 1 },
            FromConfig = new[] { false, true, true, false, false, false, true, false }, Version = "1.29.21"
        };
    }

    [Window("contents")]
    static void ContentsList(Preview p) => p.Show(new GuiDialogEmcContents(p.Api, Contents(p), null, (k, m) => { }));

    [Window("contents-some-picked")]
    static void ContentsPicked(Preview p)
    {
        EmcContentsPacket packet = Contents(p);
        var d = p.Show(new GuiDialogEmcContents(p.Api, packet, null, (k, m) => { }));
        var picked = Ve.Get<HashSet<string>>(d, "selected");
        foreach (string k in packet.Keys.Take(3)) picked.Add(k);
        Ve.Do(d, "Compose");
    }

    [Window("contents-none")]
    static void ContentsNone(Preview p) => p.Show(new GuiDialogEmcContents(p.Api, new EmcContentsPacket { Version = "1.29.21" }, null, (k, m) => { }));
}
