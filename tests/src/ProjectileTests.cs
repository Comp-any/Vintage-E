using System;
using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace VintageE
{
    /// <summary>Projectiles fired straight down: a lens charge on gravel, water, and a fireball on stone and on planks.</summary>
    public sealed class ProjectileTests : VeTest
    {
        /// <summary>Seconds (as the server runs) after which a shot has landed and done what it does.</summary>
        const int Landed = 4;

        readonly IBlockAccessor ba;
        readonly Block stone; // (natural rock falls when nothing is around it)

        ProjectileTests(Ctx c) : base(c)
        {
            ba = sapi.World.BlockAccessor;
            stone = sapi.World.GetBlock(new AssetLocation("game:cobblestone-granite"));
        }

        [LiveTest("ProjectileTests: a lens charge on gravel", Seconds = 10, Big = true)]
        static void LensChargeBreaksGravel(Ctx c, BlockPos at) => new ProjectileTests(c).CheckLens(at);
        [LiveTest("ProjectileTests: a water shot lands", Seconds = 10)]
        static void WaterShotLands(Ctx c, BlockPos at) => new ProjectileTests(c).CheckWater(at);
        [LiveTest("ProjectileTests: a fireball lands on stone", Seconds = 10)]
        static void FireballLandsOnStone(Ctx c, BlockPos at) => new ProjectileTests(c).CheckFireball(at);
        [LiveTest("ProjectileTests: a fireball on planks", Seconds = 10)]
        static void FireballLightsPlanks(Ctx c, BlockPos at) => new ProjectileTests(c).CheckFireOnWood(at);

        /// <summary>Goes on after the time a shot has, whatever became of it.</summary>
        void WhenLanded(string what, Action done, Action then) => Until(Landed, () => false, what, done, () => { then(); done(); });

        void CheckLens(BlockPos at)
        {
            Action done = Hold("the lens charge");
            // Ground of its own, deeper and wider than the blast reaches.
            int lensY = at.Y;
            for (int dx = -7; dx <= 7; dx++)
                for (int dy = 1; dy <= 7; dy++)
                    for (int dz = -7; dz <= 7; dz++)
                        c.Set(stone, at.AddCopy(dx, -dy, dz));
            // Clear the way down (trees, bushes), so the charge reaches the ground it's counted at.
            for (int dy = 0; dy < 16; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    for (int dz = -1; dz <= 1; dz++)
                        ba.SetBlock(0, new BlockPos(at.X + dx, lensY + dy, at.Z + dz));
            // The ground it lands on is gravel, the stuff the game's blasts break least: where the test site
            // happened to be gravel the smallest charge broke nothing (seen in three runs), because the blast started
            // in the air above the block that was hit. It starts in that block now.
            Block lensGravel = sapi.World.GetBlock(new AssetLocation("game:gravel-granite"));
            if (lensGravel != null && lensGravel.BlockId != 0)
                for (int dy = 1; dy <= 2; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dz = -1; dz <= 1; dz++)
                            c.Set(lensGravel, new BlockPos(at.X + dx, lensY - dy, at.Z + dz));
            // Nothing in the way: a creature wandering through the column set the charge off in mid-air, too
            // high to break the ground counted (seen twice, in random worlds).
            Vec3d lensFrom = new Vec3d(at.X + 0.5, lensY + 12, at.Z + 0.5);
            foreach (Entity creature in sapi.World.GetEntitiesAround(lensFrom.AddCopy(0, -6, 0), 4, 9, en => !(en is EntityPlayer) && !(en is EntityVintageEProjectile)))
                creature.Die(EnumDespawnReason.Removed);
            EntityVintageEProjectile.LastLensEnd = null;
            var lens = Fire("lens", lensFrom, p => p.Radius = 4);
            BlockPos lensTarget = new BlockPos(at.X, lensY - 1, at.Z);
            int solidBefore = CountSolid(lensTarget, 2);
            bool lensInWater = ba.GetBlock(lensTarget.UpCopy(), BlockLayersAccess.Fluid)?.IsLiquid() == true;
            // What this charge did is read in the tick it ends: another test may fire one too.
            string lensEnd = null;
            long watch = 0;
            watch = sapi.Event.RegisterGameTickListener(_ =>
            {
                if (lens != null && lens.Alive) return;
                lensEnd = EntityVintageEProjectile.LastLensEnd ?? "no record";
                sapi.Event.UnregisterGameTickListener(watch);
            }, 1);

            WhenLanded("the lens charge", done, () =>
            {
                if (lensEnd == null) { lensEnd = "no record"; sapi.Event.UnregisterGameTickListener(watch); }
                Check(lens == null || !lens.Alive, "lens charge hit the ground and is gone");
                int solidAfter = CountSolid(lensTarget, 2);
                bool hitCreature = lensEnd.StartsWith("hit creature", StringComparison.Ordinal);
                if (lensInWater || lensEnd.StartsWith("fizzled", StringComparison.Ordinal)) Line($"  lens landed in water (fizzles there, like ProjectE's): {solidBefore} -> {solidAfter} solid ({lensEnd})");
                else if (hitCreature && solidAfter == solidBefore) Line($"  lens went off on a creature on the way down ({lensEnd}), above the ground counted: {solidBefore} -> {solidAfter} solid");
                else Check(solidAfter < solidBefore, $"lens explosion broke blocks, on gravel ({solidBefore} -> {solidAfter} solid around the impact; the charge {lensEnd})");
            });
        }

        void CheckWater(BlockPos at)
        {
            Action done = Hold("the water shot");
            // A basin: the water flows, and firepits (other tests' too) go out in water.
            BlockPos floor = at.AddCopy(0, -2, 0);
            for (int dx = -2; dx <= 2; dx++)
                for (int dz = -2; dz <= 2; dz++)
                    for (int dy = 0; dy <= 2; dy++)
                        if (dy == 0 || Math.Abs(dx) == 2 || Math.Abs(dz) == 2) c.Set(stone, floor.AddCopy(dx, dy, dz));
            var water = Fire("water", at.ToVec3d().Add(0.5, 4, 0.5), null);
            WhenLanded("the water shot", done, () =>
            {
                Check(water == null || !water.Alive, "water shot landed");
                Block placed = ba.GetBlock(floor.UpCopy(), BlockLayersAccess.Fluid);
                Line("  fluid where the water shot landed: " + (placed?.Code?.ToString() ?? "none"));
                for (int dx = -1; dx <= 1; dx++)
                    for (int dz = -1; dz <= 1; dz++)
                        for (int dy = 1; dy <= 2; dy++) ba.SetBlock(0, floor.AddCopy(dx, dy, dz), BlockLayersAccess.Fluid);
            });
        }

        void CheckFireball(BlockPos at)
        {
            Action done = Hold("the fireball");
            Floor(at.AddCopy(0, -2, 0));
            var fire = Fire("fire", at.ToVec3d().Add(0.5, 4, 0.5), null);
            WhenLanded("the fireball", done, () =>
            {
                Check(fire == null || !fire.Alive, "fireball landed");
            });
        }

        void Floor(BlockPos middle)
        {
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++) c.Set(stone, middle.AddCopy(dx, 0, dz));
        }

        // A fireball sets what burns alight. A plank block in the open, with a fireball dropped on it.
        void CheckFireOnWood(BlockPos at)
        {
            Action done = Hold("the fireball on planks");
            Floor(at.AddCopy(0, -2, 0));
            BlockPos woodPos = at.AddCopy(0, -1, 0);
            Block planks = sapi.World.GetBlock(new AssetLocation("game:planks-oak-ud"));
            Check(planks != null, "game:planks-oak-ud exists");
            if (planks != null) c.Set(planks, woodPos);
            Fire("fire", at.ToVec3d().Add(0.5, 4, 0.5), null);
            WhenLanded("the fireball on planks", done, () =>
            {
                Block onTop = sapi.World.BlockAccessor.GetBlock(woodPos.UpCopy());
                // Rain and snow put the game's fire out within seconds (each run is a new world with its own
                // weather), so with precipitation there a missing fire says nothing about the fireball.
                float falling = 0;
                try { falling = sapi.World.BlockAccessor.GetClimateAt(woodPos, EnumGetClimateMode.NowValues)?.Rainfall ?? 0; } catch { }
                if (onTop?.Code?.Path != "fire" && falling > 0.04f) Line($"  fireball on planks: no fire after 4 s, but it is raining or snowing there ({falling:0.##}), which puts fire out: not judged");
                else Check(onTop?.Code?.Path == "fire", $"fireball set the planks alight ({onTop?.Code?.ToString() ?? "nothing"} on top, precipitation {falling:0.##})");
            });
        }

        int CountSolid(BlockPos center, int r)
        {
            int n = 0;
            for (int dx = -r; dx <= r; dx++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dz = -r; dz <= r; dz++)
                        if (sapi.World.BlockAccessor.GetBlock(center.AddCopy(dx, dy, dz))?.Id > 0) n++;
            return n;
        }
    }
}
