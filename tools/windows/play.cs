// The windows a player sees while playing: the transmutation table and tablet, the gem's filter, the condenser, the matter furnace, the alchemical
// book, the player's own settings, and the two displays on the screen (EMC and the watch).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using VintageE;
using WindowPreview;

static class PlayWindows
{
    /// <summary>The mod's own system with values for everything in the made-up game, and what the player has and knows.</summary>
    static VintageEModSystem Mod(Preview p, decimal emc, params string[] known)
    {
        var things = Ve.World(p);
        var mod = new VintageEModSystem();
        var values = new Dictionary<CollectibleObject, double>();
        int n = 0;
        foreach (var kv in things.OrderBy(k => k.Key, StringComparer.Ordinal))
            values[kv.Value] = kv.Key.Contains("figurehead") || kv.Key.Contains("stainless") ? 0 : Math.Round(Math.Pow(1.9, n++ % 22) * 3.2, 2);
        foreach (var gone in values.Where(v => v.Value <= 0).Select(v => v.Key).ToList()) values.Remove(gone);
        mod.Emc.Replace(values);
        Preview.Set(mod, "ClientConfig", new VintageEClientConfig());
        Preview.Set(typeof(PlayerEmc), "clientEmc", emc);
        Preview.Set(typeof(PlayerEmc), "clientKnown", known);
        Preview.Set(typeof(PlayerEmc), "ClientHasEmc", true);
        p.System(mod);
        // How the mod's own blocks and windows find it (VintageEModSystem.Of)
        Preview.Set(mod, "Api", p.Api);
        Preview.Set(typeof(VintageEModSystem), "clientInstance", mod);
        return mod;
    }

    /// <summary>What the player carries: in the hand first.</summary>
    static InventoryGeneric Carry(Preview p, params ItemStack[] stacks)
    {
        InventoryGeneric inv = p.Slots(stacks);
        var hands = (Fake)(object)p.Api.World.Player.InventoryManager;
        hands.On("GetOwnInventory", a => (string)a[0] == GlobalConstants.hotBarInvClassName ? inv : null);
        hands.Is("ActiveHotbarSlot", inv[0]);
        return inv;
    }

    static T Thing<T>(Preview p, string code, string key = null) where T : Item, new()
    {
        var things = Ve.World(p);
        var loc = new AssetLocation(code);
        var item = new T { Code = loc, MaxStackSize = 1, Textures = new Dictionary<string, CompositeTexture>() };
        typeof(CollectibleObject).GetField("api", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(item, p.Api);
        things["i:" + code] = item;
        return item;
    }

    static string[] Everything(Preview p) => Ve.AllKeys(p).Where(k => !k.Contains("figurehead") && !k.Contains("stainless")).ToArray();

    // ---- the transmutation table and tablet ----

    [Window("table-new-player")]
    static void TableEmpty(Preview p) => p.Show(new GuiDialogTransmutation(p.Api, Mod(p, 0m), new BlockPos(10, 100, 10, 0)));

    [Window("table-some-known")]
    static void TableSome(Preview p) => p.Show(new GuiDialogTransmutation(p.Api, Mod(p, 1536.5m, "i:game:ingot-copper", "i:game:flint", "i:game:stick", "b:game:rock-granite", "i:vintagee:covalencedust-low", "b:game:planks-oak-hor"), new BlockPos(10, 100, 10, 0)));

    [Window("table-everything-known-rich")]
    static void TableAll(Preview p)
    {
        var mod = Mod(p, 98765432109876.54m);
        var keys = Everything(p).ToList();
        for (int i = 0; i < 90; i++) { Ve.Item(p, "manythings:thing-" + i.ToString("000"), "Thing number " + i); keys.Add("i:manythings:thing-" + i.ToString("000")); }
        Mod(p, 98765432109876.54m, keys.ToArray());
        p.Show(new GuiDialogTransmutation(p.Api, (VintageEModSystem)p.Api.ModLoader.GetModSystem("VintageE.VintageEModSystem") ?? mod, new BlockPos(10, 100, 10, 0)));
    }

    [Window("table-help-shown")]
    static void TableHelp(Preview p)
    {
        var d = p.Show(new GuiDialogTransmutation(p.Api, Mod(p, 1536.5m, "i:game:ingot-copper", "i:game:flint", "i:game:stick"), new BlockPos(10, 100, 10, 0)));
        Ve.Do(d, "OnHelpToggle");   // what the Help button does (it draws again a moment later: the preview runs that before the picture)
    }

    [Window("tablet-plain")]
    static void Tablet(Preview p)
    {
        var mod = Mod(p, 1536.5m, "i:game:ingot-copper", "i:game:flint", "i:game:stick");
        var tablet = new ItemStack(Thing<ItemTransmutationTablet>(p, "vintagee:transmutationtablet"));
        InventoryGeneric inv = Carry(p, tablet);
        p.Show(new GuiDialogTransmutation(p.Api, mod, null, inv[0]));
    }

    [Window("tablet-arcane-magnet-filter-mining")]
    static void TabletFull(Preview p)
    {
        var mod = Mod(p, 1536.5m, "i:game:ingot-copper", "i:game:flint", "i:game:stick");
        var tablet = new ItemStack(Thing<ItemArcaneTablet>(p, "vintagee:arcanetablet"));
        tablet.Attributes.SetItemstack(TabletMagnet.MagnetKey, Ve.Stack(p, "i:vintagee:trinket-blackholeband"));
        (tablet.Attributes as TreeAttribute)[TabletMagnet.FilterKey] = new StringArrayAttribute(new[] { "i:game:flint", "i:game:stick", "b:game:rock-granite" });
        tablet.Attributes.SetBool(TabletMagnet.ExcludeKey, true);
        tablet.Attributes.SetBool(TabletMining.Key, true);
        InventoryGeneric inv = Carry(p, tablet);
        var d = p.Show(new GuiDialogTransmutation(p.Api, mod, null, inv[0]));
        Ve.Do(d, "OnHelpToggle");   // what the Help button does (it draws again a moment later: the preview runs that before the picture)
    }

    // The same with the help folded away, as it is until Help is pressed: what the magnet says is short then.
    [Window("tablet-arcane-magnet-help-folded")]
    static void TabletFolded(Preview p)
    {
        var mod = Mod(p, 1536.5m, "i:game:ingot-copper", "i:game:flint", "i:game:stick");
        var tablet = new ItemStack(Thing<ItemArcaneTablet>(p, "vintagee:arcanetablet"));
        tablet.Attributes.SetItemstack(TabletMagnet.MagnetKey, Ve.Stack(p, "i:vintagee:trinket-blackholeband"));
        (tablet.Attributes as TreeAttribute)[TabletMagnet.FilterKey] = new StringArrayAttribute(new[] { "i:game:flint", "i:game:stick", "b:game:rock-granite" });
        tablet.Attributes.SetBool(TabletMagnet.ExcludeKey, true);
        tablet.Attributes.SetBool(TabletMining.Key, true);
        InventoryGeneric inv = Carry(p, tablet);
        p.Show(new GuiDialogTransmutation(p.Api, mod, null, inv[0]));
    }

    // ---- the Gem of Eternal Density's filter ----

    [Window("gem-filter-empty")]
    static void Gem(Preview p)
    {
        var mod = Mod(p, 100m);
        // The window closes by itself when no gem is held.
        var gem = Thing<ItemEmcTrinket>(p, "vintagee:trinket-gemofeternaldensity");
        Preview.Set(gem, "kind", "gemofeternaldensity");
        p.Api.World.Player.InventoryManager.ActiveHotbarSlot.Itemstack = new ItemStack(gem);
        p.Show(new GuiDialogGemFilter(p.Api, mod));
    }

    // ---- the Energy Condenser ----

    static BEEnergyCondenser Condenser(Preview p, decimal stored, string target, double incoming, int filled)
    {
        Mod(p, 100m);
        var be = new BEEnergyCondenser { Pos = new BlockPos(10, 100, 10, 0), Block = Ve.Block(p, "vintagee:energycondenser-mk2", null) };
        Preview.Set(be, "Api", p.Api);
        be.Inventory.LateInitialize("condenser-10/100/10", p.Api);
        be.Stored = stored;
        be.IncomingPerSecond = incoming;
        if (target != null) be.Inventory[BEEnergyCondenser.TargetSlot].Itemstack = Ve.Stack(p, target);
        for (int i = 1; i <= filled && target != null; i++) be.Inventory[i].Itemstack = Ve.Stack(p, target, 64);
        return be;
    }

    [Window("condenser-no-target")]
    static void CondenserEmpty(Preview p) { var be = Condenser(p, 0m, null, 0, 0); p.Show(new GuiDialogCondenser(Lang.Get("vintagee:block-energycondenser-mk2"), be.Inventory, be.Pos, p.Api, be)); }

    [Window("condenser-working")]
    static void CondenserWorking(Preview p) { var be = Condenser(p, 61.5m, "i:game:ingot-gold", 12.5, 7); p.Show(new GuiDialogCondenser(Lang.Get("vintagee:block-energycondenser-mk2"), be.Inventory, be.Pos, p.Api, be)); }

    [Window("condenser-hint-slot")]
    static void CondenserHint(Preview p) { var be = Condenser(p, 61.5m, "i:game:ingot-gold", 12.5, 7); var d = new GuiDialogCondenser(Lang.Get("vintagee:block-energycondenser-mk2"), be.Inventory, be.Pos, p.Api, be); p.Show(d); Ve.HintWith(p, d, "copied"); }

    [Window("condenser-full-big-numbers")]
    static void CondenserFull(Preview p) { var be = Condenser(p, 98765432109876.54m, "i:game:shield-woodmetal-gold", 1234567.8, 40); p.Show(new GuiDialogCondenser(Lang.Get("vintagee:block-energycondenser-mk2"), be.Inventory, be.Pos, p.Api, be)); }

    // ---- the matter furnace: the game's firepit window with the mode button on it ----

    static void Furnace(Preview p, bool heating, bool burning)
    {
        Mod(p, 100m);
        var be = new BEMatterFurnace { Pos = new BlockPos(10, 100, 10, 0), Block = Ve.Block(p, "vintagee:matterfurnace-dark", null) };
        Preview.Set(be, "Api", p.Api);
        be.Inventory.LateInitialize("smelting-10/100/10", p.Api);
        if (burning)
        {
            be.Inventory[0].Itemstack = Ve.Stack(p, "i:game:charcoal", 12);
            be.Inventory[1].Itemstack = Ve.Stack(p, "i:game:nugget-nativecopper", 20);
            be.Inventory[2].Itemstack = Ve.Stack(p, "i:game:ingot-copper", 3);
        }
        if (heating) Preview.Set(be, "HeatingMode", true);
        var tree = new SyncedTreeAttribute();
        typeof(Vintagestory.GameContent.BlockEntityFirepit).GetMethod("SetDialogValues", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(be, new object[] { tree });
        if (burning) { tree.SetFloat("furnaceTemperature", 1100); tree.SetFloat("oreTemperature", 640); tree.SetFloat("fuelBurnTime", 31); tree.SetFloat("maxFuelBurnTime", 40); tree.SetFloat("oreCookingTime", 12); tree.SetFloat("maxOreCookingTime", 30); }
        p.Show(new GuiDialogMatterFurnace(Lang.Get("vintagee:block-matterfurnace-dark"), be.Inventory, be.Pos, tree, p.Api, be));
    }

    [Window("furnace-cold")]
    static void FurnaceCold(Preview p) => Furnace(p, false, false);

    [Window("furnace-burning-heating-mode")]
    static void FurnaceHot(Preview p) => Furnace(p, true, true);

    // ---- the player's own settings (.vintagee) ----

    [Window("my-settings")]
    static void MySettings(Preview p) => p.Show(new GuiDialogClientSettings(p.Api, Mod(p, 100m)));

    // The hints: a few short rows each.
    static void SettingsHint(Preview p, string words) { var d = new GuiDialogClientSettings(p.Api, Mod(p, 100m)); p.Show(d); Ve.HintWith(p, d, words); }

    [Window("my-settings-hint-look")]
    static void MySettingsLook(Preview p) => SettingsHint(p, "server's default");

    [Window("my-settings-hint-switch")]
    static void MySettingsSwitch(Preview p) => SettingsHint(p, "New and Original looks can");

    [Window("my-settings-hint-emc")]
    static void MySettingsEmc(Preview p) => SettingsHint(p, "last ten seconds");

    [Window("my-settings-hint-saved")]
    static void MySettingsSaved(Preview p) => SettingsHint(p, "this computer only");

    // ---- the alchemical book ----

    static GuiDialogAlchemicalBook Book(Preview p, AlchemicalBookStatePacket state)
    {
        var mod = Mod(p, 100m);
        // The player stands somewhere with the book in the hand.
        p.Player.Pos.SetPos(100, 110, -200);
        p.Api.World.Player.InventoryManager.ActiveHotbarSlot.Itemstack = new ItemStack(Thing<ItemAlchemicalBook>(p, "vintagee:alchemicalbook-basic"));
        var d = (GuiDialogAlchemicalBook)Activator.CreateInstance(typeof(GuiDialogAlchemicalBook), BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { p.Api, mod }, null);
        Preview.Set(d, "state", state);
        Ve.Do(d, "Compose");
        return p.Show(d);
    }

    [Window("book-empty")]
    static void BookEmpty(Preview p) => Book(p, new AlchemicalBookStatePacket { PerBlock = 0.5, Emc = 1536.5m, BoundTo = "Previewer" });

    [Window("book-places")]
    static void BookPlaces(Preview p) => Book(p, new AlchemicalBookStatePacket
    {
        Names = new[] { "Home", "The copper mine past the big lake", "Trader (clothes)", "A place whose name is as long as a name is allowed to be, and then some more", "Ruin", "North base", "South base", "Island", "Bees", "Resin trees" },
        X = new double[] { 0, 1250.5, -340, 512000, 12, 0, 0, 77, -3, 9 }, Y = new double[] { 110, 64, 120, 3, 100, 100, 100, 100, 100, 100 }, Z = new double[] { 0, -780, 2210.5, -512000, 5, -4000, 4000, 12, 1, 2 },
        Dim = new[] { 0, 0, 0, 0, 2, 0, 0, 0, 0, 0 }, HasBack = true, BackX = 100, BackY = 110, BackZ = -200, PerBlock = 0.5, Emc = 1536.5m, BoundTo = "Previewer",
        Message = "You don't have enough EMC to go there: it costs 512,345.5 and you have 1,536.5.", MessageIsError = true
    });

    [Window("book-storm")]
    static void BookStorm(Preview p) => Book(p, new AlchemicalBookStatePacket { Names = new[] { "Home", "Mine" }, X = new double[] { 0, 1250 }, Y = new double[] { 110, 64 }, Z = new double[] { 0, -780 }, Dim = new[] { 0, 0 }, PerBlock = 0.5, Emc = 98765432109876.54m, Storm = true, Message = "Saved Mine." });

    // ---- on the screen while playing ----

    [Window("screen-emc")]
    static void EmcOnScreen(Preview p)
    {
        var hud = new HudEmcDisplay(p.Api, Mod(p, 1536.5m));
        hud.Update(true);
        p.Show(hud);
    }

    [Window("screen-emc-big-number")]
    static void EmcOnScreenBig(Preview p)
    {
        var mod = Mod(p, 98765432109876.54m);
        mod.ClientConfig.EmcHudPosition = "TopRight";
        mod.ClientConfig.EmcHudOffsetX = -10;
        var hud = new HudEmcDisplay(p.Api, mod);
        hud.Update(true);
        p.Show(hud);
    }

    // What comes in and what goes out a second: the display works it out from what it saw, so it is shown what it "saw" before.
    static HudEmcDisplay EmcMoving(Preview p, decimal now, decimal fiveSecondsAgo, string position)
    {
        var mod = Mod(p, now);
        mod.ClientConfig.EmcHudPosition = position;
        if (position.EndsWith("Right")) mod.ClientConfig.EmcHudOffsetX = -10;
        var hud = new HudEmcDisplay(p.Api, mod);
        Ve.Get<EmcRate>(hud, "rate").Add(-5, fiveSecondsAgo);
        hud.Update(true);
        return hud;
    }

    [Window("screen-emc-rising")]
    static void EmcRising(Preview p) => p.Show(EmcMoving(p, 1536.5m, 1474m, "TopLeft"));

    [Window("screen-emc-falling-right")]
    static void EmcFalling(Preview p) => p.Show(EmcMoving(p, 98765432109876.54m, 98765438282715.54m, "TopRight"));

    [Window("screen-emc-rising-middle")]
    static void EmcRisingMiddle(Preview p) => p.Show(EmcMoving(p, 20480m, 20000m, "TopCenter"));

    [Window("screen-watch")]
    static void WatchOnScreen(Preview p)
    {
        var mod = Mod(p, 100m);
        Ve.Item(p, "vintagee:trinket-watchofflowingtime", null);
        Preview.Set(mod, "ClientWatchModifier", 540f);
        var hud = new HudWatchIndicator(p.Api, mod);
        hud.Update(true);
        p.Show(hud);
    }
}
