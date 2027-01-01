using System;
using System.IO;
using System.Runtime.CompilerServices;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace VintageE
{
    /// <summary>
    /// What a class of tests is built on: the mod, the server and the helpers. A test is a static method the harness finds, that
    /// makes one: <c>[QuickTest] static void Books(Ctx c) => new BookTests(c).CheckBooks();</c>. In the log every check begins with
    /// the name of its file ("BookTests: ..."), so it is found by that, and share.py tells by it whose it is.
    /// </summary>
    public abstract class VeTest
    {
        protected readonly Ctx c;
        protected readonly ICoreServerAPI sapi;
        protected readonly VintageEModSystem mod;

        protected VeTest(Ctx c)
        {
            this.c = c;
            sapi = c.Sapi;
            mod = sapi.ModLoader.GetModSystem<VintageEModSystem>();
        }

        protected static string Named(string file, string what) => Path.GetFileNameWithoutExtension(file) + ": " + what.Replace('\n', ' ');

        /// <summary>One check, judged now. Say the numbers in the text: it is the same line whether it passes or fails.</summary>
        protected void Check(bool ok, string what, [CallerFilePath] string file = "") => c.Results.Add((ok, Named(file, what), ok ? "" : "not so"));

        /// <summary>A line for the log that is not a check.</summary>
        protected void Line(string text, [CallerFilePath] string file = "") => c.Note(Named(file, text));

        /// <summary>
        /// For a live test whose checks come later, in callbacks: the harness waits for it (up to four minutes) until the action this gives back was called.
        /// Call it while setting up, once in a test. A test that never gets there fails.
        /// </summary>
        protected Action Hold(string what, [CallerFilePath] string file = "")
        {
            bool over = false;
            c.WaitFor.Add(() => over);
            c.Later.Add((Named(file, what + " comes to its end"), () => over ? null : "it never did"));
            return () => over = true;
        }

        /// <summary>Does something after so many milliseconds. An error in it fails the test, and <paramref name="done"/> (what Hold gave) ends it.</summary>
        protected void After(int ms, string what, Action done, Action then, [CallerFilePath] string file = "")
        {
            sapi.Event.RegisterCallback(_ =>
            {
                try { then(); }
                catch (Exception e) { Check(false, what + " threw " + Said.Describe(e), file); done?.Invoke(); }
            }, ms);
        }

        /// <summary>Looks every 250 ms until <paramref name="ready"/> is true or the server has run that many seconds, then goes on either way: check there what came of it.</summary>
        protected void Until(double seconds, Func<bool> ready, string what, Action done, Action then, [CallerFilePath] string file = "")
        {
            long until = Runner.Ran + (long)(seconds * 1000);
            void Look() => After(250, what, done, () => { if (ready() || Runner.Ran >= until) then(); else Look(); }, file);
            Look();
        }

        protected T Place<T>(BlockPos pos, string code, [CallerFilePath] string file = "") where T : BlockEntity
        {
            Block block = sapi.World.GetBlock(new AssetLocation(code));
            Check(block != null && block.Id != 0, code + " exists", file);
            if (block == null || block.Id == 0) return null;
            c.Set(block, pos);
            var be = sapi.World.BlockAccessor.GetBlockEntity(pos) as T;
            Check(be != null, $"{code} has its block entity", file);
            return be;
        }

        /// <summary>A cold matter furnace ("dark" or "red") with a roof three blocks up, so rain can't put it out (firepits go out in the rain).</summary>
        protected BlockEntityFirepit PlaceFurnace(BlockPos pos, string type, [CallerFilePath] string file = "")
        {
            Block block = sapi.World.GetBlock(new AssetLocation("vintagee", "furnace-" + type + "-cold"));
            Check(block != null && block.Id != 0, $"furnace-{type}-cold exists", file);
            if (block == null || block.Id == 0) return null;
            c.Set(block, pos);
            Block roof = sapi.World.GetBlock(new AssetLocation("game:rock-granite"));
            if (roof != null) c.Set(roof, pos.UpCopy(3));
            var be = sapi.World.BlockAccessor.GetBlockEntity(pos) as BlockEntityFirepit;
            Check(be is BEMatterFurnace, $"{type} furnace has its block entity ({be?.GetType().Name ?? "none"})", file);
            return be;
        }

        /// <summary>Granite under w × w blocks from <paramref name="at"/> (and one around), and the h blocks over it emptied.</summary>
        protected BlockPos Pad(BlockPos at, int w, int h)
        {
            IBlockAccessor ba = sapi.World.BlockAccessor;
            Block granite = sapi.World.GetBlock(new AssetLocation("game:rock-granite"));
            for (int i = -1; i <= w; i++)
                for (int j = -1; j <= w; j++)
                {
                    if (granite != null) c.Set(granite, at.AddCopy(i, -1, j));
                    for (int k = 0; k < h; k++)
                    {
                        BlockPos pos = at.AddCopy(i, k, j);
                        ba.SetBlock(0, pos);
                        ba.SetBlock(0, pos, BlockLayersAccess.Fluid);
                    }
                }
            return at.Copy();
        }

        protected EntityVintageEProjectile Fire(string kind, Vec3d from, Action<EntityVintageEProjectile> setup, [CallerFilePath] string file = "")
        {
            EntityProperties type = sapi.World.GetEntityType(new AssetLocation("vintagee", "projectile-" + kind));
            Check(type != null, $"entity type vintagee:projectile-{kind} exists", file);
            if (type == null) return null;
            var shot = sapi.World.ClassRegistry.CreateEntity(type) as EntityVintageEProjectile;
            Check(shot != null, $"projectile-{kind} uses the projectile class", file);
            if (shot == null) return null;
            shot.Pos.SetPos(from);
            shot.Pos.Motion.Set(0, -0.5, 0);
            setup?.Invoke(shot);
            sapi.World.SpawnEntity(shot);
            return shot;
        }
    }
}
