using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace VintageE
{
    /// <summary>Tells the harness whose tests these are, and keeps what can only be looked at while the server starts.</summary>
    public sealed class VintageETests : TestMod
    {
        public override string Of => "vintagee";

        /// <summary>Each look applied to copies of Vintage-E's blocks, items and projectiles at start-up (the real ones
        /// are what players are sent, and a dedicated server frees their textures soon after).</summary>
        public static readonly Dictionary<string, ProjectELook.Result> Looks = new Dictionary<string, ProjectELook.Result>();

        public override double ExecuteOrder() => 1.1; // after Vintage-E itself

        public override void AssetsFinalize(ICoreAPI api)
        {
            if (!Runner.ForTesting) return;
            foreach (string look in new[] { ProjectELook.LookOriginal, ProjectELook.LookNew })
            {
                // Plain copies (the game's Block.Clone fails on some blocks): a look only ever replaces a definition's
                // fields, dictionaries and arrays, never changes them in place, so the real ones stay as they were.
                var copies = api.World.Collectibles.Where(c => c?.Code?.Domain == Of).Select(c => ShallowCopy(c)).Where(c => c != null).ToList();
                var types = new List<EntityProperties>();
                foreach (EntityProperties t in api.World.EntityTypes.Where(t => t?.Code?.Domain == Of))
                {
                    EntityProperties copy = ShallowCopy(t);
                    if (copy == null) continue;
                    if (copy.Client != null) copy.Client = ShallowCopy(copy.Client);
                    types.Add(copy);
                }
                Looks[look] = ProjectELook.Apply(api, Mod.Logger, look, false, copies, types);
            }
        }

        static T ShallowCopy<T>(T obj) where T : class
        {
            try { return (T)typeof(object).GetMethod("MemberwiseClone", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(obj, null); }
            catch { return null; }
        }
    }
}
