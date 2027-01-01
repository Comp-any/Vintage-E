using System;
using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace VintageE
{
    /// <summary>
    /// A Power Flower goes on a wall or a ceiling. A player asked for it ("block rotation...so we can place it
    /// on a wall....or even ceeling(for deco ;p)"). Drawing happens in a player's game, which the test doesn't have; what
    /// it checks is which side a flower's plate is set to, that this is kept, that the game's wrench finds it, that a
    /// mesh is turned the right way for each side (the game's own mesh maths, which a server has too), and that the
    /// Compact Sun counts on the plate's side and nowhere else.
    /// </summary>
    public sealed class FlowerSideTests : VeTest
    {
        FlowerSideTests(Ctx c) : base(c) { }

        [QuickTest]
        static void FlowerPlatePlaced(Ctx c) => new FlowerSideTests(c).CheckFlowerPlatePlaced();

        void CheckFlowerPlatePlaced()
        {
            // Where the plate goes when it is placed: against the block whose side was clicked.
            BlockFacing For(BlockFacing clicked, bool offset) => BEPowerFlower.BaseFor(new BlockSelection { Position = new BlockPos(0, 100, 0), Face = clicked, DidOffset = offset });
            bool placing = For(BlockFacing.UP, true) == BlockFacing.DOWN && For(BlockFacing.DOWN, true) == BlockFacing.UP
                && For(BlockFacing.SOUTH, true) == BlockFacing.NORTH && For(BlockFacing.WEST, true) == BlockFacing.EAST
                && For(BlockFacing.NORTH, false) == BlockFacing.DOWN && BEPowerFlower.BaseFor(null) == BlockFacing.DOWN;
            Check(placing, "placed on the ground a flower stands as it always did; against a wall its plate goes on the wall, under a ceiling on the ceiling; placed into grass or snow it stands on the ground");
        }

        [QuickTest]
        static void FlowerModelTurnsToSide(Ctx c) => new FlowerSideTests(c).CheckFlowerModelTurnsToSide();

        void CheckFlowerModelTurnsToSide()
        {
            // The turn for each side, through the game's own mesh maths: the middle of the plate (bottom of the block)
            // must land on the middle of that side, and the top of the flower on the side across from it.
            string wrong = null;
            foreach (BlockFacing side in BlockFacing.ALLFACES)
            {
                // Two points and nothing else: the middle of the plate and the top of the flower.
                var mesh = new MeshData(4, 6, false, false, false, false);
                mesh.xyz[0] = 0.5f; mesh.xyz[1] = 0f; mesh.xyz[2] = 0.5f;
                mesh.xyz[3] = 0.5f; mesh.xyz[4] = 1f; mesh.xyz[5] = 0.5f;
                mesh.VerticesCount = 2;
                BEPowerFlower.Turn(mesh, side);
                Vec3f n = side.Normalf;
                float[] want = { 0.5f + n.X * 0.5f, 0.5f + n.Y * 0.5f, 0.5f + n.Z * 0.5f, 0.5f - n.X * 0.5f, 0.5f - n.Y * 0.5f, 0.5f - n.Z * 0.5f };
                for (int i = 0; i < 6; i++)
                {
                    if (Math.Abs(mesh.xyz[i] - want[i]) > 1e-3) { wrong = $"{side.Code}: plate at {mesh.xyz[0]:0.##},{mesh.xyz[1]:0.##},{mesh.xyz[2]:0.##}, top at {mesh.xyz[3]:0.##},{mesh.xyz[4]:0.##},{mesh.xyz[5]:0.##}"; break; }
                }
                if (wrong != null) break;
            }
            Check(wrong == null, "the model is turned so its plate lies on the side it was put on, for all six sides" + (wrong == null ? "" : " — wrong for " + wrong));
        }

        BEPowerFlower PlaceFlower(BlockPos at, out Block flowerBlock)
        {
            flowerBlock = sapi.World.GetBlock(new AssetLocation("vintagee", "powerflower-mk2"));
            if (flowerBlock == null) { Check(false, "a Power Flower MK2 exists to test with"); return null; }
            c.Set(flowerBlock, at);
            var flower = sapi.World.BlockAccessor.GetBlockEntity(at) as BEPowerFlower;
            if (flower == null) { Check(false, "a placed Power Flower has its block entity"); return null; }
            flower.SetOwner("vintagee-selftest-owner", "Self-test");
            return flower;
        }

        [LiveTest("FlowerSideTests: the wrench takes a Power Flower round all six sides")]
        static void WrenchTurnsFlower(Ctx c, BlockPos at) => new FlowerSideTests(c).CheckWrenchTurnsFlower(at);

        void CheckWrenchTurnsFlower(BlockPos at)
        {
            IBlockAccessor ba = sapi.World.BlockAccessor;
            BEPowerFlower flower = PlaceFlower(at, out Block flowerBlock);
            if (flower == null) return;
            // As before: on the ground, saved without a side.
            var plain = new TreeAttribute();
            flower.ToTreeAttributes(plain);
            bool startsDown = flower.Base == BlockFacing.DOWN && !plain.HasAttribute("vintageeBase");

            // The wrench's way in, as for the chest: all six sides in turn and back to the ground, owner and bank kept.
            flower.Stored = 123;
            IWrenchOrientable byWrench = flowerBlock.GetInterface<IWrenchOrientable>(sapi.World, at);
            var seen = new System.Collections.Generic.List<string>();
            for (int i = 0; i < 6; i++) { byWrench?.Rotate(null, new BlockSelection { Position = at, Face = BlockFacing.NORTH }, 1); seen.Add(flower.Base.Code); }
            bool round = seen.Distinct().Count() == 6 && flower.Base == BlockFacing.DOWN;
            byWrench?.Rotate(null, new BlockSelection { Position = at, Face = BlockFacing.NORTH }, -1);
            bool back = flower.Base == BlockFacing.UP;
            Check(startsDown && byWrench == flower && round && back && flower.Stored == 123 && flower.OwnerUid == "vintagee-selftest-owner",
                $"a flower starts on the ground, saved as before; the game's wrench finds it and takes its plate round all six sides ({string.Join(", ", seen)}) and back the other way, keeping its owner and what it holds");
            ba.SetBlock(0, at); // no flower goes on working beside the other tests
        }

        [LiveTest("FlowerSideTests: a Power Flower keeps its side")]
        static void FlowerSideIsSaved(Ctx c, BlockPos at) => new FlowerSideTests(c).CheckFlowerSideIsSaved(at);

        void CheckFlowerSideIsSaved(BlockPos at)
        {
            IBlockAccessor ba = sapi.World.BlockAccessor;
            BEPowerFlower flower = PlaceFlower(at, out Block flowerBlock);
            if (flower == null) return;
            // Kept: what the server saves and sends is read back on the same side.
            flower.SetBase(BlockFacing.EAST);
            var turned = new TreeAttribute();
            flower.ToTreeAttributes(turned);
            BlockPos above = at.UpCopy();
            c.Set(flowerBlock, above);
            var other = ba.GetBlockEntity(above) as BEPowerFlower;
            turned.SetInt("posx", above.X);
            turned.SetInt("posy", above.Y);
            turned.SetInt("posz", above.Z);
            other?.FromTreeAttributes(turned, sapi.World);
            var junk = new TreeAttribute();
            flower.ToTreeAttributes(junk);
            junk.SetString("vintageeBase", "sideways");
            junk.SetInt("posx", above.X);
            junk.SetInt("posy", above.Y);
            junk.SetInt("posz", above.Z);
            bool keptEast = turned.GetString("vintageeBase") == "east" && other != null && other.Base == BlockFacing.EAST;
            other?.FromTreeAttributes(junk, sapi.World);
            Check(keptEast && other.Base == BlockFacing.DOWN, "a flower on a wall is saved and read back on that wall, and a side that isn't one reads as the ground");
            ba.SetBlock(0, above);
            ba.SetBlock(0, at); // no flower goes on working beside the other tests
        }

        [LiveTest("FlowerSideTests: a Compact Sun counts against the flower's plate")]
        static void SunCountsAgainstPlate(Ctx c, BlockPos at) => new FlowerSideTests(c).CheckSunCountsAgainstPlate(at);

        void CheckSunCountsAgainstPlate(BlockPos at)
        {
            IBlockAccessor ba = sapi.World.BlockAccessor;
            Block sunBlock = sapi.World.GetBlock(new AssetLocation("vintagee", "compactsun"));
            BEPowerFlower flower = PlaceFlower(at, out Block flowerBlock);
            if (flower == null) return;
            // The Compact Sun counts against the plate, wherever that is, and nowhere else.
            if (mod.Config.Expansion && sunBlock is BlockCompactSun)
            {
                int bonus = BlockCompactSun.Bonus(sapi);
                string sunWrong = null;
                foreach (BlockFacing side in BlockFacing.ALLFACES)
                {
                    BlockPos sunPos = at.AddCopy(side);
                    Block was = ba.GetBlock(sunPos);
                    ba.SetBlock(sunBlock.Id, sunPos);
                    foreach (BlockFacing plate in BlockFacing.ALLFACES)
                    {
                        flower.SetBase(plate);
                        int got = flower.SunBonus, want = plate == side ? bonus : 1;
                        if (got != want) sunWrong ??= $"sun {side.Code}, plate {plate.Code}: ×{got}, expected ×{want}";
                    }
                    ba.SetBlock(was?.Id ?? 0, sunPos);
                }
                flower.SetBase(BlockFacing.UP);
                ba.SetBlock(sunBlock.Id, at.DownCopy());
                // The doctor looks at the block the asking player looks at, which their game sends along.
                var looking = new EmcDiagnoseRequestPacket { HasLookedAt = true, LookedAtX = at.X, LookedAtY = at.Y, LookedAtZ = at.Z, LookedAtDim = at.dimension };
                string text = EmcDiagnose.Run(mod, sapi, null, "en", "machine", "", null, looking).PlainText(sapi.World);
                ba.SetBlock(0, at.DownCopy());
                bool doctorSays = text.Contains(Vintagestory.API.Config.Lang.Get("vintagee:flower-base-down")) && text.Contains(Vintagestory.API.Config.Lang.Get("vintagee:flower-base-up")) && !text.Contains("diag-mach-flower-sun");
                Check(sunWrong == null, $"a Compact Sun multiplies a flower ×{bonus} only when it is against the flower's base plate, on any of the six sides" + (sunWrong == null ? "" : " — " + sunWrong));
                Check(doctorSays, "the doctor says when a Compact Sun is beside a flower but not against its base plate, and how to turn the flower" + (doctorSays ? "" : ": " + (text.Length > 300 ? text.Substring(0, 300) : text)));
            }
            ba.SetBlock(0, at); // no flower goes on working beside the other tests
        }

        [QuickTest]
        static void FlowerHelpNamesWrench(Ctx c) => new FlowerSideTests(c).CheckFlowerHelpNamesWrench();

        void CheckFlowerHelpNamesWrench()
        {
            Block flowerBlock = sapi.World.GetBlock(new AssetLocation("vintagee", "powerflower-mk2"));
            if (flowerBlock == null) { Check(false, "a Power Flower MK2 exists to test with"); return; }
            bool help = flowerBlock.Attributes?["turnInteractionHelp"].AsString(null) == "vintagee:blockhelp-turnflower"
                && Vintagestory.API.Config.Lang.HasTranslation("vintagee:blockhelp-turnflower", false, false)
                && BlockFacing.ALLFACES.All(f => Vintagestory.API.Config.Lang.HasTranslation("vintagee:flower-base-" + f.Code, false, false));
            Check(help, "a flower says in its help that a wrench moves its base plate, and every side has its words");
        }
    }
}
