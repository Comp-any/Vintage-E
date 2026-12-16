using System;
using System.Reflection;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;

namespace VintageE
{
    /// <summary>
    /// Thirst from another mod (1.29.13). A player asked for a "stone for hydration (read: compability with hydrate
    /// dierate)": with Hydrate or Diedrate on the server, whatever of Vintage-E's feeds a player quenches their thirst
    /// too (the Body and Life Stones, a pedestal holding one, the gem chestplate).
    ///
    /// Vintage-E never references that mod's DLL. Its thirst is an entity behaviour named "thirst" on the player
    /// (EntityBehaviorThirst, read from its source at 2.5.12) with CurrentThirst and MaxThirst, kept in the watched
    /// attribute tree "thirst" as currentThirst and maxThirst, and ModifyThirst(amount, delay) to change it. That
    /// behaviour is found by name and used through reflection, so any behaviour of that name with those members works
    /// (which is also how the server test checks this without the mod). Without it nothing here does anything.
    /// </summary>
    public static class Thirst
    {
        /// <summary>The mod this was written against; other thirst mods only work if their behaviour looks the same.</summary>
        public const string ModId = "hydrateordiedrate";
        public const string BehaviorName = "thirst";
        /// <summary>EMC per point of thirst a carried stone quenches: the same as a point of saturation.</summary>
        public const double Cost = 0.5;
        /// <summary>A full bar in Hydrate or Diedrate as it comes (its MaxThirst setting); the stones' amounts are for this and scale with the real one.</summary>
        public const float UsualMax = 1500f;

        sealed class Access
        {
            public PropertyInfo Current, Max;
            public MethodInfo Modify;
            public bool Works => Current != null && Max != null && (Modify != null || Current.CanWrite);
        }

        /// <summary>
        /// The last class looked at, with what was found on it, as one object: in a single-player game the server and
        /// the player's own game are two threads of one program and both come here (a stone feeding, a tooltip), and
        /// two fields written one after the other could be read half-way (1.29.16).
        /// </summary>
        sealed class Looked
        {
            public Type Type;
            public Access Access;
        }

        static volatile Looked last;

        static Access For(Type type)
        {
            if (type == null) return null;
            Looked seen = last;
            if (seen != null && seen.Type == type) return seen.Access;
            const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public;
            var a = new Access();
            try
            {
                PropertyInfo cur = type.GetProperty("CurrentThirst", inst), max = type.GetProperty("MaxThirst", inst);
                if (cur != null && cur.PropertyType == typeof(float) && cur.CanRead) a.Current = cur;
                if (max != null && max.PropertyType == typeof(float) && max.CanRead) a.Max = max;
                foreach (MethodInfo m in type.GetMethods(inst))
                {
                    if (m.Name != "ModifyThirst") continue;
                    ParameterInfo[] ps = m.GetParameters();
                    if (ps.Length >= 1 && ps.Length <= 2 && ps[0].ParameterType == typeof(float) && (ps.Length == 1 || ps[1].ParameterType == typeof(float))) { a.Modify = m; break; }
                }
            }
            catch (Exception) { a = new Access(); }
            last = new Looked { Type = type, Access = a };
            return a;
        }

        /// <summary>The thirst behaviour on <paramref name="entity"/>, or null: no thirst mod, thirst switched off in it, or not a player.</summary>
        static EntityBehavior Behavior(Entity entity)
        {
            try { return entity?.GetBehavior(BehaviorName); }
            catch (Exception) { return null; }
        }

        /// <summary>How thirsty <paramref name="entity"/> is: false when it has no thirst this can read.</summary>
        public static bool TryRead(Entity entity, out float current, out float max)
        {
            current = max = 0;
            EntityBehavior b = Behavior(entity);
            Access a = For(b?.GetType());
            if (a == null || !a.Works) return false;
            try
            {
                current = (float)a.Current.GetValue(b);
                max = (float)a.Max.GetValue(b);
                return max > 0 && !float.IsNaN(current) && !float.IsNaN(max);
            }
            catch (Exception) { return false; }
        }

        /// <summary>Quenches up to <paramref name="amount"/> of <paramref name="entity"/>'s thirst, never past full. Returns what it added.</summary>
        public static float Give(Entity entity, float amount)
        {
            if (amount <= 0 || !TryRead(entity, out float cur, out float max) || cur >= max) return 0;
            EntityBehavior b = Behavior(entity);
            Access a = For(b.GetType());
            float add = Math.Min(amount, max - cur);
            try
            {
                if (a.Modify != null) a.Modify.Invoke(b, a.Modify.GetParameters().Length == 2 ? new object[] { add, 0f } : new object[] { add });
                else a.Current.SetValue(b, cur + add);
            }
            catch (Exception) { return 0; }
            return TryRead(entity, out float now, out _) ? Math.Max(0, now - cur) : 0;
        }

        /// <summary>What the doctor says about thirst on this server.</summary>
        public enum State
        {
            /// <summary>No thirst mod: nothing to do.</summary>
            None,
            /// <summary>There is one, players have thirst, and Vintage-E can read and quench it.</summary>
            Works,
            /// <summary>The thirst mod is there, but players get no thirst from it (switched off in its settings).</summary>
            SwitchedOff,
            /// <summary>The mod is loaded, but its thirst isn't where or what Vintage-E knows.</summary>
            Unknown
        }

        /// <summary>
        /// The names a thirst behaviour is registered under. Hydrate or Diedrate registers its class as "HoD:thirst"
        /// (the behaviour itself answers to "thirst") and adds it to the player's behaviours only while thirst is on in
        /// its settings.
        /// </summary>
        static readonly string[] RegistryNames = { "HoD:thirst", BehaviorName };

        /// <summary>
        /// Whether thirst can be quenched here, from what is registered (no player needed). <paramref name="detail"/>
        /// names the class found.
        /// </summary>
        public static State Check(ICoreAPI api, out string detail)
        {
            detail = null;
            if (api == null) return State.None;
            Type type = null;
            string name = null;
            foreach (string n in RegistryNames)
            {
                try { type = api.ClassRegistry.GetEntityBehaviorClass(n); }
                catch (Exception) { type = null; }
                if (type != null) { name = n; break; }
            }
            bool mod = false;
            try { mod = api.ModLoader.IsModEnabled(ModId); }
            catch (Exception) { }
            if (type == null) return mod ? State.Unknown : State.None;
            detail = type.FullName + " (" + type.Assembly.GetName().Name + ")";
            if (For(type)?.Works != true) return State.Unknown;
            return PlayersHave(api, name) ? State.Works : State.SwitchedOff;
        }

        /// <summary>Whether the player's entity type lists the behaviour; true when that can't be read.</summary>
        static bool PlayersHave(ICoreAPI api, string name)
        {
            try
            {
                EntityProperties player = api.World.GetEntityType(new AssetLocation("game", "player"));
                JsonObject[] list = api.Side == EnumAppSide.Server ? player?.Server?.BehaviorsAsJsonObj : player?.Client?.BehaviorsAsJsonObj;
                if (list == null) return true;
                foreach (JsonObject b in list)
                {
                    if (string.Equals(b?["code"].AsString(null), name, StringComparison.OrdinalIgnoreCase)) return true;
                }
                return false;
            }
            catch (Exception) { return true; }
        }
    }
}
