using System;
using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;

namespace VintageE
{
    /// <summary>The looks (Original with ProjectE's textures, New with models): what the server tells players, and each applied to copies of the blocks and items.</summary>
    public sealed class LookTests : VeTest
    {
        LookTests(Ctx c) : base(c) { }

        [QuickTest] static void LookSettingReachesPlayers(Ctx c) => new LookTests(c).CheckLookSettingReachesPlayers();
        [QuickTest] static void LookFilesAreThere(Ctx c) => new LookTests(c).CheckLookFilesAreThere();
        [QuickTest] static void LookHooksAreThere(Ctx c) => new LookTests(c).CheckLookHooksAreThere();
        [QuickTest] static void NewLookOnCopies(Ctx c) => new LookTests(c).CheckNewLookOnCopies();
        [QuickTest] static void OriginalLookOnCopies(Ctx c) => new LookTests(c).CheckOriginalLookOnCopies();
        [QuickTest] static void RingsLightUp(Ctx c) => new LookTests(c).CheckRingsLightUp();

        void CheckLookSettingReachesPlayers()
        {
            Line("Look: players get " + mod.ActiveLook + " unless they pick their own; ProjectE sounds " + (mod.Config.ProjectESounds ? "on" : "off"));
            Check(sapi.World.Config.GetString(VintageEModSystem.WorldLookKey, null) == ProjectELook.NormalizeLook(mod.Config.Look),
                "players are told the server's default look through the world settings: " + sapi.World.Config.GetString(VintageEModSystem.WorldLookKey, null));
            Check(sapi.World.GetItem(new AssetLocation("vintagee:trinket-zeroring"))?.Shape == null && mod.LookResult == null,
                "the server sends Vintage-E's own blocks and items (each player's game applies their look)");
            foreach (string s in new[] { PESounds.Charge, PESounds.Uncharge, PESounds.Heal, PESounds.Destruct, PESounds.Power, PESounds.Transmute, PESounds.WaterMagic, PESounds.WindMagic })
            {
                Check(sapi.Assets.Exists(PESounds.Location(s).WithPathAppendixOnce(".ogg")), "ProjectE sound " + s + " is there");
            }
            Check(PESounds.On(sapi.World) == mod.Config.ProjectESounds, "ProjectE sounds follow the setting");
            Check(ProjectELook.NormalizeLook("original") == "Original" && ProjectELook.NormalizeLook("NEW") == "New" && ProjectELook.NormalizeLook("middle") == "Middle" && ProjectELook.NormalizeLook("auto") == "New" && new VintageEConfig().Look == "New",
                "the Look setting accepts its three looks, and New is the default");
        }

        void CheckLookFilesAreThere()
        {
            // Both looks' maps, whichever is in use: every texture and model they name is there (the game's own textures
            // can't be seen by a dedicated server; the server test checks those against the game client).
            foreach (string other in new[] { ProjectELook.LookOriginal, ProjectELook.LookNew })
            {
                ProjectELook.Result dry = ProjectELook.Apply(sapi, sapi.Logger, other, true);
                Check(dry.MissingFiles.Count == 0, $"{other} look: every texture it names is there" + (dry.MissingFiles.Count == 0 ? "" : ": missing " + string.Join(", ", dry.MissingFiles)));
                Check(dry.MissingShapes.Count == 0, $"{other} look: every model it names is there" + (dry.MissingShapes.Count == 0 ? "" : ": missing " + string.Join(", ", dry.MissingShapes)));
                if (other == ProjectELook.LookNew) Check(dry.Models >= 50, $"New look: {dry.Models} blocks and items get a model");
            }
        }

        void CheckLookHooksAreThere()
        {
            // Players' games apply their look as the game loads shapes: the methods patched for that are there, with the
            // parameter names the patch binds to (the same game library runs the server).
            Type stm = HarmonyLib.AccessTools.TypeByName("Vintagestory.Client.NoObf.ShapeTesselatorManager");
            foreach (var (name, param) in new[] { ("LoadBlockShapes", "blocks"), ("LoadItemShapes", "items") })
            {
                var m = stm == null ? null : HarmonyLib.AccessTools.GetDeclaredMethods(stm).FirstOrDefault(x => x.Name == name);
                Check(m != null && m.GetParameters().Any(pi => pi.Name == param), $"the game's {name}({param}) is there for the look to hook into");
            }
            Check(stm != null && HarmonyLib.AccessTools.Field(stm, "game") != null, "the shape loader tells a player's game from a server (its game field)");
        }

        /// <summary>Look = New: blocks and items really got their models, textures and transforms.</summary>
        void CheckNewLookOnCopies()
        {
            ProjectELook.Result r = VintageETests.Looks.TryGetValue(ProjectELook.LookNew, out var rn) ? rn : null;
            Check(r != null && r.Models >= 50, $"New look applied (to copies) ({r?.Models ?? 0} models, {r?.Textures ?? 0} textures)");
            if (r == null) return;
            Check(r.Problems.Count == 0, "New look: nothing failed to apply" + (r.Problems.Count == 0 ? "" : ": " + string.Join("; ", r.Problems.Take(5))));
            string Got(string key) => r.Swapped.TryGetValue(key, out string v) ? v : null;
            void Expect(string key, string want, string what) => Check(Got(key) == want, what + ": " + (Got(key) ?? "unchanged"));

            CollectibleObject Obj(string code) => r.Objects?.GetValueOrDefault(code);
            Item zero = Obj("vintagee:trinket-zeroring") as Item;
            Check(zero?.Shape?.Base?.ToString() == "vintagee:newlook/item/ring", "Zero Ring has the ring model: " + zero?.Shape?.Base);
            Expect("vintagee:trinket-zeroring#gem", "game:block/stone/gem/aquamarine", "Zero Ring's gem is the game's aquamarine");
            Expect("vintagee:trinket-zeroring#metal", "game:block/metal/plate/silver", "Zero Ring's band is the game's silver");
            Check(Got("vintagee:trinket-zeroring#keptall") == "yes", "Zero Ring keeps its own texture for wearing");
            Check(Got("vintagee:trinket-zeroring#guirotx") == "150", "Zero Ring is turned over like the game's gems in the inventory: " + Got("vintagee:trinket-zeroring#guirotx"));
            Item star = Obj("vintagee:kleinstar-omega") as Item;
            Check(star?.Shape?.Base?.ToString() == "vintagee:newlook/item/star", "Klein Star Omega has the star model");
            Block collector = Obj("vintagee:energycollector-mk3") as Block;
            Check(collector?.DrawType == Vintagestory.API.Client.EnumDrawType.JSON && collector.Shape?.Base?.ToString() == "vintagee:newlook/block/energycollector",
                "collector MK3 is drawn from its model: " + collector?.DrawType + " " + collector?.Shape?.Base);
            Expect("vintagee:energycollector-mk3#glow", "game:block/stone/gem/ruby", "collector MK3's crystal is a ruby");
            Block table = Obj("vintagee:transmutationtable") as Block;
            Check(table?.Shape?.Base?.ToString() == "vintagee:newlook/block/transmutationtable", "transmutation table has the new model");
            Block furnace = Obj("vintagee:furnace-red-lit") as Block;
            Check(furnace?.Shape?.Base?.ToString() == "vintagee:newlook/block/furnace-lit", "lit red matter furnace has the lit fire pit model");
            Expect("vintagee:furnace-red-lit#body", "vintagee:newlook/material/redmatter", "red matter furnace burns red matter");
            Block mblock = Obj("vintagee:matterblock-dark") as Block;
            Check(mblock?.DrawType == Vintagestory.API.Client.EnumDrawType.Cube, "matter blocks stay cubes");
            string pickHead = r.Swapped.Where(kv => kv.Key.StartsWith("vintagee:") && kv.Key.Contains("dark") && kv.Key.Contains("pickaxe#")).Select(kv => kv.Value).FirstOrDefault();
            Check(pickHead == "vintagee:newlook/material/darkmatter", "dark matter pickaxe head uses the new dark matter: " + pickHead);
            Check(Got("vintagee:alchemicalbag-red#linen") == "game:block/cloth/linen/red", "red alchemical bag is the game's red linen: " + Got("vintagee:alchemicalbag-red#linen"));
            Check(Got("vintagee:projectile-fire#shape") == null, "projectiles keep Vintage-E's look");
            // Outlines fit the models; collision is the same in every look.
            Block torch = Obj("vintagee:interdictiontorch") as Block;
            Block realTorch = sapi.World.GetBlock(new AssetLocation("vintagee:interdictiontorch"));
            Check(torch?.SelectionBoxes?.Length == 1 && Math.Abs(torch.SelectionBoxes[0].Y2 - 14.75f / 16) < 0.01f && Math.Abs(torch.SelectionBoxes[0].X1 - 4.5f / 16) < 0.01f,
                "the interdiction torch's outline fits its model: " + torch?.SelectionBoxes?.FirstOrDefault());
            Check(torch?.CollisionBoxes?.FirstOrDefault()?.Y2 == realTorch?.CollisionBoxes?.FirstOrDefault()?.Y2, "the torch's collision box is unchanged");
            Block chest = Obj("vintagee:alchemicalchest") as Block;
            Check(chest?.SelectionBoxes?.FirstOrDefault()?.Y2 < 0.9f, "the alchemical chest's outline fits its lid: " + chest?.SelectionBoxes?.FirstOrDefault());
        }

        void CheckOriginalLookOnCopies()
        {
            // Original, as a player's game applies it (here to copies made at start-up).
            ProjectELook.Result r = VintageETests.Looks.TryGetValue(ProjectELook.LookOriginal, out var ro) ? ro : null;
            Check(r != null && r.Textures > 60, $"Original look: ProjectE textures swapped ({r?.Textures ?? 0} textures, {r?.Collectibles ?? 0} blocks/items, {r?.Entities ?? 0} entity types)");
            if (r == null) return;
            Check(r.MissingFiles.Count == 0, "every ProjectE texture in the swap list is there" + (r.MissingFiles.Count == 0 ? "" : ": missing " + string.Join(", ", r.MissingFiles)));
            // A dedicated server frees block/item textures once they're sent to players, so check what the swap recorded.
            string Got(string key) => r.Swapped.TryGetValue(key, out string v) ? v : null;
            void Expect(string key, string want, string what) => Check(Got(key) == want, what + ": " + (Got(key) ?? "unchanged"));

            Expect("vintagee:trinket-zeroring#all", "vintagee:projecte/item/rings/zero_off", "Zero Ring uses ProjectE's texture");
            Expect("vintagee:energycollector-mk2#up", "vintagee:projecte/block/collectors/top_2", "collector MK2 top is ProjectE's");
            Expect("vintagee:energycollector-mk2#north", "vintagee:projecte/block/collectors/front", "collector front is ProjectE's");
            Expect("vintagee:energycollector-mk2#east", "vintagee:projecte/block/collectors/other", "collector sides are ProjectE's plain face");
            Expect("vintagee:energycollector-mk2#down", "vintagee:projecte/block/collectors/other", "collector underside is ProjectE's plain face");
            Expect("vintagee:energycondenser-mk2#down", "vintagee:projecte/derived/condenser_mk2-bottom", "condenser MK2 underside is cut from ProjectE's chest texture");
            Expect("vintagee:energycondenser-mk1#up", "vintagee:projecte/derived/condenser_mk1-top", "condenser MK1 top is cut from ProjectE's chest texture");
            Expect("vintagee:transmutationtable#top", "vintagee:projecte/block/transmutation_stone/top", "transmutation table top is ProjectE's");
            Expect("vintagee:interdictiontorch#glow", "vintagee:projecte/derived/interdiction_torch-glow", "interdiction torch flame is ProjectE's");
            Expect("vintagee:alchemicalbag-red#sprite", "vintagee:projecte/item/alchemy_bags/red", "red alchemical bag is ProjectE's flat bag");
            Item bag = r.Objects?.GetValueOrDefault("vintagee:alchemicalbag-red") as Item;
            Check(bag != null && bag.Shape == null, "red alchemical bag has no sack model");
            string pickHead = r.Swapped.Where(kv => kv.Key.StartsWith("vintagee:") && kv.Key.Contains("dark") && kv.Key.Contains("pickaxe#")).Select(kv => kv.Value).FirstOrDefault();
            Check(pickHead == "vintagee:projecte/block/dark_matter_block", "dark matter pickaxe head is ProjectE's dark matter: " + pickHead);
            Expect("vintagee:projectile-fire#orb", "vintagee:projecte/entity/fireball", "fireball uses ProjectE's sprite");
            Expect("vintagee:projectile-fire#shape", "vintagee:entity/projectile-sprite", "fireball is drawn whole");
            Check(Got("vintagee:projectile-arrow#shape") == null && Got("vintagee:projectile-arrow#orb") == null, "smite arrows (no ProjectE texture) keep their own look");
            Check(Got("vintagee:kleinstar-omega#all") == null, "Klein Stars (already ProjectE's art) are left alone");
        }

        void CheckRingsLightUp()
        {
            ProjectELook.Result r = VintageETests.Looks.TryGetValue(ProjectELook.LookOriginal, out var ro) ? ro : null;
            Check(r != null, "the Original look was applied to copies at start-up");
            if (r == null) return;
            string Got(string key) => r.Swapped.TryGetValue(key, out string v) ? v : null;
            bool Tex(string path) => sapi.Assets.Exists(new AssetLocation(path).WithPathPrefixOnce("textures/").WithPathAppendixOnce(".png"));

            // The looks rings switch to while rendering (worked out on the client from the texture it received).
            AssetLocation Look(Item item, int mode, bool on)
            {
                var stack = new ItemStack(item);
                stack.Attributes.SetInt(ItemEmcTrinket.ModeKey, mode);
                if (on) stack.Attributes.SetBool(ItemEmcTrinket.ActiveKey, true);
                string tex = Got(item?.Code + "#all");
                return tex == null ? null : ProjectELook.TrinketLook(item as ItemEmcTrinket, stack, new AssetLocation(tex));
            }
            Item zero = sapi.World.GetItem(new AssetLocation("vintagee:trinket-zeroring"));
            Item arcana = sapi.World.GetItem(new AssetLocation("vintagee:trinket-ringofarcana"));
            Item gale = sapi.World.GetItem(new AssetLocation("vintagee:trinket-swiftwolfsrendinggale"));
            Check(Look(zero, 0, false) == null, "Zero Ring switched off keeps its texture");
            AssetLocation look = Look(zero, 0, true);
            Check(look?.ToString() == "vintagee:projecte/item/rings/zero_on" && Tex(look.ToString()), "Zero Ring switched on lights up: " + look);
            look = Look(arcana, 2, true);
            Check(look?.ToString() == "vintagee:projecte/item/rings/arcana_2_on" && Tex(look.ToString()), "Ring of Arcana shows its mode: " + look);
            look = Look(gale, 2, true); // shield only
            Check(look?.ToString() == "vintagee:projecte/item/rings/swrg_on3" && Tex(look.ToString()), "Swiftwolf's shield mode shows ProjectE's shield look: " + look);
            int lit = 0;
            foreach (Item t in sapi.World.Collectibles.OfType<ItemEmcTrinket>())
            {
                for (int mode = 0; mode < 4; mode++)
                {
                    look = Look(t, mode, true);
                    if (look == null) continue;
                    lit++;
                    if (!Tex(look.ToString())) Check(false, $"{t.Code} switched-on texture {look} is there");
                }
            }
            Check(lit > 20, $"switched-on looks found for the rings and stones ({lit})");
        }
    }
}
