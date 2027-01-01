using System;
using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace VintageE
{
    /// <summary>
    /// Weather from shots: a water shot quenching lava and bringing rain, a lava shot drying water and stopping it, and
    /// a thunderstorm. The weather is the whole world's, so it is all one test.
    /// </summary>
    public sealed class WeatherTests : VeTest
    {
        WeatherTests(Ctx c) : base(c) { }

        [LiveTest("WeatherTests: water and lava shots into the sky", Big = true)]
        static void ShotsChangeWeather(Ctx c, BlockPos at) => new WeatherTests(c).CheckShotsChangeWeather(at);

        void CheckShotsChangeWeather(BlockPos at)
        {
            Action done = Hold("the weather shots");
            // The rain puts out furnaces and fires that other tests look at, so it comes as late as it can.
            Until(60, () => false, "waiting before the weather shots", done, () => WeatherShots(at, done));
        }

        void WeatherShots(BlockPos at, Action done)
        {
            IBlockAccessor ba = sapi.World.BlockAccessor;
            BlockPos wp = Pad(at, 7, 4); // a big place: nothing is above it, the shots go up into the sky
            Block lava = sapi.World.GetBlock(new AssetLocation("game:lava-still-7"));
            Block water = sapi.World.GetBlock(new AssetLocation("game:water-still-7"));
            BlockPos lavaPos = wp.AddCopy(3, 0, 3), waterPos = wp.AddCopy(6, 0, 6);
            if (lava == null || water == null) { Check(false, "lava and water blocks exist"); done(); return; }
            ba.SetBlock(lava.Id, lavaPos, BlockLayersAccess.Fluid);
            // Open sky above both shots (a mountain or tree overhead would catch them).
            foreach (BlockPos col in new[] { wp.AddCopy(1, 0, 3), wp.AddCopy(4, 0, 6) })
                for (int cy = col.Y; cy < ba.MapSizeY; cy++) { var cp = new BlockPos(col.X, cy, col.Z); ba.SetBlock(0, cp); ba.SetBlock(0, cp, BlockLayersAccess.Fluid); }
            var up = new Vec3d(0, 1, 0);
            // Each run is a new world, some of them dry: where no rain worth the name falls in the next 30
            // days there is none for a water shot to bring (it only moves the game's own weather along).
            float rainAhead = WeatherControl.RainAhead(sapi, wp.ToVec3d().Add(1.5, 0.5, 3.5));
            Line($"  precipitation before the shots: {WeatherControl.Precipitation(sapi, wp.ToVec3d()):0.##}; the best two hours of rain in the next 30 days: {rainAhead:0.##}");
            var shot = EntityVintageEProjectile.ShootFrom(sapi.World, wp.ToVec3d().Add(1.5, 0.5, 3.5), up, "water", 40);
            WeatherSystemServer ws = sapi.ModLoader.GetModSystem<WeatherSystemServer>();
            double offsetBefore = ws.RainCloudDaysOffset;
            var eventsBefore = ws.weatherSimByMapRegion.Values.Select(sim => (sim, code: sim.CurWeatherEvent?.config?.Code)).ToList();
            Action over = () =>
            {
                try
                {
                    // The weather as it was: other tests run on beside this one.
                    ws.RainCloudDaysOffset = offsetBefore;
                    foreach (var (sim, code) in eventsBefore) if (code != null) sim.SetWeatherEvent(code, true);
                    ws.broadCastConfigUpdate();
                }
                finally { done(); }
            };
            Until(20, () => shot == null || !shot.Alive, "the water shot", over, () =>
            {
                Block now = ba.GetBlock(lavaPos);
                Check(now?.Code?.Path == "rock-obsidian", $"a water shot turns lava it passes into obsidian ({now?.Code})");
                Line($"  {EntityVintageEProjectile.LastEnd ?? "the water shot left no word"} (world top {ba.MapSizeY})");
                Vec3d waterUp = wp.ToVec3d().Add(1.5, 0.5, 3.5), lavaUp = wp.ToVec3d().Add(4.5, 0.5, 6.5);
                bool rain = WeatherControl.IsRaining(sapi, waterUp);
                Check(shot == null || !shot.Alive, "the water shot went into the sky");
                if (!rain && rainAhead <= 0.1f) Line($"  water shot into the sky: no rain, but this land is too dry for any to be brought (best two hours ahead: {rainAhead:0.##}): not judged");
                else Check(rain, $"a water shot into the sky brings rain ({WeatherControl.Precipitation(sapi, waterUp):0.##} where it went up)");
                ba.SetBlock(water.Id, waterPos, BlockLayersAccess.Fluid);
                var lavaShot = EntityVintageEProjectile.ShootFrom(sapi.World, lavaUp, up, "lava", 40);
                // Right after it passed (water around may flow back in later: that's the world, not the shot).
                bool Dried() { Block fluid = ba.GetBlock(waterPos, BlockLayersAccess.Fluid); return fluid == null || fluid.Id == 0 || fluid.LiquidCode != "water"; }
                Until(5, Dried, "the lava shot passing water", over, () =>
                {
                    Check(Dried(), $"a lava shot dries up water it passes ({ba.GetBlock(waterPos, BlockLayersAccess.Fluid)?.Code})");
                    Until(20, () => lavaShot == null || !lavaShot.Alive, "the lava shot", over, () =>
                    {
                        Line($"  {EntityVintageEProjectile.LastEnd ?? "the lava shot left no word"}");
                        bool dry = !WeatherControl.IsRaining(sapi, lavaUp);
                        Check(dry, $"a lava shot into the sky stops the rain ({WeatherControl.Precipitation(sapi, lavaUp):0.##} where it went up)");
                        bool storm = WeatherControl.StartThunderstorm(sapi, wp.ToVec3d());
                        Check(storm, $"Swiftwolf's shot into the rain can bring a thunderstorm (thundering there now: {WeatherControl.IsThundering(sapi, wp.ToVec3d())})");
                        WeatherControl.SetRain(sapi, wp.ToVec3d(), false);
                        over();
                    });
                });
            });
        }
    }
}
