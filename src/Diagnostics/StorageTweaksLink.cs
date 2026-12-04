using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.API.Util;

namespace VintageE
{
    /// <summary>
    /// The mod Storage Tweaks (mod id storagetweaks, by Trojan96) and Vintage-E's Alchemical Chest (1.29.9).
    ///
    /// Storage Tweaks has a "store nearby" button that puts what you carry into nearby containers that already hold
    /// the same thing. It only uses containers on a list of its own: a list of block codes written into its code, mod
    /// by mod, plus what a server's owner adds under AdditionalContainerWhitelist in ModConfig/storagetweaks-server.json.
    /// The Alchemical Chest isn't on it, so a player found the button working with every storage but that one.
    ///
    /// Read from its source, 1.4.2 (the owner of Vintage-E sent it):
    /// <list type="bullet">
    /// <item><c>StorageTweaks.StorageTweaksModSystem.GetServerConfig()</c>, public static: the settings in use, with
    /// <c>AdditionalContainerWhitelist</c> and <c>ContainerBlacklist</c> (lists of codes, wildcards allowed; the
    /// blacklist wins). The mod writes them back to its file when the server stops.</item>
    /// <item><c>StorageTweaks.ContainerWhitelist.InitWhitelist(ICoreServerAPI)</c>, public static: builds the list from
    /// those settings. The mod calls it once, when the server starts. It has no command, and no other way, to read
    /// its settings again; calling this is how a change takes effect without a restart.</item>
    /// <item><c>StorageTweaks.ContainerWhitelist.IsAllowed(AssetLocation)</c>, public static: is a block on the list.</item>
    /// </list>
    ///
    /// Vintage-E changes nothing there by itself. It asks: an admin who joins is told that the mod was found and
    /// answers <c>/emc yes</c> or <c>/emc no</c> (the setting <c>StorageTweaksContainers</c>: Ask, Yes, No). On yes the
    /// chest's code goes into the mod's AdditionalContainerWhitelist, the mod builds its list again, and the admin is
    /// told whether a restart is needed (it isn't, unless the list can't be built again from here). On no it is never
    /// asked again. With Yes the same is done at every start when the chest is missing, so it holds even if the
    /// mod's settings file is put back.
    ///
    /// Only the Alchemical Chest is offered. The Transmutation Table, the condensers, the EMC Link and the matter
    /// furnaces are containers to the game too, but what is put into them is burned, condensed or smelted: never
    /// something to stack your inventory into.
    /// </summary>
    public static class StorageTweaksLink
    {
        public const string ModId = "storagetweaks";
        public const string Ask = "Ask", Yes = "Yes", No = "No";
        public static readonly string[] Choices = { Ask, Yes, No };

        /// <summary>The file the mod keeps its server settings in (it writes it itself when the server stops).</summary>
        public const string ConfigFile = "storagetweaks-server.json";

        /// <summary>
        /// What goes on the mod's list: Vintage-E's storage, as the mod's settings take it (a block code, wildcards
        /// allowed). The star is for the chest getting variants one day (a side it faces).
        /// </summary>
        public static readonly string[] Patterns = { "vintagee:alchemicalchest*" };

        /// <summary>The setting as one of its three words; anything else is Ask.</summary>
        public static string Normalize(string setting)
        {
            string s = (setting ?? "").Trim();
            return Choices.FirstOrDefault(c => c.Equals(s, StringComparison.OrdinalIgnoreCase)) ?? Ask;
        }

        /// <summary>Storage Tweaks as far as Vintage-E can reach it.</summary>
        public sealed class Handle
        {
            public string Version = "";
            /// <summary>Why its settings or list can't be reached (a version built differently); null when they can.</summary>
            public string Problem;
            /// <summary>Whether its settings file is written at once after a change (the self-test's stand-in has no file).</summary>
            public bool SavesFile = true;
            internal MethodInfo GetServerConfig, InitWhitelist, IsAllowed;

            public bool Reachable => Problem == null;
            /// <summary>Its list can be built again while the server runs, so a change needs no restart.</summary>
            public bool CanRebuild => InitWhitelist != null;
        }

        /// <summary>Storage Tweaks on this server, or null when it isn't installed.</summary>
        public static Handle Find(ICoreAPI api)
        {
            try
            {
                if (api?.ModLoader == null || !api.ModLoader.IsModEnabled(ModId)) return null;
                Mod mod = api.ModLoader.GetMod(ModId);
                string version = mod?.Info?.Version ?? "";
                Assembly code = mod?.Systems?.FirstOrDefault()?.GetType().Assembly;
                if (code == null) return new Handle { Version = version, Problem = "its code wasn't found" };
                return From(code.GetType("StorageTweaks.StorageTweaksModSystem"), code.GetType("StorageTweaks.ContainerWhitelist"), version);
            }
            catch (Exception e)
            {
                return new Handle { Problem = e.GetType().Name + ": " + e.Message };
            }
        }

        /// <summary>The handle for a mod system and a whitelist class of that shape (the mod's own, or the self-test's stand-in).</summary>
        public static Handle From(Type system, Type whitelist, string version)
        {
            var h = new Handle { Version = version ?? "" };
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Static;
            try
            {
                h.GetServerConfig = system?.GetMethod("GetServerConfig", flags, null, Type.EmptyTypes, null);
                h.IsAllowed = whitelist?.GetMethod("IsAllowed", flags, null, new[] { typeof(AssetLocation) }, null);
                h.InitWhitelist = whitelist?.GetMethod("InitWhitelist", flags, null, new[] { typeof(ICoreServerAPI) }, null);
                if (h.GetServerConfig == null) h.Problem = "its settings (StorageTweaksModSystem.GetServerConfig) weren't found";
                else if (h.IsAllowed == null || h.IsAllowed.ReturnType != typeof(bool)) h.Problem = "its list of containers (ContainerWhitelist.IsAllowed) wasn't found";
                else if (Entries(h.GetServerConfig.Invoke(null, null), "AdditionalContainerWhitelist") == null) h.Problem = "its AdditionalContainerWhitelist setting wasn't found";
            }
            catch (Exception e)
            {
                h.Problem = Inner(e).GetType().Name + ": " + Inner(e).Message;
            }
            return h;
        }

        static Exception Inner(Exception e) => e is TargetInvocationException t && t.InnerException != null ? t.InnerException : e;

        /// <summary>One of the mod's two lists of codes, from its settings object.</summary>
        static IList<string> Entries(object config, string name) => config?.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance)?.GetValue(config) as IList<string>;

        /// <summary>Vintage-E's storage blocks, by code.</summary>
        public static List<AssetLocation> Containers(IWorldAccessor world)
        {
            AssetLocation[] needles = Patterns.Select(p => new AssetLocation(p)).ToArray();
            var found = new List<AssetLocation>();
            if (world?.Blocks == null) return found;
            foreach (Block block in world.Blocks)
            {
                if (block?.Code == null || block.Code.Domain != "vintagee" || string.IsNullOrEmpty(block.EntityClass)) continue;
                if (needles.Any(n => WildcardUtil.Match(n, block.Code))) found.Add(block.Code);
            }
            return found;
        }

        static bool Allowed(Handle h, AssetLocation code)
        {
            try { return h.IsAllowed.Invoke(null, new object[] { code }) is bool yes && yes; }
            catch { return false; }
        }

        /// <summary>Vintage-E's storage blocks that the mod's "store nearby" leaves out as things stand.</summary>
        public static List<AssetLocation> Missing(Handle h, IWorldAccessor world) =>
            h == null || !h.Reachable ? new List<AssetLocation>() : Containers(world).Where(c => !Allowed(h, c)).ToList();

        /// <summary>
        /// Whether there is something to ask an admin: the mod is there, nobody has answered, and either the chest is
        /// missing from its list or the list can't be reached (then the admin is told how to add it by hand).
        /// </summary>
        public static bool ShouldAsk(string setting, Handle h, int missing) => h != null && Normalize(setting) == Ask && (!h.Reachable || missing > 0);

        public enum Outcome
        {
            /// <summary>The mod isn't installed.</summary>
            NotInstalled,
            /// <summary>Installed, but its settings or list aren't where 1.4.2 has them.</summary>
            Unreachable,
            /// <summary>The chest was on its list already.</summary>
            AlreadyThere,
            /// <summary>Added, the list built again: it works now.</summary>
            Added,
            /// <summary>Added to its settings; the list couldn't be built again from here, so only after a restart.</summary>
            AddedNeedsRestart,
            /// <summary>Added, but its ContainerBlacklist excludes the chest.</summary>
            Blacklisted,
            /// <summary>Something went wrong; the detail says what.</summary>
            Failed
        }

        /// <summary>Puts Vintage-E's storage on the mod's list and has the mod build its list again.</summary>
        public static Outcome Add(ICoreServerAPI sapi, Handle h, out string detail)
        {
            detail = null;
            if (h == null) return Outcome.NotInstalled;
            if (!h.Reachable) { detail = h.Problem; return Outcome.Unreachable; }
            try
            {
                if (Missing(h, sapi.World).Count == 0) return Outcome.AlreadyThere;
                object config = h.GetServerConfig.Invoke(null, null);
                IList<string> list = Entries(config, "AdditionalContainerWhitelist");
                if (list == null) { detail = "its AdditionalContainerWhitelist setting wasn't found"; return Outcome.Unreachable; }
                bool changed = false;
                foreach (string pattern in Patterns)
                {
                    if (list.Any(e => string.Equals(e?.Trim(), pattern, StringComparison.OrdinalIgnoreCase))) continue;
                    list.Add(pattern);
                    changed = true;
                }
                // The mod writes its settings when the server stops; written now as well, so the file shows it and a crash doesn't lose it.
                if (changed && h.SavesFile)
                {
                    try { sapi.StoreModConfig(config, ConfigFile); }
                    catch (Exception e) { sapi.Logger.Notification("Vintage-E: Storage Tweaks' settings weren't written just now ({0}); the mod writes them itself when the server stops.", e.Message); }
                }
                if (!h.CanRebuild) return Outcome.AddedNeedsRestart;
                try { h.InitWhitelist.Invoke(null, new object[] { sapi }); }
                catch (Exception e) { detail = Inner(e).GetType().Name + ": " + Inner(e).Message; return Outcome.AddedNeedsRestart; }
                List<AssetLocation> still = Missing(h, sapi.World);
                if (still.Count == 0) return Outcome.Added;
                IList<string> blacklist = Entries(config, "ContainerBlacklist");
                bool excluded = blacklist != null && blacklist.Any(e => !string.IsNullOrWhiteSpace(e) && still.Any(c => WildcardUtil.Match(new AssetLocation(e.Trim()), c)));
                if (excluded) return Outcome.Blacklisted;
                detail = "the mod still leaves it out after building its list again";
                return Outcome.Failed;
            }
            catch (Exception e)
            {
                detail = Inner(e).GetType().Name + ": " + Inner(e).Message;
                return Outcome.Failed;
            }
        }

        /// <summary>What an admin is asked in chat when they join (and the server's log at start).</summary>
        public static string Question(Handle h, string lang) =>
            h != null && h.Reachable
                ? Lang.GetL(lang, "vintagee:storagetweaks-ask")
                : Lang.GetL(lang, "vintagee:storagetweaks-ask-manual", h?.Version ?? "", Patterns[0], ConfigFile);

        /// <summary>What an admin is told after /emc yes, above all whether a restart is needed.</summary>
        public static string Reply(Outcome outcome, string detail, string lang)
        {
            switch (outcome)
            {
                case Outcome.Added: return Lang.GetL(lang, "vintagee:storagetweaks-added");
                case Outcome.AlreadyThere: return Lang.GetL(lang, "vintagee:storagetweaks-already");
                case Outcome.AddedNeedsRestart: return Lang.GetL(lang, "vintagee:storagetweaks-added-restart", ConfigFile);
                case Outcome.Blacklisted: return Lang.GetL(lang, "vintagee:storagetweaks-blacklisted", ConfigFile);
                case Outcome.NotInstalled: return Lang.GetL(lang, "vintagee:storagetweaks-nothing");
                default: return Lang.GetL(lang, "vintagee:storagetweaks-failed", detail ?? "?", Patterns[0], ConfigFile);
            }
        }
    }
}
