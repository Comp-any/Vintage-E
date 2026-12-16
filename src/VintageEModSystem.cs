using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace VintageE
{
    /// <summary>
    /// Entry point. Registers every class, owns the EMC table for its side, and wires up networking.
    /// One instance exists per side (server and client each get their own), so nothing here is static except the
    /// reference to each side's running instance (<see cref="Of"/>).
    /// </summary>
    public class VintageEModSystem : ModSystem
    {
        public const string ModId = "vintagee";
        public const string ChannelName = "vintagee";
        public const string ConfigFile = "vintagee.json";
        /// <summary>The mod's page on the Mod DB, where /emc diagnose sends people to ask for another mod to be covered.</summary>
        /// <summary>The game version this build was made and tested against; the doctor compares it with the running game.</summary>
        public const string BuiltForGame = "1.22.7";
        public const string ModDbUrl = "https://mods.vintagestory.at/show/mod/74355";

        public ICoreAPI Api { get; private set; }
        public ICoreServerAPI Sapi { get; private set; }
        public ICoreClientAPI Capi { get; private set; }

        /// <summary>EMC value of every collectible on this side. Server computes it, client receives it.</summary>
        public EmcRegistry Emc { get; } = new EmcRegistry();

        /// <summary>Server-side settings from ModConfig/vintagee.json.</summary>
        public VintageEConfig Config { get; private set; } = new VintageEConfig();

        /// <summary>Base values, blacklist and world-transmutation rules merged from every mod's config/vintagee-emc.json asset.</summary>
        public EmcRuleSet Rules { get; private set; } = new EmcRuleSet();

        public TransmutationService Transmutation { get; private set; }

        /// <summary>The Arcane Tablet's crafting grids (both sides).</summary>
        public EmcCraft EmcCrafting { get; private set; }

        /// <summary>Runs ring/stone/amulet effects (server only).</summary>
        public TrinketEffects Trinkets { get; private set; }
        /// <summary>Server: the Dark Matter Quiver and the Ever-full Pouch, kept stocked from EMC (1.29.17).</summary>
        public MatterQuivers Quivers { get; private set; }
        /// <summary>The Repair Talisman in ordinary containers (server only; see <see cref="VintageEConfig.RepairTalismanContainers"/>).</summary>
        public ContainerRepair ContainerRepair { get; private set; }

        /// <summary>Result of the most recent mapping run (server only).</summary>
        public EmcMappingReport LastReport { get; private set; }
        /// <summary>Server: whether Ancient Armory is installed with none of its items loaded (see <see cref="AncientArmoryCheck"/>). Null until the game runs.</summary>
        public AncientArmoryCheck.Result ArmoryCheck { get; private set; }
        /// <summary>The mod Storage Tweaks on this server (null: not installed). See <see cref="StorageTweaksLink"/>.</summary>
        public StorageTweaksLink.Handle StorageTweaks { get; internal set; }
        /// <summary>A player's game: the same for this computer's own copy of Ancient Armory. Null until a few seconds after joining.</summary>
        public AncientArmoryCheck.Result ArmoryCheckHere { get; private set; }
        /// <summary>Other mods' crafting methods as last collected (game thread; mappings read it from any thread).</summary>
        public MethodSnapshot Methods { get; private set; } = MethodSnapshot.Empty;
        /// <summary>Mods that said their crafting methods changed (the id they sent, or "?") → how many times; and whether one did before the first mapping.</summary>
        public Dictionary<string, int> MethodChangeRequests { get; } = new Dictionary<string, int>(StringComparer.Ordinal);
        public bool MethodChangeBeforeStart { get; private set; }
        bool methodsChangePending, collectingMethods;

        /// <summary>Gathers other mods' crafting methods again (files and the event). Game thread only: it calls into other mods.</summary>
        public MethodSnapshot CollectMethods(string reason)
        {
            if (Sapi == null) return Methods;
            collectingMethods = true;
            try { Methods = MethodRegistry.Collect(Sapi, Mod.Logger, reason, Version); }
            catch (Exception e) { Mod.Logger.Error("EMC: crafting methods could not be collected ({0}): {1}", reason, e); }
            finally { collectingMethods = false; }
            return Methods;
        }

        /// <summary>Another mod pushed vintagee:methodschanged: collect again and remap, once for a burst of them.</summary>
        void OnMethodsChanged(string eventName, ref EnumHandling handling, IAttribute data)
        {
            string who = (data?.GetValue() as string)?.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(who)) who = "?";
            // A mod that says so while answering the collect event itself: what it sends now is in this collection.
            if (collectingMethods) return;
            MethodChangeRequests[who] = MethodChangeRequests.TryGetValue(who, out int n) ? n + 1 : 1;
            if (!mappingAttempted) { MethodChangeBeforeStart = true; return; } // the start-up mapping collects them anyway
            if (methodsChangePending) return;
            methodsChangePending = true;
            Sapi.Event.RegisterCallback(Guard.Tick(Mod.Logger, "collecting crafting methods after a change", () =>
            {
                try { CollectMethods("crafting methods changed (" + who + ")"); }
                finally { methodsChangePending = false; }
                // Nothing to redo when the methods are what the last mapping used (a mod that says so on every load).
                if (!mappingInFlight && waitingRemaps.Count == 0 && LastReport?.Methods != null && LastReport.Methods.Fingerprint == Methods.Fingerprint)
                {
                    Mod.Logger.Notification("EMC: {0} said its crafting methods changed, but they are the same as in the last mapping; no remap.", who);
                    return;
                }
                RecalculateEmcAsync("crafting methods changed (" + who + ")");
            }), 1000);
        }
        /// <summary>The last mapping that threw (its message) and when, for /emc diagnose; null if none has.</summary>
        public string LastMappingError { get; private set; }
        public DateTime LastMappingErrorAt { get; private set; }
        /// <summary>Why ModConfig/vintagee.json couldn't be read at start (defaults are in use), or null.</summary>
        public string ConfigLoadError { get; private set; }
        WorldTransmutation worldTransmutation;
        /// <summary>Server-side philosopher's stone rules, built on first use from the merged rule files.</summary>
        public WorldTransmutation WorldTransmutation => worldTransmutation ??= new WorldTransmutation(Api, Rules.WorldTransmutation);

        /// <summary>Raised on either side whenever a fresh EMC table is available.</summary>
        public event Action OnEmcTableUpdated;

        IServerNetworkChannel serverChannel;
        IClientNetworkChannel clientChannel;
        GuiDialogTransmutation transmutationDialog;

        /// <summary>Hotkey that fires the Hyperkinetic/Catalytic Lens charge (R by default, like ProjectE).</summary>
        public const string FireHotkey = "vintageefireprojectile";
        /// <summary>ProjectE's other keys (1.24.0; defaults changed in 1.24.1): extra function (B; ProjectE's C is the game's character window), charge (V, Shift + V lowers it), Transmutation Tablet (K), gem helmet night vision (Shift + N), gem leggings step assist (N).</summary>
        public const string ExtraHotkey = "vintageeextrafunction", ChargeHotkey = "vintageecharge", UnchargeHotkey = "vintageeuncharge",
            TabletHotkey = "vintageetablet", NightVisionHotkey = "vintageenightvision", StepAssistHotkey = "vintageestepassist";

        public override double ExecuteOrder() => 1.0; // after the survival mod has registered its recipe registries

        // The running instance on each side. The game's GetModSystem<T>() walks every loaded mod system on every call,
        // and machines, sounds, tooltips and the damage hook asked it each time they ran.
        static VintageEModSystem serverInstance, clientInstance;

        /// <summary>
        /// This mod's system on <paramref name="api"/>'s side, without the game's search. Only ever the instance that
        /// was started with that same API object: in single player a world that was left can still be around while the
        /// next one starts, and then the game is asked as before.
        /// </summary>
        public static VintageEModSystem Of(ICoreAPI api)
        {
            if (api == null) return null;
            VintageEModSystem known = api.Side == EnumAppSide.Server ? serverInstance : clientInstance;
            return known != null && ReferenceEquals(known.Api, api) ? known : api.ModLoader?.GetModSystem<VintageEModSystem>();
        }

        public override void Start(ICoreAPI api)
        {
            Api = api;
            if (api.Side == EnumAppSide.Server) serverInstance = this; else clientInstance = this;
            EmcCraft.RegisterGridClass(api);
            MatterToolRecipePatches.Patch(Mod.Logger); // matter tools count as the game's tools in recipes (both sides: the grid matches on each)
            if (api is ICoreClientAPI startCapi)
            {
                // The look hook must be in place before the game loads shapes. Start runs then; StartClientSide does
                // not: the game runs it in its last mod phase, after the world's shapes and textures are loaded (the
                // doctor showed the client side starting with every block already held), so a hook put there only ever
                // saw the reload. Hooking here, the look is applied during the normal load and no reload is needed.
                Capi = startCapi;
                ClientLookPatches.Mod = this;
                ClientLookPatches.Capi = startCapi;
                ClientConfig ??= VintageEClientConfig.Load(startCapi);
                if (ClientConfig.LookHooks) ClientLookPatches.Patch(Mod.Logger);
                else Mod.Logger.Notification("Look: LookHooks is off in {0}; no hooks on the game's shape loading, the Middle look is used.", VintageEClientConfig.FileName);
                LookEvent("start: hook {0}, the game holds {1} blocks and {2} items so far", ClientConfig.LookHooks ? "in place" : "off", startCapi.World?.Blocks?.Count ?? 0, startCapi.World?.Items?.Count ?? 0);
                ClientCheck.Log(this, "Start");
            }

            // Class names are one list for every mod, and a second mod registering a name takes it over without a word:
            // all of Vintage-E's carry its name (1.25.2; nine were plain "ItemKleinStar", "BlockEmcMachine" and the like).
            api.RegisterItemClass("VintageEItemPhilosophersStone", typeof(ItemPhilosophersStone));
            api.RegisterItemClass("VintageEItemTransmutationTablet", typeof(ItemTransmutationTablet));
            api.RegisterItemClass("VintageEItemArcaneTablet", typeof(ItemArcaneTablet));
            api.RegisterItemClass("VintageEMatterScythe", typeof(ItemMatterScythe));
            api.RegisterItemClass("VintageEMatterPropick", typeof(ItemMatterPropick));
            api.RegisterItemClass("VintageEMatterHammer", typeof(ItemMatterHammer));
            api.RegisterBlockClass("VintageEBlockTransmutationTable", typeof(BlockTransmutationTable));
            api.RegisterBlockClass("VintageEBlockEmcMachine", typeof(BlockEmcMachine));
            api.RegisterBlockEntityClass("VintageEEnergyCollector", typeof(BEEnergyCollector));
            api.RegisterBlockEntityClass("VintageEEnergyCondenser", typeof(BEEnergyCondenser));
            api.RegisterCollectibleBehaviorClass("VintageEMatterTool", typeof(CollectibleBehaviorMatterTool));
            api.RegisterCollectibleBehaviorClass("VintageESlay", typeof(CollectibleBehaviorSlay));
            api.RegisterItemClass("VintageEItemKleinStar", typeof(ItemKleinStar));
            api.RegisterItemClass("VintageEItemEmcTrinket", typeof(ItemEmcTrinket));
            api.RegisterItemClass("VintageEItemEvertideAmulet", typeof(ItemEvertideAmulet));
            api.RegisterItemClass("VintageEItemEmcGadget", typeof(ItemEmcGadget));
            api.RegisterBlockEntityClass("VintageEAlchemicalChest", typeof(BEAlchemicalChest));
            api.RegisterBlockEntityClass("VintageETransmutationTable", typeof(BETransmutationTable));
            api.RegisterBlockEntityClass("VintageEMatterFurnace", typeof(BEMatterFurnaceLegacy)); // 1.4.0 furnaces convert themselves
            api.RegisterBlockEntityClass("VintageEFurnace", typeof(BEMatterFurnace));
            api.RegisterBlockEntityClass("VintageEAntimatterRelay", typeof(BEAntimatterRelay));
            api.RegisterBlockEntityClass("VintageEInterdictionTorch", typeof(BEInterdictionTorch));
            api.RegisterBlockEntityClass("VintageENovaExplosive", typeof(BENovaExplosive));
            api.RegisterBlockEntityClass("VintageEPedestal", typeof(BEPedestal));
            // 1.29.2: Project Expansion's owned machines.
            api.RegisterBlockClass("VintageEBlockOwnedMachine", typeof(BlockOwnedMachine));
            api.RegisterBlockClass("VintageEBlockCompactSun", typeof(BlockCompactSun));
            api.RegisterBlockEntityClass("VintageEPowerFlower", typeof(BEPowerFlower));
            api.RegisterBlockEntityClass("VintageEEmcLink", typeof(BEEmcLink));
            api.RegisterItemClass("VintageEItemMatterUpgrader", typeof(ItemMatterUpgrader));
            // 1.29.3: Project Expansion's books.
            api.RegisterItemClass("VintageEItemKnowledgeBook", typeof(ItemKnowledgeBook));
            api.RegisterItemClass("VintageEItemAlchemicalBook", typeof(ItemAlchemicalBook));
            // 1.29.4: the Storm Collector.
            api.RegisterBlockEntityClass("VintageEStormCollector", typeof(BEStormCollector));
            api.RegisterEntityBehaviorClass(EntityBehaviorVintageE.Code, typeof(EntityBehaviorVintageE));
            api.RegisterEntity("VintageEProjectile", typeof(EntityVintageEProjectile));
            // On a flying matter arrow: it comes back to who shot it (1.29.15).
            api.RegisterEntityBehaviorClass(MatterArrows.BehaviorCode, typeof(EntityBehaviorReturningArrow));

            api.Network.RegisterChannel(ChannelName)
                .RegisterMessageType<EmcTablePacket>()
                .RegisterMessageType<TransmuteRequestPacket>()
                .RegisterMessageType<TransmuteResultPacket>()
                .RegisterMessageType<EmcMissingPacket>()
                .RegisterMessageType<EmcSetValuePacket>()
                .RegisterMessageType<WatchSpeedPacket>()
                .RegisterMessageType<FireProjectilePacket>()
                .RegisterMessageType<KeyActionPacket>()
                .RegisterMessageType<EmcBlacklistPacket>()
                .RegisterMessageType<EmcContentsPacket>()
                .RegisterMessageType<EmcContentsSetPacket>()
                .RegisterMessageType<EmcConfigPacket>()
                .RegisterMessageType<EmcConfigSetPacket>()
                .RegisterMessageType<EmcRecipeListPacket>()
                .RegisterMessageType<EmcRecipeEditPacket>()
                .RegisterMessageType<EmcItemStateRequestPacket>()
                .RegisterMessageType<EmcItemStatePacket>()
                .RegisterMessageType<EmcItemEditPacket>()
                .RegisterMessageType<EmcReportPacket>()
                .RegisterMessageType<EmcDumpRequestPacket>()
                .RegisterMessageType<EmcCompatListPacket>()
                .RegisterMessageType<EmcCompatSetPacket>()
                .RegisterMessageType<EmcDiagnoseRequestPacket>()
                .RegisterMessageType<EmcCraftPacket>()
                .RegisterMessageType<PlayerEmcPacket>()
                .RegisterMessageType<AlchemicalBookRequestPacket>()
                .RegisterMessageType<AlchemicalBookStatePacket>();
        }

        #region Server

        /// <summary>The world setting that tells players' games the server's default look.</summary>
        public const string WorldLookKey = "vintageeLook";

        /// <summary>
        /// Client: a second route for the look that doesn't depend on the shape-loader hook. The game runs this right
        /// before it starts loading shapes; whatever blocks and items it has received by now get the look
        /// here, and the hook (if it fires) covers the rest. Applying twice is harmless: the same model, the same textures.
        /// </summary>
        public override void AssetsLoaded(ICoreAPI api)
        {
            if (api.Side != EnumAppSide.Client) return;
            if (Capi == null) { Mod.Logger.Notification("Look: AssetsLoaded ran before the client side started; the early pass is skipped."); return; }
            try
            {
                var blocks = (api.World?.Blocks ?? new List<Block>()).Where(b => b?.Code?.Domain == ModId).Cast<CollectibleObject>().ToList();
                var items = (api.World?.Items ?? new List<Item>()).Where(i => i?.Code?.Domain == ModId).Cast<CollectibleObject>().ToList();
                // Entity types are never read here: on a player's game, World.EntityTypes is a list the game builds
                // from its entity dictionary on the first read and never rebuilds. Read before the server's entity types
                // have all arrived (they come after AssetsLoaded over a network join), the list stays short or empty
                // for the whole session, the entity texture atlas ends up with no textures, and the game crashes on the
                // player's own model when the character screen opens. Looks never change entity types on a client anyway.
                Mod.Logger.Notification("Look: at AssetsLoaded the game already holds {0} of this mod's blocks and {1} items; applying the look to them now (the shape-loader hook covers what arrives later).", blocks.Count, items.Count);
                LookAppliedEarly = blocks.Count + items.Count;
                LookEvent("assets loaded: the game holds {0} blocks, {1} items (thread {2})", blocks.Count, items.Count, System.Threading.Thread.CurrentThread.Name ?? "?");
                if (blocks.Count > 0) ApplyClientLookTo("blocks (early)", blocks, new List<EntityProperties>());
                if (items.Count > 0) ApplyClientLookTo("items (early)", items, new List<EntityProperties>());
                ClientCheck.Log(this, "AssetsLoaded");
            }
            catch (Exception e) { Mod.Logger.Warning("Look: the early pass failed: {0}", e.Message); }
        }

        /// <summary>Client: how many of this mod's blocks and items the early pass (AssetsLoaded) found.</summary>
        public int LookAppliedEarly { get; private set; }

        public override void AssetsFinalize(ICoreAPI api)
        {
            // Both sides: the swing is picked on the player's computer and its damage frame on the server.
            try { ClaymoreAnimations.Apply(api, Mod.Logger); }
            catch (Exception e) { Mod.Logger.Warning("Vintage-E: checking the claymores' animations: {0}", e.Message); }
            if (api.Side != EnumAppSide.Server) return;
            // Read rule files now, while patched asset data is guaranteed to be in memory.
            try { Rules = EmcRuleSet.Load(api, Mod.Logger, PeekConfig(api as ICoreServerAPI)?.DisabledCompat); }
            catch (Exception e) { Mod.Logger.Error("EMC value files could not be loaded at AssetsFinalize ({0}); the mapping will try again.", e.Message); StartupErrors.Add("value files: " + e.Message); }
            // Looks are applied on each player's own computer (see ApplyClientLook). The server only tells them its default,
            // through the world's settings, which reach a player's game before its blocks and items are set up. The config
            // is only loaded properly in StartServerSide, which comes later, so peek at that one setting here.
            var sapi = api as ICoreServerAPI;
            VintageEConfig peek = PeekConfig(sapi);
            peek?.Normalize();
            ActiveLook = ProjectELook.NormalizeLook(peek?.Look ?? ProjectELook.LookDefault);
            try { sapi.World.Config?.SetString(WorldLookKey, ActiveLook); }
            catch (Exception e) { Mod.Logger.Warning("Could not tell players the default look: {0}", e.Message); }
            Mod.Logger.Notification("Look: players get {0} unless they pick their own (.vintagee).", ActiveLook);
            // Crafting routes: switched here, before the EMC mapping reads the recipes; players' games follow the world setting.
            try
            {
                string methods = CraftingRoutes.Normalize(peek?.CraftingMethods);
                sapi.World.Config?.SetString(CraftingRoutes.WorldKey, methods);
                int props = CraftingRoutes.ApplyProperties(api, methods), recipes = CraftingRoutes.ApplyRecipes(api, methods);
                Mod.Logger.Notification("Crafting methods: {0} ({1} item properties and {2} recipes switched off).", methods, props, recipes);
            }
            catch (Exception e) { Mod.Logger.Error("Crafting methods could not be applied: {0}", e); StartupErrors.Add("crafting methods: " + e.Message); }
            if (peek?.SelfTestOnStart == true)
            {
                // For the self-test: both looks applied to copies of Vintage-E's blocks, items and projectiles (the real
                // ones are what players are sent, and a dedicated server frees their textures soon after).
                foreach (string look in new[] { ProjectELook.LookOriginal, ProjectELook.LookNew })
                {
                    // Plain copies (the game's Block.Clone fails on some blocks): a look only ever replaces a definition's
                    // fields, dictionaries and arrays, never changes them in place, so the real ones stay as they were.
                    var copies = api.World.Collectibles.Where(c => c?.Code?.Domain == ModId).Select(c => ShallowCopy(c)).Where(c => c != null).ToList();
                    var types = new List<EntityProperties>();
                    foreach (EntityProperties t in api.World.EntityTypes.Where(t => t?.Code?.Domain == ModId))
                    {
                        EntityProperties copy = ShallowCopy(t);
                        if (copy == null) continue;
                        if (copy.Client != null) copy.Client = ShallowCopy(copy.Client);
                        types.Add(copy);
                    }
                    TestLooks[look] = ProjectELook.Apply(api, Mod.Logger, look, false, copies, types);
                }
            }
        }

        static T ShallowCopy<T>(T obj) where T : class
        {
            try { return (T)typeof(object).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(obj, null); }
            catch { return null; }
        }

        readonly object clientLookLock = new object();
        string clientLook;

        /// <summary>
        /// Player side: this player's look (their .vintagee choice, or the server's default from the world settings),
        /// worked out once, then applied to each kind of definition (blocks, items, entity types) just before the game
        /// loads their shapes and textures (see <see cref="ClientLookPatches"/>). Changing it needs a rejoin.
        /// </summary>
        internal void ApplyClientLookTo(string kind, IEnumerable<CollectibleObject> collectibles, List<EntityProperties> entityTypes)
        {
            ICoreClientAPI capi = Capi;
            if (capi == null) return;
            try
            {
                lock (clientLookLock)
                {
                    if (clientLook == null)
                    {
                        ClientConfig ??= VintageEClientConfig.Load(capi);
                        string serverLook = capi.World?.Config?.GetString(WorldLookKey, null);
                        string mine = ClientConfig.Look;
                        clientLook = mine == VintageEClientConfig.LookServer ? ProjectELook.NormalizeLook(serverLook ?? ProjectELook.LookDefault) : ProjectELook.NormalizeLook(mine);
                        ActiveLook = clientLook;
                        Mod.Logger.Notification("Look: {0} ({1}; the server's default is {2}).", clientLook,
                            mine == VintageEClientConfig.LookServer ? "the server's" : "picked in .vintagee", serverLook ?? "not sent, so New");
                    }
                }
                var mine2 = (collectibles ?? Enumerable.Empty<CollectibleObject>()).Where(c => c?.Code?.Domain == ModId).ToList();
                var types = (entityTypes ?? new List<EntityProperties>()).Where(t => t?.Code?.Domain == ModId).ToList();
                lock (clientLookLock) { LookPrefixCalls++; LookPrefixCollectibles += mine2.Count; }
                // Remember how the game sent each block and item, so a look change can put it back and apply another.
                SnapshotLookOriginals(mine2);
                // Already carrying this look (a switch applied it on the main thread before the reload that brought
                // us here): leave them, so the baked textures stay and no atlas work happens off the main thread.
                lock (appliedLook) { mine2.RemoveAll(c => appliedLook.Contains(c)); }
                // Whatever look is on (Middle has no map), every texture these carry must have its baked name: the
                // game reads it without a check when a worn ring, star or armour piece is drawn on a player
                // (IAttachableToEntity.CollectTexturesFromCollectible), and a null there crashes the game.
                if (ProjectELook.MapFor(clientLook) == null)
                {
                    // Middle after a switch: the originals put back were replaced before the game's atlas collection
                    // at load, so they are in no atlas yet; add them now (main thread only, which a switch is).
                    if (atlasesReady) BakeLookTextures(mine2);
                    PreBakeLookTextures(capi, mine2);
                    lock (appliedLook) { foreach (CollectibleObject c in mine2) appliedLook.Add(c); }
                    return;
                }
                if (mine2.Count == 0 && types.Count == 0) return;
                ProjectELook.Result r = ProjectELook.Apply(capi, Mod.Logger, clientLook, false, mine2, types);
                lock (appliedLook) { foreach (CollectibleObject c in mine2) appliedLook.Add(c); }
                lock (clientLookLock)
                {
                    LookResult ??= new ProjectELook.Result { Look = clientLook };
                    LookResult.Models += r.Models;
                    LookResult.Textures += r.Textures;
                    LookResult.Collectibles += r.Collectibles;
                    LookResult.Entities += r.Entities;
                }
                // The look gives each block and item new texture entries. While the world loads, the game collects them
                // into its atlases right after this (that's why the hook sits on the shape loaders). After that, nothing
                // does, so a later pass (a look switch, a shape reload) has to put them into the atlases itself, or the
                // block is drawn invisible with an "Unable to initialize TextureSource" error.
                int baked = atlasesReady ? BakeLookTextures(mine2) : 0;
                PreBakeLookTextures(capi, mine2);
                LookEvent("{0}: {1} of ours, {2} models, {3} textures{4} (thread {5})", kind, mine2.Count, r.Models, r.Textures, atlasesReady ? ", " + baked + " baked into the atlases" : "", System.Threading.Thread.CurrentThread.Name ?? "?");
            }
            catch (Exception e)
            {
                Mod.Logger.Error("Could not apply the look to {0}: {1}", kind, e);
            }
        }

        /// <summary>Client: whether this player's look changes any of these entity types (worked out once; entity types are never touched on a player's game, so there is no entity hook).</summary>
        internal bool LookTouchesEntities(IEnumerable<EntityProperties> types)
        {
            try
            {
                ICoreClientAPI capi = Capi;
                if (capi == null) return false;
                string look;
                lock (clientLookLock)
                {
                    if (clientLook == null)
                    {
                        ClientConfig ??= VintageEClientConfig.Load(capi);
                        string serverLook = capi.World?.Config?.GetString(WorldLookKey, null);
                        string mine = ClientConfig.Look;
                        look = mine == VintageEClientConfig.LookServer ? ProjectELook.NormalizeLook(serverLook ?? ProjectELook.LookDefault) : ProjectELook.NormalizeLook(mine);
                    }
                    else look = clientLook;
                }
                bool touches = ProjectELook.TouchesEntities(capi, Mod.Logger, look, types);
                LookEvent("entities: the {0} look {1} entity types", look, touches ? "changes" : "leaves alone, so the entity loader is untouched");
                return touches;
            }
            catch (Exception e) { Mod.Logger.Warning("Look: could not tell whether the look touches entity types: {0}", e.Message); return false; }
        }

        /// <summary>The look in use: on the server its default for players, on a player's computer the one they see.</summary>
        public string ActiveLook { get; private set; } = ProjectELook.LookNew;

        /// <summary>How often the game's shape loaders ran through the look hook on this computer, and how many of this mod's blocks/items they carried (the doctor shows them).</summary>
        public int LookPrefixCalls { get; private set; }
        public int LookPrefixCollectibles { get; private set; }

        /// <summary>Each block and item as the server sent it, before any look touched it.</summary>
        sealed class LookOriginal
        {
            public CompositeShape Shape, ShapeInventory;
            public IDictionary<string, CompositeTexture> Textures, TexturesInventory;
            public EnumDrawType DrawType;
            public SmallBoolArray SideOpaque;
            public Cuboidf[] SelectionBoxes;
            public ModelTransform Gui, Fp, Tp, TpOff, Ground;
        }
        readonly Dictionary<CollectibleObject, LookOriginal> lookOriginals = new Dictionary<CollectibleObject, LookOriginal>();

        void SnapshotLookOriginals(IEnumerable<CollectibleObject> collectibles)
        {
            lock (lookOriginals)
            {
                foreach (CollectibleObject c in collectibles)
                {
                    if (c == null || lookOriginals.ContainsKey(c)) continue;
                    var o = new LookOriginal
                    {
                        Gui = c.GuiTransform?.Clone(), Fp = c.FpHandTransform?.Clone(), Tp = c.TpHandTransform?.Clone(), TpOff = c.TpOffHandTransform?.Clone(), Ground = c.GroundTransform?.Clone()
                    };
                    if (c is Block b)
                    {
                        o.Shape = b.Shape?.Clone(); o.ShapeInventory = b.ShapeInventory?.Clone();
                        o.Textures = b.Textures == null ? null : ProjectELook.BlockTextures(b.Textures);
                        o.TexturesInventory = b.TexturesInventory == null ? null : ProjectELook.BlockTextures(b.TexturesInventory);
                        o.DrawType = b.DrawType; o.SideOpaque = b.SideOpaque; o.SelectionBoxes = b.SelectionBoxes?.Select(x => x.Clone()).ToArray();
                    }
                    else if (c is Item it)
                    {
                        o.Shape = it.Shape?.Clone();
                        o.Textures = it.Textures == null ? null : new Dictionary<string, CompositeTexture>(it.Textures);
                    }
                    lookOriginals[c] = o;
                }
            }
        }

        /// <summary>Blocks and items carrying the current look (cleared on a switch), so the hook doesn't apply it twice.</summary>
        readonly HashSet<CollectibleObject> appliedLook = new HashSet<CollectibleObject>();

        void RestoreLookOriginals()
        {
            lock (lookOriginals)
            {
                foreach (var kv in lookOriginals)
                {
                    CollectibleObject c = kv.Key; LookOriginal o = kv.Value;
                    c.GuiTransform = o.Gui?.Clone(); c.FpHandTransform = o.Fp?.Clone(); c.TpHandTransform = o.Tp?.Clone(); c.TpOffHandTransform = o.TpOff?.Clone(); c.GroundTransform = o.Ground?.Clone();
                    if (c is Block b)
                    {
                        b.Shape = o.Shape?.Clone(); b.ShapeInventory = o.ShapeInventory?.Clone();
                        b.Textures = o.Textures == null ? null : ProjectELook.BlockTextures(o.Textures);
                        b.TexturesInventory = o.TexturesInventory == null ? null : ProjectELook.BlockTextures(o.TexturesInventory);
                        b.DrawType = o.DrawType; b.SideOpaque = o.SideOpaque; b.SelectionBoxes = o.SelectionBoxes?.Select(x => x.Clone()).ToArray();
                    }
                    else if (c is Item it)
                    {
                        it.Shape = o.Shape?.Clone();
                        it.Textures = o.Textures == null ? null : new Dictionary<string, CompositeTexture>(o.Textures);
                    }
                }
                // Originals a look replaced at load were never collected by the game, so they may be unbaked.
                if (Capi != null) PreBakeLookTextures(Capi, lookOriginals.Keys);
            }
        }

        /// <summary>
        /// Client: the look picked in .vintagee changed. Puts every block and item back as the server sent it, forgets
        /// the look worked out at join, and has the game load its shapes again (the same path as at join, through the
        /// look hook), so the new look shows at once instead of after a rejoin. Entities keep their look until a rejoin.
        /// </summary>
        public void ChangeLookNow(string why)
        {
            if (Capi == null) return;
            try
            {
                LookEvent("switch ({0})", why);
                RestoreLookOriginals();
                lock (clientLookLock) { clientLook = null; LookResult = null; }
                lock (appliedLook) appliedLook.Clear();
                ProjectELook.DisposeMeshes(Capi);
                // Apply the look here, on the main thread, to everything the game holds, and put its textures into
                // the atlases (that is GL work, so it can't run on the thread the game's item reload uses). The reload
                // then runs the hook, which sees these as already applied and leaves them be.
                var blocks = (Capi.World?.Blocks ?? new List<Block>()).Where(b => b?.Code?.Domain == ModId).Cast<CollectibleObject>().ToList();
                var items = (Capi.World?.Items ?? new List<Item>()).Where(i => i?.Code?.Domain == ModId).Cast<CollectibleObject>().ToList();
                ApplyClientLookTo("blocks (switch)", blocks, new List<EntityProperties>());
                ApplyClientLookTo("items (switch)", items, new List<EntityProperties>());
                Mod.Logger.Notification("Look: switching ({0}); reloading shapes.", why);
                ReloadShapes();
            }
            catch (Exception e) { Mod.Logger.Error("Could not switch the look: {0}", e); }
        }

        /// <summary>
        /// Has the game load its block and item shapes again and tesselate them (what ".reload shapes" does), through
        /// the game's own event, so it works before the player is in the world and chat commands run (the chat route
        /// threw at BlockTexturesLoaded).
        /// </summary>
        void ReloadShapes()
        {
            object events = null;
            try { events = Capi.World.GetType().GetField("eventManager", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(Capi.World); } catch { }
            var trigger = events?.GetType().GetMethod("TriggerReloadShapes", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (trigger != null) { trigger.Invoke(events, null); LookEvent("shapes reloaded through the game's event"); }
            else { LookEvent("shapes reloaded through .reload shapes (no event manager found)"); Capi.TriggerChatMessage(".reload shapes"); }
        }

        /// <summary>
        /// Runs the action once the game's start-up block tesselation (two thread-pool tasks) has finished, checked
        /// every 200 ms through the tesselator's own counter; at once if that can't be read.
        /// </summary>
        void WhenTesselationDone(Action action)
        {
            System.Reflection.FieldInfo field = null; object manager = null;
            try
            {
                manager = Capi.World.GetType().GetProperty("TesselatorManager", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(Capi.World)
                    ?? Capi.World.GetType().GetField("TesselatorManager", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(Capi.World);
                field = manager?.GetType().GetField("finishedAsyncBlockTesselation", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            }
            catch { }
            if (field == null) { LookEvent("tesselation counter not readable; going ahead at once"); action(); return; }
            long id = 0; int waited = 0;
            id = Capi.Event.RegisterGameTickListener(Guard.Tick(Mod.Logger, "applying the look after start-up tesselation", () =>
            {
                bool done = false;
                try { done = (int)field.GetValue(manager) >= 2; } catch { done = true; }
                waited += 200;
                if (!done && waited < 120000) return;
                Capi.Event.UnregisterGameTickListener(id);
                LookEvent("start-up tesselation {0} after {1} ms", done ? "finished" : "not reported finished, going ahead anyway", waited);
                action();
            }), 200);
        }

        static void PreBakeLookTextures(ICoreClientAPI capi, IEnumerable<CollectibleObject> collectibles)
        {
            foreach (CollectibleObject c in collectibles)
            {
                var sets = new List<IDictionary<string, CompositeTexture>>();
                if (c is Block b) { if (b.Textures != null) sets.Add(b.Textures); if (b.TexturesInventory != null) sets.Add(b.TexturesInventory); }
                else if (c is Item it && it.Textures != null) sets.Add(it.Textures);
                foreach (var set in sets)
                    foreach (CompositeTexture ct in set.Values)
                    {
                        if (ct?.Base == null || ct.Baked != null) continue;
                        try { ct.Bake(capi.Assets); } catch { }
                    }
            }
        }

        /// <summary>True once the world is in: the game's texture atlases exist, so textures a look adds later can be baked into them.</summary>
        bool atlasesReady;

        /// <summary>
        /// Puts every texture these blocks and items now use into the game's atlases, including inventory textures and
        /// alternates, the way the game does when a world loads. Returns how many. (CompositeTexture.RuntimeBake can't
        /// be used: it reads the file by its bare name, without textures/ and .png, and fails for every texture.)
        /// </summary>
        int BakeLookTextures(IEnumerable<CollectibleObject> collectibles)
        {
            int baked = 0;
            foreach (CollectibleObject c in collectibles)
            {
                if (c == null) continue;
                ITextureAtlasAPI atlas = c is Block ? Capi.BlockTextureAtlas : Capi.ItemTextureAtlas;
                var sets = new List<IDictionary<string, CompositeTexture>>();
                if (c is Block b) { if (b.Textures != null) sets.Add(b.Textures); if (b.TexturesInventory != null) sets.Add(b.TexturesInventory); }
                else if (c is Item it && it.Textures != null) sets.Add(it.Textures);
                foreach (var set in sets)
                    foreach (CompositeTexture ct in set.Values)
                    {
                        if (ct?.Base == null) continue;
                        try
                        {
                            ct.Bake(Capi.Assets);
                            if (BakeOne(atlas, ct.Baked)) baked++;
                            if (ct.Baked?.BakedVariants != null) foreach (BakedCompositeTexture v in ct.Baked.BakedVariants) if (BakeOne(atlas, v)) baked++;
                        }
                        catch (Exception e) { Mod.Logger.Warning("Look: could not add {0} to the atlas: {1}", ct.Base, e.Message); }
                    }
            }
            return baked;
        }

        static bool BakeOne(ITextureAtlasAPI atlas, BakedCompositeTexture btex)
        {
            if (btex?.BakedName == null) return false;
            // GetOrInsertTexture adds textures/ and .png itself (given them, it looked for textures/textures/…).
            if (!atlas.GetOrInsertTexture(btex.BakedName, out int subId, out _)) return false;
            btex.TextureSubId = subId;
            return true;
        }

        /// <summary>What happened to the look on this computer, in order (the doctor shows it): the early pass, each hook call, any switch.</summary>
        public readonly List<string> LookTrail = new List<string>();

        string LookTrailText() { lock (LookTrail) return string.Join(";", LookTrail); }

        void LookEvent(string format, params object[] args)
        {
            string line = DateTime.Now.ToString("HH:mm:ss") + " " + string.Format(format, args).Replace('|', '/').Replace(';', ',');
            lock (LookTrail) { if (LookTrail.Count >= 24) LookTrail.RemoveAt(0); LookTrail.Add(line); }
        }

        /// <summary>What the look changed at start-up on this player's computer (null for the Middle look).</summary>
        public ProjectELook.Result LookResult { get; private set; }

        /// <summary>Server self-test only: each look applied to copies of Vintage-E's blocks and items at start-up.</summary>
        public Dictionary<string, ProjectELook.Result> TestLooks { get; } = new Dictionary<string, ProjectELook.Result>();

        /// <summary>VintagestoryData/ModData/vintagee: where the CSV files, dumps, self-test and cache go (created if needed).</summary>
        public static string DataFolder(ICoreAPI api) => api.GetOrCreateDataPath(System.IO.Path.Combine("ModData", ModId));

        VintageEConfig PeekConfig(ICoreServerAPI sapi)
        {
            if (sapi == null) return null;
            try { return sapi.LoadModConfig<VintageEConfig>(ConfigFile); }
            catch { return null; } // LoadConfig reports a broken file later
        }

        /// <summary>Start-up steps of this mod that threw (each is run on its own, so one failing does not take the rest down). The doctor shows them.</summary>
        public readonly List<string> StartupErrors = new List<string>();
        /// <summary>Set when the mapping did not run at the game's normal start-up step and ran later instead; says what triggered it.</summary>
        public string MappingLateReason { get; private set; }
        /// <summary>True when another mod had already registered /emc before this one.</summary>
        public bool CommandConflict { get; set; }
        bool mappingAttempted;

        /// <summary>Runs one start-up step on its own: a crash in it is logged and remembered for the doctor, and the next step still runs.</summary>
        void Step(string name, Action action)
        {
            try { action(); }
            catch (Exception e)
            {
                StartupErrors.Add(name + ": " + e.GetType().Name + ": " + e.Message);
                Mod.Logger.Error("Vintage-E start-up step '{0}' failed; the rest of the mod still starts. {1}", name, e);
            }
        }

        public override void StartServerSide(ICoreServerAPI sapi)
        {
            Sapi = sapi;
            Config = LoadConfig(sapi);
            // Refusals are kept in a static list: a previous world's (single player) must not show in this one's watch.
            EmcDiagnose.ClearRefusals();
            Step("services", () =>
            {
                Transmutation = new TransmutationService(this, sapi);
                TabletMining.Start(this, sapi); // "Burn what I mine" (1.29.3)
                EmcCrafting = new EmcCraft(this, sapi);
                Trinkets = new TrinketEffects(this, sapi);
                Quivers = new MatterQuivers(this, sapi);
                sapi.Event.RegisterGameTickListener(Guard.Tick(Mod.Logger, "restocking the matter quivers", Quivers.Tick), MatterQuivers.TickMs);
                ContainerRepair = new ContainerRepair(this, sapi);
            });

            Step("network", () =>
            {
                serverChannel = sapi.Network.GetChannel(ChannelName);
                serverChannel.SetMessageHandler<TransmuteRequestPacket>(Guard.FromPlayer<TransmuteRequestPacket>(Mod.Logger, (p, k) => Transmutation?.OnRequest(p, k)));
                serverChannel.SetMessageHandler<EmcSetValuePacket>(Guard.FromPlayer<EmcSetValuePacket>(Mod.Logger, OnSetValueRequest));
                serverChannel.SetMessageHandler<EmcBlacklistPacket>(Guard.FromPlayer<EmcBlacklistPacket>(Mod.Logger, OnBlacklistRequest));
                serverChannel.SetMessageHandler<FireProjectilePacket>(Guard.FromPlayer<FireProjectilePacket>(Mod.Logger, OnFireProjectile));
                serverChannel.SetMessageHandler<KeyActionPacket>(Guard.FromPlayer<KeyActionPacket>(Mod.Logger, OnKeyAction));
                serverChannel.SetMessageHandler<EmcContentsSetPacket>(Guard.FromPlayer<EmcContentsSetPacket>(Mod.Logger, OnContentsSetRequest));
                serverChannel.SetMessageHandler<EmcConfigSetPacket>(Guard.FromPlayer<EmcConfigSetPacket>(Mod.Logger, OnConfigSetRequest));
                serverChannel.SetMessageHandler<EmcRecipeEditPacket>(Guard.FromPlayer<EmcRecipeEditPacket>(Mod.Logger, OnRecipeEditRequest));
                serverChannel.SetMessageHandler<EmcItemStateRequestPacket>(Guard.FromPlayer<EmcItemStateRequestPacket>(Mod.Logger, OnItemStateRequest));
                serverChannel.SetMessageHandler<EmcItemEditPacket>(Guard.FromPlayer<EmcItemEditPacket>(Mod.Logger, OnItemEditRequest));
                serverChannel.SetMessageHandler<EmcDumpRequestPacket>(Guard.FromPlayer<EmcDumpRequestPacket>(Mod.Logger, OnDumpRequest));
                serverChannel.SetMessageHandler<EmcCompatSetPacket>(Guard.FromPlayer<EmcCompatSetPacket>(Mod.Logger, OnCompatSetRequest));
                serverChannel.SetMessageHandler<EmcDiagnoseRequestPacket>(Guard.FromPlayer<EmcDiagnoseRequestPacket>(Mod.Logger, OnDiagnoseRequest));
                serverChannel.SetMessageHandler<EmcCraftPacket>(Guard.FromPlayer<EmcCraftPacket>(Mod.Logger, (p, k) => EmcCrafting?.OnPacket(p, k)));
                serverChannel.SetMessageHandler<AlchemicalBookRequestPacket>(Guard.FromPlayer<AlchemicalBookRequestPacket>(Mod.Logger, (p, k) => AlchemicalBooks.OnRequest(this, Sapi, p, k)));
            });

            // Every mod has registered its recipes by the time the game starts running, so map then. If another mod
            // crashes in that same start-up step and the game never gets to ours, the first game tick or the first
            // player to join starts the mapping instead, and the doctor says so.
            Step("start-up hooks", () =>
            {
                sapi.Event.RegisterEventBusListener(OnMethodsChanged, 0.5, MethodRegistry.ChangedEvent);
                sapi.Event.ServerRunPhase(EnumServerRunPhase.RunGame, () =>
                {
                    Trinkets?.ReconcileAfterStart();
                    Guard.Run(Mod.Logger, "checking that Ancient Armory's items loaded", () =>
                    {
                        ArmoryCheck = AncientArmoryCheck.Look(sapi);
                        if (ArmoryCheck.Broken) Mod.Logger.Warning("{0}", AncientArmoryCheck.Message(ArmoryCheck, "en", admin: true));
                    });
                    Guard.Run(Mod.Logger, "looking for the mod Storage Tweaks", () => LookForStorageTweaks());
                    EnsureMapped(null);
                    if (Config.SelfTestOnStart) sapi.Event.RegisterCallback(Guard.Tick(Mod.Logger, "starting the self-test", () => new SelfTest(this, sapi).Start()), 5000);
                });
                long tick = 0;
                tick = sapi.Event.RegisterGameTickListener(Guard.Tick(Mod.Logger, "the EMC mapping on the first game tick", () =>
                {
                    sapi.Event.UnregisterGameTickListener(tick);
                    EnsureMapped("the first game tick");
                }), 1000);
            });
            Step("player hooks", () =>
            {
                // Each part of joining and leaving on its own (1.25.2): one that fails is logged and the rest still run.
                sapi.Event.PlayerDisconnect += player =>
                {
                    Guard.Run(Mod.Logger, "closing a leaving player's Emc Craft grid", () => EmcCrafting?.OnPlayerLeft(player));
                    PlayerEmc.ForgetPending(player?.PlayerUID);
                    Quivers?.Forget(player?.PlayerUID);
                };
                // Each player's own EMC and knowledge go to their game alone, as they change (see PlayerEmc).
                sapi.Event.RegisterGameTickListener(Guard.Tick(Mod.Logger, "sending players their EMC", FlushPlayerEmc), 50);
                sapi.Event.PlayerNowPlaying += player =>
                {
                    Guard.Run(Mod.Logger, "the EMC mapping for the first player joining", () => EnsureMapped("the first player joining"));
                    Guard.Run(Mod.Logger, "setting up a joining player's Emc Craft grid", () => EmcCrafting?.OnPlayerJoined(player));
                    try
                    {
                        int gone = PlayerEmc.Tidy(player, sapi.World);
                        if (gone > 0) sapi.Logger.Notification("Vintage-E: tidied {0}'s knowledge: {1} duplicate entries (freshness, fill level, or the same clutter picked up and from the creative inventory) merged", player.PlayerName, gone);
                    }
                    catch (Exception e) { sapi.Logger.Warning("Vintage-E: tidying {0}'s knowledge: {1}", player.PlayerName, e.Message); }
                    try { SendPlayerEmc(player, everything: true); }
                    catch (Exception e) { sapi.Logger.Warning("Vintage-E: sending {0} their EMC and knowledge: {1}", player.PlayerName, e.Message); }
                    Guard.Run(Mod.Logger, "giving a joining player Vintage-E's fall and fire protection", () =>
                    {
                        if (player.Entity != null && player.Entity.GetBehavior<EntityBehaviorVintageE>() == null)
                        {
                            // First in line: the game's health behaviour takes the damage off in its own turn, so fall and fire
                            // protection has to zero the damage before it gets there.
                            var bh = new EntityBehaviorVintageE(player.Entity);
                            player.Entity.SidedProperties.Behaviors.Insert(0, bh);
                            player.Entity.CacheServerBehaviors();
                        }
                    });
                    Guard.Run(Mod.Logger, "sending a joining player the EMC values", () =>
                    {
                        SendEmcTable(player);
                        if (Trinkets != null && Trinkets.WatchTimeModifier != 0) serverChannel?.SendPacket(new WatchSpeedPacket { Modifier = Trinkets.WatchTimeModifier }, player);
                        Announce(player, LastReport, joining: true);
                    });
                    Guard.Run(Mod.Logger, "telling a joining player that Ancient Armory's items didn't load", () => TellAboutAncientArmory(player));
                    Guard.Run(Mod.Logger, "asking a joining admin about the mod Storage Tweaks", () => AskAboutStorageTweaks(player));
                };
            });

            Step("commands", () => EmcCommands.Register(this, sapi));
            // With Vintage Doctor installed the EMC doctor's pages are shown in its window (see DoctorBridge).
            Step("the doctor's handover", () => Doctor = DoctorBridge.ForServer(this, sapi));
            OnEmcTableUpdated += () => ItemEmcGadget.SetDiviningDurability(sapi.World, Emc);
        }

        /// <summary>Runs the start-up mapping once. <paramref name="lateTrigger"/> is null for the normal step; anything else means that step was missed.</summary>
        void EnsureMapped(string lateTrigger)
        {
            if (mappingAttempted) return;
            mappingAttempted = true;
            // Crafting methods again, now that every mod's recipes are in (some come after AssetsFinalize); switching
            // something off twice is harmless.
            try
            {
                string methods = CraftingRoutes.Normalize(Config?.CraftingMethods);
                int props = CraftingRoutes.ApplyProperties(Sapi, methods), recipes = CraftingRoutes.ApplyRecipes(Sapi, methods);
                if (props + recipes > 0) Mod.Logger.Notification("Crafting methods: {0}: {1} more item properties and {2} more recipes switched off before the mapping.", methods, props, recipes);
            }
            catch (Exception e) { Mod.Logger.Warning("Crafting methods could not be applied before the mapping: {0}", e.Message); }
            // Other mods' crafting methods: every mod has registered its listener by now.
            CollectMethods(lateTrigger == null ? "server start" : "late start");
            if (lateTrigger != null)
            {
                MappingLateReason = lateTrigger;
                Mod.Logger.Warning("EMC mapping did not run at the game's start-up step; running it now ({0}). Another mod most likely crashed during start-up before the game reached Vintage-E. /emc diagnose shows which.", lateTrigger);
            }
            RecalculateEmc(lateTrigger == null ? "server start" : "late start (" + lateTrigger + ")", allowCache: true);
        }

        readonly Dictionary<string, long> lastShot = new Dictionary<string, long>();

        /// <summary>The fire-projectile key: the held lens, amulet or ring shoots (at most 4 times a second).</summary>
        void OnFireProjectile(IServerPlayer player, FireProjectilePacket packet)
        {
            ItemSlot slot = player?.InventoryManager?.ActiveHotbarSlot;
            if (!(slot?.Itemstack?.Collectible is IVintageEShooter shooter) || !shooter.CanShoot(slot)) return;
            long now = Sapi.World.ElapsedMilliseconds;
            if (lastShot.TryGetValue(player.PlayerUID, out long last) && now - last < 250) return;
            lastShot[player.PlayerUID] = now;
            shooter.Shoot(player, slot);
        }

        readonly Dictionary<string, long> lastKey = new Dictionary<string, long>();

        /// <summary>
        /// ProjectE's other keys, on the server: the extra function and the charge of the held item, and the gem
        /// helmet's night vision and the gem leggings' step assist (at most 5 presses a second).
        /// </summary>
        void OnKeyAction(IServerPlayer player, KeyActionPacket packet)
        {
            if (player?.Entity == null || packet?.Action == null) return;
            long now = Sapi.World.ElapsedMilliseconds;
            string k = player.PlayerUID + "/" + packet.Action;
            if (lastKey.TryGetValue(k, out long last) && now - last < 200) return;
            lastKey[k] = now;
            string lang = player.LanguageCode;
            ItemSlot slot = player.InventoryManager?.ActiveHotbarSlot;
            string message = null;
            switch (packet.Action)
            {
                case "extra":
                    var extra = slot?.Itemstack?.Collectible == null ? null
                        : slot.Itemstack.Collectible as IExtraFunctionItem ?? slot.Itemstack.Collectible.CollectibleBehaviors.OfType<IExtraFunctionItem>().FirstOrDefault();
                    extra?.DoExtraFunction(player, slot);
                    break;
                case "charge":
                case "uncharge":
                    var charge = slot?.Itemstack?.Collectible == null ? null
                        : slot.Itemstack.Collectible as IChargeableItem ?? slot.Itemstack.Collectible.CollectibleBehaviors.OfType<IChargeableItem>().FirstOrDefault();
                    if (charge == null || charge.MaxCharge(slot) <= 0) break;
                    int was = charge.GetCharge(slot), want = GameMath.Clamp(was + (packet.Action == "charge" ? 1 : -1), 0, charge.MaxCharge(slot));
                    if (want != was)
                    {
                        charge.SetCharge(slot, want);
                        PESounds.Play(Sapi.World, want > was ? PESounds.Charge : PESounds.Uncharge, want > was ? "game:sounds/effect/latch" : "game:sounds/effect/woodswitch", player.Entity, 8, 0.6f);
                    }
                    message = Lang.GetL(lang, "vintagee:charge-level", charge.GetCharge(slot), charge.MaxCharge(slot));
                    break;
                case "nightvision":
                    message = GemArmor.Toggle(player, true);
                    break;
                case "stepassist":
                    message = GemArmor.Toggle(player, false);
                    break;
            }
            if (message != null) serverChannel?.SendPacket(new KeyActionPacket { Action = packet.Action, Message = message }, player);
        }

        VintageEConfig LoadConfig(ICoreServerAPI sapi)
        {
            VintageEConfig cfg = null;
            bool broken = false;
            try
            {
                cfg = sapi.LoadModConfig<VintageEConfig>(ConfigFile);
            }
            catch (Exception e)
            {
                broken = true;
                ConfigLoadError = e.Message;
                Mod.Logger.Error("Could not read ModConfig/{0}, using defaults for this session (the file is left untouched so you can fix it): {1}", ConfigFile, e.Message);
            }
            cfg ??= new VintageEConfig();
            cfg.Normalize();
            if (!broken) SaveConfig(cfg); // writes the file on first run and adds any new settings
            return cfg;
        }

        /// <summary>Re-reads ModConfig/vintagee.json (after editing it by hand) and applies it. Returns an error message, or null.</summary>
        public string ReloadConfig(IServerPlayer forPlayer = null)
        {
            VintageEConfig cfg;
            try
            {
                cfg = Sapi.LoadModConfig<VintageEConfig>(ConfigFile);
            }
            catch (Exception e)
            {
                return "Could not read ModConfig/" + ConfigFile + ": " + e.Message;
            }
            if (cfg == null) return "ModConfig/" + ConfigFile + " is missing.";
            cfg.Normalize();
            Config = cfg;
            Trinkets?.ResetHostile();
            ContainerRepair?.Reset();
            // For a player the mapping runs in the background: what it doesn't decide takes effect now.
            if (forPlayer != null && Emc.Count > 0) RefreshMirroredSettings();
            RemapFor(forPlayer, "config reloaded");
            return null;
        }

        public void SaveConfig(VintageEConfig cfg = null)
        {
            try { Sapi?.StoreModConfig(cfg ?? Config, ConfigFile); }
            catch (Exception e) { Mod.Logger.Warning("Could not write ModConfig/{0}: {1}", ConfigFile, e.Message); }
        }

        /// <summary>
        /// Runs the recipe-graph mapper (or, with <paramref name="allowCache"/>, reuses the saved values if nothing that
        /// affects them has changed) and pushes the result to every connected player.
        /// </summary>
        /// <summary>What the mapping was doing last, for the error when it fails outside the solver.</summary>
        string mappingStage;

        public EmcMappingReport RecalculateEmc(string reason, bool allowCache = false)
        {
            try
            {
                return RecalculateEmcInner(reason, allowCache);
            }
            catch (Exception e)
            {
                LastMappingError = (mappingStage ?? "mapping") + ": " + e.GetType().Name + ": " + e.Message;
                LastMappingErrorAt = DateTime.Now;
                Mod.Logger.Error("EMC mapping failed ({0}) while {1}: {2}", reason, mappingStage ?? "mapping", e);
                return null;
            }
        }

        EmcMappingReport RecalculateEmcInner(string reason, bool allowCache)
        {
            var sw = Stopwatch.StartNew();
            // A mapping on the game thread is the newest word: a background one started before it is stale and is
            // thrown away when it comes in (its config may be older than the change this one carries).
            int serial = ++mappingSerial;
            EmcMappingReport report = ComputeMapping(reason, allowCache, out string fingerprint);
            if (report == null) return null;
            EmcMappingReport applied = ApplyMapping(report, fingerprint, reason, sw);
            appliedSerial = serial;
            return applied;
        }

        /// <summary>Counts mappings started; a background result is applied only if nothing newer was applied meanwhile.</summary>
        int mappingSerial, appliedSerial;

        /// <summary>Set by the doctor's fixes instead of remapping on the spot; the request path then maps in the background.</summary>
        public string PendingRemap { get; private set; }
        public void RequestRemap(string reason) => PendingRemap = reason;

        bool mappingInFlight;
        /// <summary>True while a background mapping is running (the doctor's fixes and /emc recalc use it so the game doesn't pause).</summary>
        public bool MappingInFlight => mappingInFlight;

        /// <summary>
        /// Maps on a worker thread and applies the result on the game thread, so a long mapping doesn't stop the
        /// world. <paramref name="then"/> runs on the game thread with the applied report (null if it failed).
        /// Only one background mapping runs at a time; a second request while one runs waits for it and then runs.
        /// </summary>
        public void RecalculateEmcAsync(string reason, Action<EmcMappingReport> then = null, bool allowCache = false)
        {
            if (mappingInFlight)
            {
                // Wait for the running one, then go: the caller's change (a pin, a removed key) must be in the next
                // mapping. Everything that asks while one runs shares that next mapping: five clicks in a list are
                // one more mapping, not five.
                waitingRemaps.Add((reason, then));
                return;
            }
            mappingInFlight = true;
            int serial = ++mappingSerial;
            var sw = Stopwatch.StartNew();
            VintageEConfig snapshot = ConfigSnapshot();
            System.Threading.Tasks.Task.Run(() =>
            {
                EmcMappingReport computed = null;
                string fingerprint = null;
                try { computed = ComputeMapping(reason, allowCache, out fingerprint, snapshot); }
                catch (Exception e)
                {
                    LastMappingError = (mappingStage ?? "mapping") + ": " + e.GetType().Name + ": " + e.Message;
                    LastMappingErrorAt = DateTime.Now;
                    Mod.Logger.Error("EMC mapping failed ({0}) while {1}: {2}", reason, mappingStage ?? "mapping", e);
                }
                try
                {
                    Sapi.Event.EnqueueMainThreadTask(() =>
                    {
                        EmcMappingReport applied = null;
                        try
                        {
                            if (computed != null && appliedSerial > serial)
                            {
                                // The newer one was mapped from the settings as they were after this one started, so it has this one's change too.
                                Mod.Logger.Notification("EMC: a background mapping ({0}) finished after a newer one was applied; its result is dropped.", reason);
                                applied = LastReport;
                            }
                            else if (computed != null) { applied = ApplyMapping(computed, fingerprint, reason, sw); appliedSerial = serial; }
                        }
                        catch (Exception e)
                        {
                            LastMappingError = (mappingStage ?? "applying") + ": " + e.GetType().Name + ": " + e.Message;
                            LastMappingErrorAt = DateTime.Now;
                            Mod.Logger.Error("EMC mapping failed ({0}) while {1}: {2}", reason, mappingStage ?? "applying", e);
                        }
                        finally { mappingInFlight = false; }
                        try { then?.Invoke(applied); }
                        catch (Exception e) { Mod.Logger.Error("Vintage-E: after the mapping ({0}): {1}", reason, e); }
                        StartWaitingRemaps();
                    }, "vintagee-mapping");
                }
                catch (Exception e)
                {
                    // The server is going down (nothing takes main-thread tasks any more): don't leave the flag stuck.
                    mappingInFlight = false;
                    Mod.Logger.Warning("EMC: could not hand the mapping ({0}) to the game thread: {1}", reason, e.Message);
                }
            });
        }

        /// <summary>Remaps asked for while a background mapping was running, with what each wants done afterwards.</summary>
        readonly List<(string reason, Action<EmcMappingReport> then)> waitingRemaps = new List<(string reason, Action<EmcMappingReport> then)>();

        /// <summary>One background mapping for everything that waited on the last one. Game thread.</summary>
        void StartWaitingRemaps()
        {
            if (waitingRemaps.Count == 0 || mappingInFlight) return;
            var batch = waitingRemaps.ToArray();
            waitingRemaps.Clear();
            string reason = batch.Length == 1 ? batch[0].reason : batch[batch.Length - 1].reason + " (and " + (batch.Length - 1) + " more changes)";
            RecalculateEmcAsync(reason, report =>
            {
                foreach (var waiting in batch)
                {
                    try { waiting.then?.Invoke(report); }
                    catch (Exception e) { Mod.Logger.Error("Vintage-E: after the mapping ({0}): {1}", waiting.reason, e); }
                }
            });
        }

        /// <summary>
        /// Works the values out again after a change someone made, then runs <paramref name="done"/> on the game
        /// thread with the new report (null if the mapping failed).
        /// <para>For a player (a click in a window, a command they typed) the mapping runs on a worker thread, so the
        /// world doesn't stop for everyone while it does - until 1.21.1 each of these held the game thread for the
        /// whole mapping, 1.3 seconds in a base game and 20 with fifty mods. With no player (the console, the
        /// self-test) it runs here and now, as before, and <paramref name="done"/> has run when this returns.</para>
        /// </summary>
        public void RemapFor(IServerPlayer player, string reason, Action<EmcMappingReport> done = null)
        {
            if (player == null || Sapi == null)
            {
                EmcMappingReport report = RecalculateEmc(reason);
                done?.Invoke(report);
                return;
            }
            // A word only when the wait will be noticed: the last mapping was slow, or this one has to queue.
            long last = LastReport?.Milliseconds ?? 0;
            if (last >= 3000 || mappingInFlight)
            {
                try { player.SendMessage(GlobalConstants.GeneralChatGroup, Lang.GetL(player.LanguageCode, "vintagee:remap-working", Math.Max(1, (last + 500) / 1000)), EnumChatType.Notification); }
                catch { /* they left */ }
            }
            RecalculateEmcAsync(reason, done);
        }

        /// <summary>
        /// The slow half of a mapping: loads the value files if needed, tries the cache, runs the mapper. Touches
        /// nothing the game is using, so it can run on a worker thread. Null (and LastMappingError set) on failure.
        /// </summary>
        public EmcMappingReport ComputeMapping(string reason, bool allowCache, out string fingerprint, VintageEConfig snapshot = null)
        {
            fingerprint = null;
            // The live config's lists and tables are edited on the game thread (a pin, a blacklist click) while a
            // background mapping enumerates them, which throws "collection was modified" and fails the mapping. The
            // mapper therefore works on a copy taken when the mapping starts.
            VintageEConfig config = snapshot ?? ConfigSnapshot();
            // One set of other mods' methods for the fingerprint, the mapping and the report, though a collect may replace Methods meanwhile.
            MethodSnapshot methods = Methods ?? MethodSnapshot.Empty;
            var clock = Stopwatch.StartNew();
            long rulesMs = 0, fingerprintMs = 0;
            mappingStage = "loading the value files";
            if (Rules.LoadedFiles.Count == 0 || Rules.DisabledKey != EmcRuleSet.DisabledKeyOf(config.DisabledCompat))
            {
                Rules = EmcRuleSet.Load(Sapi, Mod.Logger, config.DisabledCompat);
                worldTransmutation = null;
            }
            rulesMs = clock.ElapsedMilliseconds;
            var mapper = new EmcMapper(Sapi, config, Rules, Mod.Logger) { Methods = methods };
            EmcMappingReport report = null;
            mappingStage = "checking the value cache";
            if (config.CacheEmcValues)
            {
                try
                {
                    fingerprint = EmcCache.Fingerprint(Sapi, this, Mod.Logger, config, methods);
                    fingerprintMs = clock.ElapsedMilliseconds - rulesMs;
                    if (allowCache && EmcCache.TryLoad(Sapi, fingerprint, Mod.Logger, out EmcCacheFile cached, out var cachedValues, out var cachedVariants))
                    {
                        report = mapper.FromValues(cachedValues);
                        report.Methods = methods;
                        report.Variants = cachedVariants;
                        EmcCache.CopyCounts(cached, report);
                        EmcCache.CopyAnalysis(cached, report, Sapi.World);
                    }
                }
                catch (Exception e)
                {
                    Mod.Logger.Warning("EMC cache check failed, remapping: {0}", e.Message);
                    fingerprint = null;
                }
            }
            if (report == null)
            {
                mappingStage = "mapping";
                try
                {
                    report = mapper.Run();
                }
                catch (Exception e)
                {
                    LastMappingError = e.GetType().Name + ": " + e.Message;
                    LastMappingErrorAt = DateTime.Now;
                    Mod.Logger.Error("EMC mapping failed ({0}): {1}", reason, e);
                    return null;
                }
                long beforeSave = clock.ElapsedMilliseconds;
                if (config.CacheEmcValues && fingerprint != null) EmcCache.Save(Sapi, fingerprint, report, Mod.Logger);
                if (config.CacheEmcValues && fingerprint != null) report.AddTiming("writing the cache", clock.ElapsedMilliseconds - beforeSave);
            }
            if (rulesMs > 0) report.Timings.Insert(0, new KeyValuePair<string, long>("value files", rulesMs));
            if (config.CacheEmcValues) report.Timings.Insert(0, new KeyValuePair<string, long>("cache fingerprint", fingerprintMs));
            return report;
        }

        /// <summary>A deep copy of the server config (through JSON), for work on other threads.</summary>
        public VintageEConfig ConfigSnapshot()
        {
            try
            {
                var copy = Newtonsoft.Json.JsonConvert.DeserializeObject<VintageEConfig>(Newtonsoft.Json.JsonConvert.SerializeObject(Config));
                if (copy != null) { copy.Normalize(); return copy; }
            }
            catch (Exception e) { Mod.Logger.Warning("EMC: could not copy the settings for the mapping: {0}", e.Message); }
            return Config;
        }

        /// <summary>The fast half: puts the mapped values into play. Game thread only.</summary>
        EmcMappingReport ApplyMapping(EmcMappingReport report, string fingerprint, string reason, Stopwatch sw)
        {
            mappingStage = "building the stack data (contents, materials)";
            Emc.Replace(report.Values);
            Emc.SetConfidence(report.Confidence);
            MirrorSettings();
            Emc.World = Sapi.World;
            long beforeStackData = sw.ElapsedMilliseconds;
            BuildStackData(report);
            report.AddTiming("contents and materials table", sw.ElapsedMilliseconds - beforeStackData);
            sw.Stop();
            report.Milliseconds = sw.ElapsedMilliseconds;
            report.MappedAt = DateTime.Now;
            lock (MappingHistory)
            {
                MappingHistory.Add((report.MappedAt, reason, report.Milliseconds, report.FromCache));
                if (MappingHistory.Count > 50) MappingHistory.RemoveAt(0);
            }
            // What follows the mapping proper is timed too: it runs on the game thread whoever did the mapping.
            var after = Stopwatch.StartNew();
            mappingStage = "writing the value snapshot";
            SnapshotValues(report);
            report.AddTiming("(after) value snapshot", after.ElapsedMilliseconds);
            mappingStage = "logging the coverage";
            if (report.FromCache)
            {
                Mod.Logger.Notification("EMC values loaded from cache ({0}) in {1} ms: {2} valued collectibles. Nothing that affects them has changed since they were mapped ({3}); /emc recalc forces a fresh mapping.",
                    reason, report.Milliseconds, report.Values.Count, report.CachedAt);
            }
            else Mod.Logger.Notification(
                "EMC mapped ({0}) in {1} ms: {2} valued collectibles ({3} base, {4} from recipes/processing, {5} inferred backwards), {6} conversions from {7} sources.",
                reason, report.Milliseconds, report.Values.Count, report.BaseCount, report.DerivedCount, report.InferredCount,
                report.ConversionCount, report.SourceCount);
            if (report.RelativeCount > 0 || report.SiblingCount > 0 || report.FallbackCount > 0 || report.TraderCount > 0 || report.DefaultCount > 0 || report.GuessCount > 0)
            {
                Mod.Logger.Notification("EMC: items with no recipe path: {0} valued by relativeValues rules, {1} from trader prices, {2} from a variant that only looks or sits differently, {3} other mods' variants of base-game families, {4} as fuel, {5} as food, {6} guessed from other variants, {7} from defaultValues, {8} got the configured FallbackValue.",
                    report.RelativeCount, report.TraderCount, report.SiblingCount, report.OtherModCount, report.FuelCount, report.FoodCount, report.GuessCount, report.DefaultCount, report.FallbackCount);
            }
            if (report.CompatUsed.Count > 0)
            {
                Mod.Logger.Notification("EMC: compatibility values in use for {0}. /emc compat lists every compatibility file and can switch them off.",
                    string.Join(", ", report.CompatUsed.Select(kv => CompatName(kv.Key) + " (" + kv.Value + " items)")));
            }
            var data = Emc.StackData;
            Mod.Logger.Notification("EMC: {0} blocks/items hold contents or keep a material ({1} item only, {2} item + contents, {3} item price only); {4} have material-specific values.",
                data.Kinds.Count, data.Kinds.Keys.Count(c => data.ModeOf(c) == StackDataMode.Item), data.Kinds.Keys.Count(c => data.ModeOf(c) == StackDataMode.Full),
                data.Kinds.Keys.Count(c => data.ModeOf(c) == StackDataMode.ItemPrice), data.Variants.Count);
            long lap = after.ElapsedMilliseconds;
            LogCoverage(report);
            report.AddTiming("(after) coverage log and missing file", after.ElapsedMilliseconds - lap);
            LastReport = report;
            if (Config.CheckupOnStart)
            {
                lap = after.ElapsedMilliseconds;
                try
                {
                    CheckupProblems = EmcDiagnose.CountProblems(this, Sapi);
                    if (CheckupProblems > 0) Mod.Logger.Notification("EMC check-up: {0} thing(s) worth fixing. /emc diagnose lists them with their fixes.", CheckupProblems);
                }
                catch (Exception e) { Mod.Logger.Warning("EMC check-up failed: {0}", e.Message); }
                report.AddTiming("(after) check-up", after.ElapsedMilliseconds - lap);
            }
            if (Config.DumpValuesOnStart)
            {
                lap = after.ElapsedMilliseconds;
                string file = WriteValuesFile(report);
                if (file != null) Mod.Logger.Notification("EMC values written to {0}", file);
                report.AddTiming("(after) value files (DumpValuesOnStart)", after.ElapsedMilliseconds - lap);
            }
            if (report.LoopFrozen > 0 || report.UnstableRemoved > 0)
            {
                Mod.Logger.Notification("EMC: {0} items sit in self-cheapening recipe loops and keep their first value ({1} of them only settled that way at the end); {2} had to be dropped.", report.LoopFrozen, report.KeptAtFirstValue, report.UnstableRemoved);
            }
            if (report.Loops.Count > 0)
            {
                Mod.Logger.Notification("EMC: {0} value loops keep items from getting a value (each is only made from the next): {1}. /emc loop lists them all.",
                    report.Loops.Count, string.Join(" | ", report.Loops.Take(5).Select(MissingAnalysis.LoopText)));
            }

            lap = after.ElapsedMilliseconds;
            serverChannel?.BroadcastPacket(Emc.ToPacket());
            OnEmcTableUpdated?.Invoke();
            report.AddTiming("(after) sending the table", after.ElapsedMilliseconds - lap);
            if (report.Timings.Count > 0) Mod.Logger.Notification("EMC mapping time: {0}.", report.TimingText());
            // Players joining later get the same line from PlayerNowPlaying.
            foreach (IPlayer online in Sapi.World.AllOnlinePlayers ?? Array.Empty<IPlayer>())
            {
                if (online is IServerPlayer sp && sp.ConnectionState == EnumClientState.Playing) Announce(sp, report);
            }
            return report;
        }

        /// <summary>Works out which items carry contents/materials and their modes (cheap; no remapping needed).</summary>
        public void BuildStackData(EmcMappingReport report = null)
        {
            report ??= LastReport;
            try
            {
                Emc.StackData = StackDataTable.Build(Sapi.World, Rules, Config, report?.Variants);
            }
            catch (Exception e)
            {
                Mod.Logger.Error("Could not work out which items keep their contents: {0}", e);
            }
            BuildNoTransmute();
        }

        /// <summary>Matches the NoTransmute setting to blocks/items.</summary>
        public void BuildNoTransmute()
        {
            var set = new HashSet<CollectibleObject>();
            if (Config?.NoTransmute != null && Config.NoTransmute.Count > 0)
            {
                var index = new CollectibleIndex(Sapi.World.Collectibles);
                foreach (string pattern in Config.NoTransmute) set.UnionWith(index.Match(pattern));
            }
            Emc.NoTransmute = set;
        }

        /// <summary>Adds or removes codes on the NoTransmute list, saves the config and tells every client.</summary>
        public void SetNoTransmute(IEnumerable<string> configKeys, bool add)
        {
            foreach (string key in configKeys)
            {
                if (string.IsNullOrEmpty(key)) continue;
                if (add) { if (!Config.NoTransmute.Contains(key)) Config.NoTransmute.Add(key); }
                else Config.NoTransmute.RemoveAll(k => k == key);
            }
            SaveConfig();
            RefreshStackData();
        }

        /// <summary>
        /// The settings players' games keep a copy of (they travel with the EMC table): whether wear lowers a value,
        /// ProjectE's sounds, and the multipliers and watch speeds that tooltips quote.
        /// </summary>
        void MirrorSettings()
        {
            Emc.DurabilityScales = Config.DurabilityScalesEmc;
            Emc.ProjectESounds = Config.ProjectESounds;
            Emc.TrinketCostMultiplier = Config.TrinketCostMultiplier;
            Emc.MachineSpeedMultiplier = Config.MachineSpeedMultiplier;
            Emc.WatchSpeedUp = Config.WatchSpeedUp;
            Emc.WatchSlowDown = Config.WatchSlowDown;
            Emc.TableUseRange = Config.TableUseRange;
            Emc.CollectorFuels = Config.CollectorFuels?.ToArray();
            Emc.MaxExactKnowledge = Config.MaxExactKnowledge;
            Emc.KnowledgeBookConsumed = Config.KnowledgeBookConsumed;
        }

        /// <summary>
        /// After one of the mirrored settings changed (/emc configure): copy them and send everyone the table again.
        /// Until 1.21.1 the cost and machine-speed multipliers and the watch's speeds only went out with the next
        /// mapping, so tooltips kept quoting the old numbers until the server restarted.
        /// </summary>
        public void RefreshMirroredSettings()
        {
            MirrorSettings();
            RefreshStackData();
        }

        /// <summary>After a change to the contents modes: rebuild them and send everyone the new table.</summary>
        public void RefreshStackData()
        {
            BuildStackData();
            serverChannel?.BroadcastPacket(Emc.ToPacket());
            OnEmcTableUpdated?.Invoke();
        }

        /// <summary>
        /// What burning one of this stack gives: its value, plus what's inside when it's burned as the plain item and
        /// ProtectContainersWithContents is off (so the contents aren't simply lost).
        /// </summary>
        public double BurnValue(ItemStack stack)
        {
            if (stack?.Collectible == null) return 0;
            double v = Emc.GetValue(stack);
            if (!Config.ProtectContainersWithContents && Emc.StackData.ModeOf(stack.Collectible) == StackDataMode.Item && StackContents.HasNestedStacks(stack))
            {
                try { v += Emc.ContentsValue(stack); }
                catch { /* contents that can't be read count for nothing */ }
            }
            return v;
        }

        /// <summary>The mod's version as loaded from modinfo.json (falls back to the assembly version).</summary>
        public string Version => Mod?.Info?.Version
            ?? typeof(VintageEModSystem).Assembly.GetName().Version?.ToString(3)
            ?? "?";

        /// <summary>One-line summary of the last mapping, e.g. "Vintage-E version 1.3.0: calculated 4321 EMC values, 12 missing."</summary>
        public string AnnouncementText(EmcMappingReport report, string languageCode = null)
        {
            string key = report.FromCache ? "vintagee:chat-announce-cached" : "vintagee:chat-announce";
            object[] args = { Version, report.Values.Count, report.Missing.Count, report.CreativeTotal, report.Loops?.Count ?? 0 };
            return string.IsNullOrEmpty(languageCode) ? Lang.Get(key, args) : Lang.GetL(languageCode, key, args);
        }

        /// <summary>
        /// Ancient Armory installed but none of its items in the game: the matter claymores are there and can't be
        /// made, so each joining player is told which mod it is. Admins always, with the cause and the fix; everyone
        /// else a short line, unless the server has switched Vintage-E's chat lines off (AnnounceInChat).
        /// </summary>
        void TellAboutAncientArmory(IServerPlayer player)
        {
            if (player == null || ArmoryCheck == null || !ArmoryCheck.Broken) return;
            bool admin = player.HasPrivilege(Privilege.controlserver);
            if (!admin && !Config.AnnounceInChat) return;
            string text = AncientArmoryCheck.Message(ArmoryCheck, player.LanguageCode, admin);
            if (!string.IsNullOrEmpty(text)) player.SendMessage(GlobalConstants.GeneralChatGroup, text, EnumChatType.Notification);
        }

        /// <summary>
        /// When the server is up (every mod has started, so Storage Tweaks has built its list): is that mod here, and
        /// is the Alchemical Chest on its list. With the setting on Yes a missing chest is added now; on Ask the
        /// question goes to the server's log, and to each admin as they join (<see cref="AskAboutStorageTweaks"/>).
        /// </summary>
        void LookForStorageTweaks()
        {
            StorageTweaks = StorageTweaksLink.Find(Sapi);
            if (StorageTweaks == null) return;
            string setting = StorageTweaksLink.Normalize(Config.StorageTweaksContainers);
            int missing = StorageTweaksLink.Missing(StorageTweaks, Sapi.World).Count;
            if (StorageTweaks.Reachable && missing == 0)
            {
                Mod.Logger.Notification("Storage Tweaks {0} is installed and the Alchemical Chest is on its list of containers.", StorageTweaks.Version);
                return;
            }
            if (setting == StorageTweaksLink.Yes && StorageTweaks.Reachable)
            {
                StorageTweaksLink.Outcome outcome = StorageTweaksLink.Add(Sapi, StorageTweaks, out string detail);
                Mod.Logger.Notification("Storage Tweaks {0} (StorageTweaksContainers is Yes): {1}", StorageTweaks.Version, StorageTweaksLink.Reply(outcome, detail, "en"));
                return;
            }
            if (StorageTweaksLink.ShouldAsk(setting, StorageTweaks, missing))
            {
                Mod.Logger.Notification("{0} (An admin is asked in chat when they join; from this console, type /emc yes or /emc no.)", StorageTweaksLink.Question(StorageTweaks, "en"));
            }
            else
            {
                Mod.Logger.Notification("Storage Tweaks {0} is installed and the Alchemical Chest isn't on its list of containers (StorageTweaksContainers is {1}{2}).",
                    StorageTweaks.Version, setting, StorageTweaks.Reachable ? "" : "; " + StorageTweaks.Problem);
            }
        }

        /// <summary>An admin who joins while the question is open is asked it. Nobody else is, and nobody after an answer.</summary>
        void AskAboutStorageTweaks(IServerPlayer player)
        {
            if (player == null || StorageTweaks == null || !player.HasPrivilege(Privilege.controlserver)) return;
            int missing = StorageTweaksLink.Missing(StorageTweaks, Sapi.World).Count;
            if (!StorageTweaksLink.ShouldAsk(Config.StorageTweaksContainers, StorageTweaks, missing)) return;
            player.SendMessage(GlobalConstants.GeneralChatGroup, StorageTweaksLink.Question(StorageTweaks, player.LanguageCode), EnumChatType.Notification);
        }

        /// <summary>
        /// /emc yes and /emc no (admins, and the console). Yes: the Alchemical Chest goes on Storage Tweaks' list and
        /// the answer says whether a restart is needed. No: left alone. Either way the answer is kept in the settings
        /// (StorageTweaksContainers), so the question isn't asked again. Yes after an earlier no still works.
        /// </summary>
        public string AnswerStorageTweaks(bool yes, string lang, string by)
        {
            if (StorageTweaks == null) return Lang.GetL(lang, "vintagee:storagetweaks-nothing");
            if (!yes)
            {
                Config.StorageTweaksContainers = StorageTweaksLink.No;
                SaveConfig();
                Mod.Logger.Notification("Storage Tweaks: {0} answered no. The Alchemical Chest stays off its list and nobody is asked again (StorageTweaksContainers = No).", by ?? "the console");
                return Lang.GetL(lang, "vintagee:storagetweaks-no");
            }
            StorageTweaksLink.Outcome outcome = StorageTweaksLink.Add(Sapi, StorageTweaks, out string detail);
            Config.StorageTweaksContainers = StorageTweaksLink.Yes;
            SaveConfig();
            Mod.Logger.Notification("Storage Tweaks: {0} answered yes (StorageTweaksContainers = Yes): {1}{2}", by ?? "the console", outcome, detail == null ? "" : " (" + detail + ")");
            return StorageTweaksLink.Reply(outcome, detail, lang);
        }

        void Announce(IServerPlayer player, EmcMappingReport report, bool joining = false)
        {
            if (player == null || report == null || !Config.AnnounceInChat) return;
            try
            {
                player.SendMessage(GlobalConstants.GeneralChatGroup, AnnouncementText(report, player.LanguageCode), EnumChatType.Notification);
                if (report.CompatUsed.Count > 0)
                {
                    string list = string.Join(", ", report.CompatUsed.Select(kv => Lang.GetL(player.LanguageCode, "vintagee:announce-compat-one", CompatName(kv.Key), kv.Value)));
                    string line = Lang.GetL(player.LanguageCode, "vintagee:announce-compat", list);
                    if (player.HasPrivilege(Privilege.controlserver)) line += " " + Lang.GetL(player.LanguageCode, "vintagee:announce-compat-admin");
                    player.SendMessage(GlobalConstants.GeneralChatGroup, line, EnumChatType.Notification);
                }
                // Admins joining are told the settings can be changed in game, and what the check-up found.
                if (joining && player.HasPrivilege(Privilege.controlserver))
                {
                    player.SendMessage(GlobalConstants.GeneralChatGroup, Lang.GetL(player.LanguageCode, "vintagee:announce-configure"), EnumChatType.Notification);
                }
                if (player.HasPrivilege(Privilege.controlserver) && CheckupProblems > 0)
                {
                    player.SendMessage(GlobalConstants.GeneralChatGroup, Lang.GetL(player.LanguageCode, "vintagee:announce-checkup", CheckupProblems), EnumChatType.Notification);
                }
            }
            catch (Exception e)
            {
                Mod.Logger.Warning("Could not send the EMC summary to {0}: {1}", player.PlayerName, e.Message);
            }
        }

        /// <summary>Logs how much real content got a value and writes the leftovers to ModData/vintagee/emc-missing.csv.</summary>
        void LogCoverage(EmcMappingReport report)
        {
            int valued = report.CreativeTotal - report.Missing.Count;
            double pct = report.CreativeTotal == 0 ? 100 : valued * 100.0 / report.CreativeTotal;
            Mod.Logger.Notification("EMC coverage: {0} of {1} blocks/items in the creative inventory have a value ({2:0.0}%).", valued, report.CreativeTotal, pct);
            if (report.Missing.Count == 0) return;

            string top = string.Join(", ", MissingFamilies(report).Take(15).Select(f => f.Key + " (" + f.Value + ")"));
            Mod.Logger.Notification("EMC: {0} without a value, by family: {1}. Full list: {2}. Give them values in ModConfig/{3} (BaseValues) or a config/vintagee-emc.json asset.",
                report.Missing.Count, top, WriteMissingFile(report) ?? "(could not write file)", ConfigFile);
        }

        public static IEnumerable<KeyValuePair<string, int>> MissingFamilies(EmcMappingReport report)
        {
            return report.Missing
                .GroupBy(c => c.Code.Domain + ":" + c.Code.Path.Split('-')[0])
                .Select(g => new KeyValuePair<string, int>(g.Key, g.Count()))
                .OrderByDescending(kv => kv.Value)
                .ThenBy(kv => kv.Key, StringComparer.Ordinal);
        }

        /// <summary>Writes every value (and, after a fresh mapping, what it was worked out from) to ModData/vintagee/emc-values.csv.</summary>
        public string WriteValuesFile(EmcMappingReport report)
        {
            try
            {
                string file = System.IO.Path.Combine(DataFolder(Sapi), "emc-values.csv");
                var sb = new System.Text.StringBuilder("type,code,emc,emc_per_litre,via,name,confidence\n");
                foreach (var kv in Emc.All.OrderBy(k => k.Key.Code.ToString(), StringComparer.Ordinal))
                {
                    string via = report == null ? "" : report.FromCache ? "cached - run /emc recalc to see sources" : report.Origins.TryGetValue(kv.Key, out string o) ? o : "";
                    double perLitre = EmcRegistry.ItemsPerLitre(kv.Key);
                    sb.Append(kv.Key.ItemClass == EnumItemClass.Block ? "block" : "item").Append(',')
                      .Append(kv.Key.Code).Append(',')
                      .Append(kv.Value.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)).Append(',')
                      .Append(perLitre > 0 ? (kv.Value * perLitre).ToString("0.####", System.Globalization.CultureInfo.InvariantCulture) : "").Append(',')
                      .Append(Csv(via)).Append(',')
                      .Append(Csv(NameOf(kv.Key))).Append(',')
                      .Append(EmcConfidence.Of(report, kv.Key)).Append('\n');
                }
                System.IO.File.WriteAllText(file, sb.ToString());

                // Everything the blacklist keeps from having a value, next to it.
                if (report?.Blacklisted != null)
                {
                    var bl = new System.Text.StringBuilder("type,code,in_creative_inventory,name\n");
                    foreach (CollectibleObject c in report.Blacklisted.OrderBy(c => c.Code.ToString(), StringComparer.Ordinal))
                    {
                        bool listed = (c.CreativeInventoryTabs?.Length ?? 0) > 0 || (c.CreativeInventoryStacks?.Length ?? 0) > 0;
                        bl.Append(c.ItemClass == EnumItemClass.Block ? "block" : "item").Append(',').Append(c.Code).Append(',')
                          .Append(listed ? "yes" : "no").Append(',').Append(Csv(NameOf(c))).Append('\n');
                    }
                    System.IO.File.WriteAllText(System.IO.Path.Combine(DataFolder(Sapi), "emc-blacklisted.csv"), bl.ToString());
                }

                // Items that hold contents or keep a material: their kind, mode and material-specific values.
                var data = Emc.StackData;
                var ct = new System.Text.StringBuilder("type,code,kind,mode,set_by,data,emc,via,name\n");
                foreach (var kv in data.Kinds.OrderBy(k => k.Key.Code.ToString(), StringComparer.Ordinal))
                {
                    CollectibleObject c = kv.Key;
                    string type = c.ItemClass == EnumItemClass.Block ? "block" : "item";
                    string head = type + "," + c.Code + "," + kv.Value.ToString().ToLowerInvariant() + "," + StackDataTable.ModeName(data.ModeOf(c)) + "," +
                                  (data.Sources.TryGetValue(c, out string src) ? src : "") + ",";
                    ct.Append(head).Append(",").Append(Emc.GetValue(c).ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)).Append(",plain item,").Append(Csv(NameOf(c))).Append('\n');
                    if (!data.Variants.TryGetValue(c, out var list)) continue;
                    foreach (VariantValue v in list.OrderBy(v => v.Value))
                    {
                        ct.Append(head).Append(Csv(v.Attributes.ToJsonToken())).Append(',')
                          .Append(v.Value.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)).Append(',')
                          .Append(Csv(v.Origin ?? "")).Append(',').Append(Csv(NameOf(c))).Append('\n');
                    }
                }
                System.IO.File.WriteAllText(System.IO.Path.Combine(DataFolder(Sapi), "emc-contents.csv"), ct.ToString());
                return file;
            }
            catch (Exception e)
            {
                Mod.Logger.Warning("Could not write emc-values.csv: {0}", e.Message);
                return null;
            }
        }

        static string NameOf(CollectibleObject c)
        {
            try { return c.GetHeldItemName(new ItemStack(c)); }
            catch { return c.Code?.ToShortString() ?? ""; }
        }

        static string Csv(string s) => string.IsNullOrEmpty(s) ? "" : s.IndexOfAny(new[] { ',', '"', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;

        public string WriteMissingFile(EmcMappingReport report)
        {
            try
            {
                string file = System.IO.Path.Combine(DataFolder(Sapi), "emc-missing.csv");
                var sb = new System.Text.StringBuilder("type,code,why,name\n");
                foreach (CollectibleObject c in report.Missing.OrderBy(c => c.Code.ToString(), StringComparer.Ordinal))
                {
                    string why = report.MissingWhy != null && report.MissingWhy.TryGetValue(c, out string w) ? w : "";
                    sb.Append(c.ItemClass == EnumItemClass.Block ? "block" : "item").Append(',').Append(c.Code).Append(',').Append(Csv(why)).Append(',').Append(Csv(NameOf(c))).Append('\n');
                }
                System.IO.File.WriteAllText(file, sb.ToString());
                return file;
            }
            catch (Exception e)
            {
                Mod.Logger.Warning("Could not write emc-missing.csv: {0}", e.Message);
                return null;
            }
        }

        /// <summary>Sends one player the server's values again (after the server refused something their game showed a value for).</summary>
        public void ResendEmcTable(IServerPlayer player) => SendEmcTable(player);

        readonly Dictionary<string, long> lastResend = new Dictionary<string, long>();
        /// <summary>At most one refusal-triggered table resend a minute per player (the doctor's Resend is not limited).</summary>
        public bool ResendAllowed(IServerPlayer player)
        {
            if (player?.PlayerUID == null || Sapi == null) return false;
            long now = Sapi.World.ElapsedMilliseconds;
            lock (lastResend)
            {
                if (lastResend.TryGetValue(player.PlayerUID, out long last) && now - last < 60000) return false;
                lastResend[player.PlayerUID] = now;
                return true;
            }
        }

        /// <summary>How long the last EMC table took to build and hand to the network, for the doctor's join-cost check.</summary>
        public long LastTableSendMs { get; private set; }

        void SendEmcTable(IServerPlayer player)
        {
            if (Emc.Count == 0) return; // mapping not done yet; it broadcasts when finished
            var sw = Stopwatch.StartNew();
            serverChannel.SendPacket(Emc.ToPacket(), player);
            LastTableSendMs = sw.ElapsedMilliseconds;
        }

        public void SendResult(IServerPlayer player, TransmuteResultPacket result)
        {
            // Their balance and knowledge first, so the window never shows a result against older numbers.
            SendPlayerEmc(player);
            serverChannel.SendPacket(result, player);
        }

        /// <summary>Sends a player what changed in their own EMC and knowledge since they were last told (<paramref name="everything"/>: all of it, on joining).</summary>
        public void SendPlayerEmc(IServerPlayer player, bool everything = false)
        {
            if (player == null || serverChannel == null) return;
            PlayerEmcPacket packet = PlayerEmc.TakeChanges(player, everything);
            if (packet != null) serverChannel.SendPacket(packet, player);
        }

        /// <summary>A few times a second: every change of a player's EMC or knowledge since the last time goes to that player, in one packet.</summary>
        void FlushPlayerEmc()
        {
            if (!PlayerEmc.AnyPending) return;
            foreach (string uid in PlayerEmc.PendingPlayers())
            {
                IServerPlayer player = Sapi.World.PlayerByUid(uid) as IServerPlayer;
                if (player == null) { PlayerEmc.ForgetPending(uid); continue; }
                // Still loading in: they get everything when they start playing.
                if (player.ConnectionState != EnumClientState.Playing) continue;
                try { SendPlayerEmc(player); }
                catch (Exception e) { Mod.Logger.Warning("Vintage-E: sending {0} their EMC: {1}", player.PlayerName, e.Message); }
            }
        }

        /// <summary>
        /// Pins an item's EMC value (saved to ModConfig FixedValues, like /emc set) and remaps. Returns the config key
        /// used, or null if the code didn't resolve.
        /// </summary>
        public string SetFixedValue(CollectibleObject collectible, double? value, bool save = true)
        {
            if (collectible?.Code == null) return null;
            string key = ConfigKey(collectible);
            if (value.HasValue)
            {
                Config.FixedValues[key] = value.Value;
                if (value.Value > 0) Config.Blacklist.Remove(key); // a value takes it off the blacklist
            }
            else Config.FixedValues.Remove(key);
            if (save) SaveConfig();
            return key;
        }

        public static string ConfigKey(CollectibleObject c) => (c.ItemClass == EnumItemClass.Block ? "block:" : "item:") + c.Code;

        /// <summary>
        /// Puts a block/item on the server blacklist (ModConfig Blacklist) or takes it off: removed from Blacklist if
        /// it was added there, otherwise added to Allow so the built-in blacklist no longer applies. Remaps.
        /// </summary>
        public void SetBlacklisted(CollectibleObject c, bool blacklisted, bool save = true) => SetBlacklistedPattern(ConfigKey(c), blacklisted, save);

        /// <summary>Same as <see cref="SetBlacklisted"/> for a config pattern (a code, or "modid:*" for a whole mod).</summary>
        public void SetBlacklistedPattern(string key, bool blacklisted, bool save = true)
        {
            if (blacklisted)
            {
                Config.Allow.Remove(key);
                Config.FixedValues.Remove(key);
                if (!Config.Blacklist.Contains(key)) Config.Blacklist.Add(key);
            }
            else if (!Config.Blacklist.Remove(key) && !Config.Allow.Contains(key))
            {
                Config.Allow.Add(key);
            }
            if (save) SaveConfig();
        }

        void OnBlacklistRequest(IServerPlayer player, EmcBlacklistPacket packet)
        {
            string lang = player.LanguageCode;
            if (!player.HasPrivilege(Privilege.controlserver))
            {
                player.SendMessage(GlobalConstants.GeneralChatGroup, Lang.GetL(lang, "vintagee:error-noprivilege"), EnumChatType.CommandError);
                return;
            }
            if (packet.List == (byte)EmcListKind.NoTransmute)
            {
                OnNoTransmuteRequest(player, packet);
                return;
            }
            if (packet.List == (byte)EmcListKind.GrayList)
            {
                OnGrayListRequest(player, packet);
                return;
            }
            string msg;
            if (!string.IsNullOrEmpty(packet.Domain))
            {
                // A whole mod. Not the base game: blacklisting it would remove every vanilla value, and taking it off
                // wholesale would give values to creative-only and technical blocks.
                if (packet.Domain == "game")
                {
                    player.SendMessage(GlobalConstants.GeneralChatGroup, Lang.GetL(lang, "vintagee:missing-nogame"), EnumChatType.CommandError);
                    return;
                }
                SetBlacklistedPattern(packet.Domain + ":*", packet.Add);
                msg = Lang.GetL(lang, packet.Add ? "vintagee:cmd-blacklistedmod" : "vintagee:cmd-unblacklistedmod", packet.Domain);
            }
            else
            {
                List<CollectibleObject> items = ResolveKeys(Sapi.World, packet.Key, packet.Keys);
                if (items.Count == 0) return;
                foreach (CollectibleObject c in items) SetBlacklisted(c, packet.Add, save: false);
                SaveConfig();
                msg = items.Count > 1 ? Lang.GetL(lang, packet.Add ? "vintagee:cmd-blacklistedmany" : "vintagee:cmd-unblacklistedmany", items.Count) : null;
                if (items.Count == 1)
                {
                    CollectibleObject c = items[0];
                    msg = packet.Add ? Lang.GetL(lang, "vintagee:cmd-blacklisted", NameOf(c), c.Code) : null;
                }
            }
            RemapFor(player, packet.Add ? "blacklisted from the /emc missing window" : "removed from the blacklist", report =>
            {
                if (msg == null)
                {
                    CollectibleObject c = ResolveKeys(Sapi.World, packet.Key, packet.Keys)[0];
                    double v = Emc.GetValue(c);
                    msg = v > 0 ? Lang.GetL(lang, "vintagee:cmd-unblacklisted-value", NameOf(c), c.Code, EmcFormat.Format(v))
                        : Lang.GetL(lang, "vintagee:cmd-unblacklisted", NameOf(c), c.Code);
                }
                player.SendMessage(GlobalConstants.GeneralChatGroup, msg, EnumChatType.CommandSuccess);
                if (report != null) SendMissingList(player, report, null, FromKind(packet.FromKind, packet.FromBlacklist));
            });
        }

        /// <summary>The no-transmute window's buttons: put items on the list or take them (or a whole mod) off. Values don't change.</summary>
        void OnNoTransmuteRequest(IServerPlayer player, EmcBlacklistPacket packet)
        {
            string lang = player.LanguageCode;
            string msg;
            if (!string.IsNullOrEmpty(packet.Domain))
            {
                // Taking a whole mod off removes its "modid:*" entry and every entry of its own blocks/items.
                string prefix = packet.Domain + ":";
                var keys = Config.NoTransmute.Where(k => k == packet.Domain + ":*" || StripType(k).StartsWith(prefix, StringComparison.Ordinal)).ToList();
                if (packet.Add) keys = new List<string> { packet.Domain + ":*" };
                SetNoTransmute(keys, packet.Add);
                msg = Lang.GetL(lang, packet.Add ? "vintagee:cmd-notransmute-addedmod" : "vintagee:cmd-notransmute-removedmod", packet.Domain);
            }
            else
            {
                List<CollectibleObject> items = ResolveKeys(Sapi.World, packet.Key, packet.Keys);
                if (items.Count == 0) return;
                SetNoTransmute(items.Select(ConfigKey), packet.Add);
                int still = packet.Add ? 0 : items.Count(Emc.IsNoTransmute);
                msg = Lang.GetL(lang, packet.Add ? "vintagee:cmd-notransmute-added" : "vintagee:cmd-notransmute-removed", items.Count);
                if (still > 0) msg += " " + Lang.GetL(lang, "vintagee:cmd-notransmute-stillwildcard", still);
            }
            player.SendMessage(GlobalConstants.GeneralChatGroup, msg, EnumChatType.CommandSuccess);
            if (LastReport != null) SendMissingList(player, LastReport, null, FromKind(packet.FromKind, packet.FromBlacklist));
        }

        /// <summary>
        /// The gray list's buttons (from the missing window: "Gray-list it"; from the gray list window: take items or a
        /// whole mod off it). The values are worked out again, since gray-listed things get no guessed value.
        /// </summary>
        void OnGrayListRequest(IServerPlayer player, EmcBlacklistPacket packet)
        {
            string lang = player.LanguageCode;
            string msg;
            if (!string.IsNullOrEmpty(packet.Domain))
            {
                string prefix = packet.Domain + ":";
                var keys = packet.Add ? new List<string> { packet.Domain + ":*" }
                    : Config.GrayList.Where(k => k == packet.Domain + ":*" || StripType(k).StartsWith(prefix, StringComparison.Ordinal)).ToList();
                SetGrayList(keys, packet.Add);
                msg = Lang.GetL(lang, packet.Add ? "vintagee:cmd-gray-addedmod" : "vintagee:cmd-gray-removedmod", packet.Domain);
            }
            else
            {
                List<CollectibleObject> items = ResolveKeys(Sapi.World, packet.Key, packet.Keys);
                if (items.Count == 0) return;
                SetGrayList(items.Select(ConfigKey), packet.Add);
                msg = Lang.GetL(lang, packet.Add ? "vintagee:cmd-gray-added" : "vintagee:cmd-gray-removed", items.Count);
            }
            RemapFor(player, packet.Add ? "gray-listed from the /emc missing window" : "taken off the gray list", report =>
            {
                player.SendMessage(GlobalConstants.GeneralChatGroup, msg, EnumChatType.CommandSuccess);
                if (report != null) SendMissingList(player, report, null, FromKind(packet.FromKind, packet.FromBlacklist));
            });
        }

        /// <summary>Adds or removes codes on the GrayList setting and saves it (the caller remaps).</summary>
        public void SetGrayList(IEnumerable<string> configKeys, bool add)
        {
            foreach (string key in configKeys)
            {
                if (string.IsNullOrEmpty(key)) continue;
                if (add) { if (!Config.GrayList.Contains(key)) Config.GrayList.Add(key); }
                else Config.GrayList.RemoveAll(k => k == key);
            }
            SaveConfig();
        }

        static string StripType(string key) => key.StartsWith("item:") ? key.Substring(5) : key.StartsWith("block:") ? key.Substring(6) : key;

        static EmcListKind FromKind(byte kind, bool fromBlacklist) => kind != 0 ? (EmcListKind)kind : fromBlacklist ? EmcListKind.Blacklist : EmcListKind.Missing;

        static List<CollectibleObject> ResolveKeys(IWorldAccessor world, string key, string[] keys)
        {
            var list = new List<CollectibleObject>();
            foreach (string k in keys != null && keys.Length > 0 ? keys : new[] { key })
            {
                CollectibleObject c = PlayerEmc.Resolve(world, k);
                if (c?.Code != null && !list.Contains(c)) list.Add(c);
            }
            return list;
        }

        void OnSetValueRequest(IServerPlayer player, EmcSetValuePacket packet)
        {
            string lang = player.LanguageCode;
            if (!player.HasPrivilege(Privilege.controlserver))
            {
                player.SendMessage(GlobalConstants.GeneralChatGroup, Lang.GetL(lang, "vintagee:error-noprivilege"), EnumChatType.CommandError);
                return;
            }
            if (!packet.Clear && (double.IsNaN(packet.Value) || double.IsInfinity(packet.Value) || packet.Value < 0)) return;
            List<CollectibleObject> items = ResolveKeys(Sapi.World, packet.Key, packet.Keys);
            if (items.Count == 0) return;
            if (packet.Clear && items.All(c => !Config.FixedValues.ContainsKey(ConfigKey(c))))
            {
                player.SendMessage(GlobalConstants.GeneralChatGroup, Lang.GetL(lang, "vintagee:cmd-nopin", ConfigKey(items[0])), EnumChatType.CommandError);
                return;
            }
            foreach (CollectibleObject c in items) SetFixedValue(c, packet.Clear ? (double?)null : packet.Value, save: false);
            SaveConfig();
            RemapFor(player, packet.Quiet ? "hovered-item value box" : "/emc missing window", report =>
            {
                string msg;
                if (items.Count == 1)
                {
                    double now = Emc.GetValue(items[0]);
                    msg = now > 0
                        ? Lang.GetL(lang, "vintagee:cmd-itemvalue", NameOf(items[0]), items[0].Code, EmcFormat.Format(now))
                        : Lang.GetL(lang, "vintagee:cmd-novalue", NameOf(items[0]), items[0].Code);
                }
                else msg = Lang.GetL(lang, "vintagee:cmd-setmany", items.Count, EmcFormat.Format(packet.Value));
                player.SendMessage(GlobalConstants.GeneralChatGroup, msg, EnumChatType.CommandSuccess);
                if (report != null && !packet.Quiet) SendMissingList(player, report, null, FromKind(packet.FromKind, packet.FromBlacklist));
            });
        }

        void OnItemStateRequest(IServerPlayer player, EmcItemStateRequestPacket packet)
        {
            if (!player.HasPrivilege(Privilege.controlserver))
            {
                player.SendMessage(GlobalConstants.GeneralChatGroup, Lang.GetL(player.LanguageCode, "vintagee:error-noprivilege"), EnumChatType.CommandError);
                return;
            }
            CollectibleObject c = PlayerEmc.Resolve(Sapi.World, packet?.Key);
            if (c?.Code == null) return;
            serverChannel.SendPacket(ItemState(c, packet.Key), player);
        }

        /// <summary>Saves a report's text to ModData/vintagee/<paramref name="fileName"/> (the report remembers where).</summary>
        public string SaveReport(EmcReport report, string fileName)
        {
            try
            {
                string file = System.IO.Path.Combine(DataFolder(Sapi), fileName);
                System.IO.File.WriteAllText(file, report.PlainText(Sapi.World) + "\n");
                report.File = file;
            }
            catch (Exception e)
            {
                Mod.Logger.Warning("Vintage-E: could not write {0}: {1}", fileName, e.Message);
                report.File = null;
            }
            return report.File;
        }

        /// <summary>Opens the report window (/emc dump, /emc loop) for a player.</summary>
        public void SendReport(IServerPlayer player, EmcReport report) => serverChannel.SendPacket(report.ToPacket(), player);

        public static string DumpFileName(CollectibleObject c) => "emc-dump-" + c.Code.ToString().Replace(':', '_').Replace('/', '_').Replace('*', '_') + ".txt";

        /// <summary>An item clicked in the report window (or its Refresh): explain that one, as a new one; or list the loops again.</summary>
        void OnDumpRequest(IServerPlayer player, EmcDumpRequestPacket packet)
        {
            if (packet == null) return;
            if (!player.HasPrivilege(Privilege.controlserver))
            {
                player.SendMessage(GlobalConstants.GeneralChatGroup, Lang.GetL(player.LanguageCode, "vintagee:error-noprivilege"), EnumChatType.CommandError);
                return;
            }
            try
            {
                EmcReport report;
                if (packet.Loops)
                {
                    report = EmcExplain.Loops(this, Sapi, player.LanguageCode);
                    SaveReport(report, "emc-loops.txt");
                }
                else
                {
                    ItemStack stack = null;
                    if (packet.Stack != null && packet.Stack.Length > 0)
                    {
                        try
                        {
                            stack = new ItemStack(packet.Stack);
                            if (!stack.ResolveBlockOrItem(Sapi.World)) stack = null;
                        }
                        catch { stack = null; }
                    }
                    bool exact = stack?.Collectible?.Code != null;
                    if (!exact)
                    {
                        CollectibleObject c = PlayerEmc.Resolve(Sapi.World, packet.Key);
                        if (c?.Code == null) return;
                        stack = new ItemStack(c);
                    }
                    report = EmcExplain.Dump(this, Sapi, stack, player, exact, player.LanguageCode);
                    SaveReport(report, DumpFileName(stack.Collectible));
                }
                SendReport(player, report);
            }
            catch (Exception e)
            {
                Mod.Logger.Error("Vintage-E: explaining {0} failed: {1}", packet.Loops ? "the loops" : packet.Key, e);
                player.SendMessage(GlobalConstants.GeneralChatGroup, EmcCommands.ChatSafe("Vintage-E: that failed (" + e.Message + "), see the server log."), EnumChatType.CommandError);
            }
        }

        /// <summary>/emc diagnose from the window: an answer link clicked, or Refresh.</summary>
        void OnDiagnoseRequest(IServerPlayer player, EmcDiagnoseRequestPacket packet)
        {
            if (packet == null) return;
            diagnoseRequestAt[player.PlayerUID] = Sapi.World.ElapsedMilliseconds;
            if (!player.HasPrivilege(Privilege.controlserver))
            {
                player.SendMessage(GlobalConstants.GeneralChatGroup, Lang.GetL(player.LanguageCode, "vintagee:error-noprivilege"), EnumChatType.CommandError);
                return;
            }
            ItemStack held = null;
            if (packet.Stack != null && packet.Stack.Length > 0)
            {
                try
                {
                    held = new ItemStack(packet.Stack);
                    if (!held.ResolveBlockOrItem(Sapi.World)) held = null;
                }
                catch { held = null; }
            }
            held ??= player.InventoryManager?.ActiveHotbarSlot?.Itemstack;
            string action = packet.Action ?? "", arg = packet.Arg ?? "";
            if (action.StartsWith("fix-", StringComparison.Ordinal))
            {
                // "target;then-action;then-arg": do the fix, then show the report the player came from, with what happened at the top.
                string[] parts = arg.Split(';');
                string target = parts.Length > 0 ? parts[0] : "";
                string then = parts.Length > 1 ? parts[1] : "", thenArg = parts.Length > 2 ? parts[2] : "";
                ApplyDoctorFix(player, player.LanguageCode, action.Substring(4), target, outcome => SendDiagnosis(player, then, thenArg, held, packet, outcome));
                return;
            }
            SendDiagnosis(player, action, arg, held, packet);
        }

        /// <summary>The values of the mapping before this one (key → value), for /emc diagnose changes; null until a second mapping.</summary>
        public Dictionary<string, double> PreviousValues { get; private set; }
        public DateTime PreviousValuesAt { get; private set; }

        static string SafeFileName(string s)
        {
            foreach (char ch in System.IO.Path.GetInvalidFileNameChars()) s = s.Replace(ch, '_');
            return s;
        }

        /// <summary>Keeps the last two mappings' values on disk (emc-snapshot.json, emc-snapshot-previous.json) so "what changed" works across restarts.</summary>
        void SnapshotValues(EmcMappingReport report)
        {
            try
            {
                string dir = DataFolder(Sapi);
                // Per world, like the cache: "what changed" must not compare one world's values with another's.
                string worldId = SafeFileName(Sapi.World.SavegameIdentifier ?? "default");
                string last = System.IO.Path.Combine(dir, "emc-snapshot-" + worldId + ".json"), prev = System.IO.Path.Combine(dir, "emc-snapshot-previous-" + worldId + ".json");
                if (LastReport != null)
                {
                    PreviousValues = LastReport.Values.Where(kv => kv.Key?.Code != null).ToDictionary(kv => PlayerEmc.KeyOf(kv.Key), kv => kv.Value);
                    PreviousValuesAt = LastReport.MappedAt;
                    PreviousMods = CurrentMods;
                    PreviousMethods = CurrentMethods;
                }
                else if (System.IO.File.Exists(last))
                {
                    PreviousValues = LoadSnapshot(last, out DateTime at, out Dictionary<string, string> mods, out Dictionary<string, string> methods);
                    PreviousValuesAt = at;
                    PreviousMods = mods;
                    PreviousMethods = methods;
                }
                CurrentMods = Sapi.ModLoader.Mods.Where(m => m.Info?.ModID != null && Sapi.ModLoader.IsModEnabled(m.Info.ModID)).GroupBy(m => m.Info.ModID).ToDictionary(g => g.Key, g => g.First().Info.Version ?? "");
                if (System.IO.File.Exists(last)) System.IO.File.Copy(last, prev, true);
                var sb = new System.Text.StringBuilder();
                sb.Append("{\"at\":\"").Append(report.MappedAt.ToString("yyyy-MM-dd HH:mm:ss")).Append("\",\"mods\":{");
                bool firstMod = true;
                foreach (Mod m in Sapi.ModLoader.Mods.Where(m => m.Info?.ModID != null && Sapi.ModLoader.IsModEnabled(m.Info.ModID)).OrderBy(m => m.Info.ModID, StringComparer.Ordinal))
                {
                    if (!firstMod) sb.Append(',');
                    firstMod = false;
                    sb.Append(Newtonsoft.Json.JsonConvert.ToString(m.Info.ModID)).Append(':').Append(Newtonsoft.Json.JsonConvert.ToString(m.Info.Version ?? ""));
                }
                sb.Append("},\"methods\":{");
                bool firstMethod = true;
                foreach (var kv in (CurrentMethods = (report.Methods ?? Methods).HashByMod()).OrderBy(kv => kv.Key, StringComparer.Ordinal))
                {
                    if (!firstMethod) sb.Append(',');
                    firstMethod = false;
                    sb.Append(Newtonsoft.Json.JsonConvert.ToString(kv.Key)).Append(':').Append(Newtonsoft.Json.JsonConvert.ToString(kv.Value));
                }
                sb.Append("},\"values\":{");
                bool first = true;
                foreach (var kv in report.Values)
                {
                    if (kv.Key?.Code == null) continue;
                    if (!first) sb.Append(',');
                    first = false;
                    sb.Append('"').Append(PlayerEmc.KeyOf(kv.Key)).Append("\":").Append(kv.Value.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
                }
                sb.Append("}}");
                System.IO.File.WriteAllText(last, sb.ToString());
            }
            catch (Exception e) { Mod.Logger.Warning("Vintage-E: could not save the value snapshot: {0}", e.Message); }
        }

        /// <summary>The mods (id → version) loaded for the previous and the current mapping, so "what changed" can name a mod added, removed or updated.</summary>
        public Dictionary<string, string> PreviousMods { get; private set; }
        public Dictionary<string, string> CurrentMods { get; private set; }
        /// <summary>Other mods' crafting methods (mod id → a hash of its documents) for the previous and the current mapping.</summary>
        public Dictionary<string, string> PreviousMethods { get; private set; }
        public Dictionary<string, string> CurrentMethods { get; private set; }

        /// <summary>When each mapping ran, why, how long it took and whether it was the cache (the last 50), for /emc diagnose.</summary>
        public List<(DateTime at, string reason, long ms, bool cached)> MappingHistory { get; } = new List<(DateTime, string, long, bool)>();

        /// <summary>The check-up's count of things worth fixing after the last mapping (−1 = not run), for the join message.</summary>
        public int CheckupProblems { get; private set; } = -1;

        static Dictionary<string, double> LoadSnapshot(string file, out DateTime at, out Dictionary<string, string> mods, out Dictionary<string, string> methods)
        {
            at = DateTime.MinValue;
            mods = null;
            methods = null;
            var o = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(file));
            DateTime.TryParse((string)o["at"], System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out at);
            if (o["mods"] is Newtonsoft.Json.Linq.JObject ms)
            {
                mods = new Dictionary<string, string>();
                foreach (var kv in ms) mods[kv.Key] = (string)kv.Value ?? "";
            }
            if (o["methods"] is Newtonsoft.Json.Linq.JObject mh)
            {
                methods = new Dictionary<string, string>();
                foreach (var kv in mh) methods[kv.Key] = (string)kv.Value ?? "";
            }
            var result = new Dictionary<string, double>();
            if (o["values"] is Newtonsoft.Json.Linq.JObject values)
            {
                foreach (var kv in values) result[kv.Key] = (double)kv.Value;
            }
            return result;
        }

        /// <summary>Builds an /emc diagnose report for a player and opens it in their window (saved to ModData too).</summary>
        readonly object diagnoseGate = new object();

        /// <summary>
        /// The bridge to the mod Vintage Doctor on this side, when that mod is installed (null otherwise): the EMC
        /// doctor's pages are then shown in its window. See <see cref="DoctorBridge"/>.
        /// </summary>
        public DoctorBridge Doctor { get; private set; }

        /// <summary>
        /// Does one of the doctor's fixes and hands what happened to <paramref name="then"/> on the game thread: at
        /// once, or, when the fix changed the settings, after the mapping in the background that brings the new values
        /// (<paramref name="remapping"/> is called first, so a caller that has to answer now can say "later").
        /// </summary>
        public void ApplyDoctorFix(IServerPlayer player, string lang, string what, string target, Action<string> then, Action remapping = null)
        {
            PendingRemap = null;
            string outcome = EmcDiagnose.ApplyFix(this, player, what, target, lang ?? "en");
            string remap = PendingRemap;
            PendingRemap = null;
            if (remap != null)
            {
                remapping?.Invoke();
                // The fix changed the settings; map in the background and go on once the new values are in.
                RecalculateEmcAsync(remap, applied => then(applied == null ? outcome + "\n⚠ " + (LastMappingError ?? "") : outcome));
                return;
            }
            then(outcome);
        }

        /// <summary>
        /// Builds a doctor's report for Vintage Doctor's window and hands it (or what went wrong) to
        /// <paramref name="then"/> on the game thread: here and now for the reports that read blocks and inventories
        /// (<see cref="EmcDiagnose.ReadsLiveState"/>), from a worker thread for the rest, like <see cref="SendDiagnosis"/>.
        /// </summary>
        public void BuildDiagnosis(IServerPlayer player, string lang, string action, string arg, ItemStack held, EmcDiagnoseRequestPacket client, Action<EmcReport, Exception> then)
        {
            // A Vintage Doctor that puts its own copy button on every finding (1.7.0 and newer) gets the page without Vintage-E's.
            bool? copyButtons = DoctorBridge.CopyButtonsFor(client?.ClientDoctorVersion, DoctorBridge.VersionOn(Sapi));
            if (EmcDiagnose.ReadsLiveState(action))
            {
                EmcReport live = null;
                Exception failed = null;
                try { live = EmcDiagnose.Run(this, Sapi, player, lang, action, arg, held, client, null, handover: true, copyButtons: copyButtons); }
                catch (Exception e) { failed = e; }
                then(live, failed);
                return;
            }
            System.Threading.Tasks.Task.Run(() =>
            {
                EmcReport report = null;
                Exception failure = null;
                lock (diagnoseGate)
                {
                    try { report = EmcDiagnose.Run(this, Sapi, player, lang, action, arg, held, client, null, handover: true, copyButtons: copyButtons); }
                    catch (Exception e) { failure = e; }
                }
                Sapi.Event.EnqueueMainThreadTask(() => then(report, failure), "vintagee-diagnose");
            });
        }

        /// <summary>
        /// Builds the doctor's report on a worker thread (the reports only read; the deeper ones map afresh, which can
        /// take seconds) and sends it from the game thread, so the world keeps running meanwhile. One report at a time.
        /// </summary>
        public void SendDiagnosis(IServerPlayer player, string action, string arg, ItemStack held, EmcDiagnoseRequestPacket client = null, string outcome = null)
        {
            string lang = player.LanguageCode;
            // These read blocks, block entities and the player's inventories, which only the main thread may touch;
            // they're quick, so they run here (called from a command or a packet, both on the main thread).
            if (EmcDiagnose.ReadsLiveState(action))
            {
                try
                {
                    EmcReport live = EmcDiagnose.Run(this, Sapi, player, lang, action, arg, held, client, outcome);
                    SaveReport(live, "emc-diagnose.txt");
                    SendReport(player, live);
                }
                catch (Exception e)
                {
                    Mod.Logger.Error("Vintage-E: /emc diagnose failed: {0}", e);
                    player.SendMessage(GlobalConstants.GeneralChatGroup, EmcCommands.ChatSafe("Vintage-E: the diagnosis failed (" + e.Message + "), see the server log."), EnumChatType.CommandError);
                }
                return;
            }
            System.Threading.Tasks.Task.Run(() =>
            {
                EmcReport report = null;
                Exception failure = null;
                lock (diagnoseGate)
                {
                    try { report = EmcDiagnose.Run(this, Sapi, player, lang, action, arg, held, client, outcome); }
                    catch (Exception e) { failure = e; }
                }
                Sapi.Event.EnqueueMainThreadTask(() =>
                {
                    if (failure != null)
                    {
                        Mod.Logger.Error("Vintage-E: /emc diagnose failed: {0}", failure);
                        player.SendMessage(GlobalConstants.GeneralChatGroup, EmcCommands.ChatSafe("Vintage-E: the diagnosis failed (" + failure.Message + "), see the server log."), EnumChatType.CommandError);
                        return;
                    }
                    try
                    {
                        SaveReport(report, "emc-diagnose.txt");
                        SendReport(player, report);
                    }
                    catch (Exception e) { Mod.Logger.Error("Vintage-E: /emc diagnose could not send the report: {0}", e); }
                }, "vintagee-diagnose");
            });
        }

        internal EmcItemStatePacket ItemState(CollectibleObject c, string key)
        {
            EmcMappingReport report = LastReport;
            string cfgKey = ConfigKey(c);
            bool free = report?.Free?.Contains(c) == true;
            bool gray = report?.Gray?.Contains(c) == true;
            // What only the value files (or a wildcard) say can't be undone for this one item from the box.
            var fromFiles = new List<string>();
            if (gray && !Config.GrayList.Contains(cfgKey)) fromFiles.Add("gray");
            if (free && !Config.FreeIngredients.Contains(cfgKey)) fromFiles.Add("free");
            return new EmcItemStatePacket
            {
                Key = key,
                Value = Emc.GetValue(c),
                Pinned = Config.FixedValues.ContainsKey(cfgKey),
                Blacklisted = !free && report?.Blacklisted?.Contains(c) == true,
                Gray = gray,
                Free = free,
                FromFiles = fromFiles.ToArray()
            };
        }

        /// <summary>The hovered-item box's Save: the free ingredient, blacklist and gray list boxes, then the value (or unpin); one remap.</summary>
        void OnItemEditRequest(IServerPlayer player, EmcItemEditPacket packet)
        {
            string lang = player.LanguageCode;
            if (!player.HasPrivilege(Privilege.controlserver))
            {
                player.SendMessage(GlobalConstants.GeneralChatGroup, Lang.GetL(lang, "vintagee:error-noprivilege"), EnumChatType.CommandError);
                return;
            }
            CollectibleObject c = PlayerEmc.Resolve(Sapi.World, packet?.Key);
            if (c?.Code == null) return;
            if (packet.SetValue && (double.IsNaN(packet.Value) || double.IsInfinity(packet.Value) || packet.Value < 0)) return;
            EmcItemStatePacket before = ItemState(c, packet.Key);
            string key = ConfigKey(c);
            var notes = new List<string>();

            if (packet.Free != before.Free)
            {
                if (packet.Free)
                {
                    if (!Config.FreeIngredients.Contains(key)) Config.FreeIngredients.Add(key);
                    Config.FixedValues.Remove(key);
                }
                else if (!Config.FreeIngredients.Remove(key)) notes.Add(Lang.GetL(lang, "vintagee:setvalue-freefromfiles"));
            }
            if (packet.Blacklist != before.Blacklisted) SetBlacklisted(c, packet.Blacklist, save: false);
            if (packet.Gray != before.Gray)
            {
                if (packet.Gray) { if (!Config.GrayList.Contains(key)) Config.GrayList.Add(key); }
                else if (Config.GrayList.RemoveAll(k => k == key) == 0) notes.Add(Lang.GetL(lang, "vintagee:setvalue-grayfromfiles"));
            }
            if (packet.Unpin) Config.FixedValues.Remove(key);
            else if (packet.SetValue && !packet.Blacklist && !packet.Free) SetFixedValue(c, packet.Value, save: false);
            SaveConfig();
            RemapFor(player, "hovered-item value box", _ =>
            {
                EmcItemStatePacket after = ItemState(c, packet.Key);
                string state = after.Free ? Lang.GetL(lang, "vintagee:setvalue-isfree")
                    : after.Blacklisted ? Lang.GetL(lang, "vintagee:setvalue-isblacklisted")
                    : after.Value > 0 ? EmcFormat.Format(after.Value) + " EMC" : Lang.GetL(lang, "vintagee:setvalue-novalue");
                if (after.Gray) state += ", " + Lang.GetL(lang, "vintagee:setvalue-isgray");
                string msg = Lang.GetL(lang, "vintagee:setvalue-result", NameOf(c), c.Code, state);
                if (notes.Count > 0) msg += " " + string.Join(" ", notes);
                player.SendMessage(GlobalConstants.GeneralChatGroup, msg, EnumChatType.CommandSuccess);
            });
        }

        /// <summary>A compatibility file's display name, from the rules (or its file name when it isn't known).</summary>
        public string CompatName(string source)
        {
            EmcRuleSet.CompatFile f = Rules?.Compat?.FirstOrDefault(c => c.Source == source);
            if (f != null) return f.Name;
            string file = source.Substring(source.LastIndexOf('/') + 1);
            return file.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? file.Substring(0, file.Length - 5) : file;
        }

        /// <summary>Opens (or refreshes) the /emc compat window: every compatibility value file, whether its mod is loaded, whether it's disabled, and how many items it valued.</summary>
        public void SendCompatList(IServerPlayer player, string message = null, bool error = false)
        {
            var files = Rules?.Compat ?? new List<EmcRuleSet.CompatFile>();
            var used = LastReport?.CompatUsed ?? new SortedDictionary<string, int>(StringComparer.Ordinal);
            serverChannel.SendPacket(new EmcCompatListPacket
            {
                Keys = files.Select(f => f.Source).ToArray(),
                Names = files.Select(f => f.Name).ToArray(),
                Descriptions = files.Select(f => f.Description ?? "").ToArray(),
                Mods = files.Select(f => string.Join(", ", f.RequiredMods)).ToArray(),
                MissingMods = files.Select(f => f.MissingMod ?? "").ToArray(),
                Disabled = files.Select(f => f.Disabled).ToArray(),
                RuleCounts = files.Select(f => f.RuleCount).ToArray(),
                UsedCounts = files.Select(f => used.TryGetValue(f.Source, out int n) ? n : 0).ToArray(),
                Message = message ?? "",
                Error = error
            }, player);
        }

        /// <summary>Disables or enables a compatibility file (DisabledCompat in the server config) and remaps. Returns the message for the player.</summary>
        /// <summary>Sends this player the EMC table again (the diagnosis found their copy differs).</summary>
        public void ResendTable(IServerPlayer player) => serverChannel?.SendPacket(Emc.ToPacket(), player);

        /// <summary>Switches a compatibility file off or on and remaps here and now (the console, the doctor): returns the message.</summary>
        public string SetCompatDisabled(string key, bool disabled, string lang, out bool error)
        {
            string message = null;
            bool failed = true;
            SetCompatDisabled(null, key, disabled, lang, (m, e) => { message = m; failed = e; });
            error = failed;
            return message;
        }

        /// <summary>
        /// Switches a compatibility file off or on and remaps (in the background for a player, see <see cref="RemapFor"/>);
        /// <paramref name="done"/> gets the message and whether it is an error.
        /// </summary>
        public void SetCompatDisabled(IServerPlayer player, string key, bool disabled, string lang, Action<string, bool> done)
        {
            EmcRuleSet.CompatFile f = Rules?.Compat?.FirstOrDefault(c => c.Source.Equals(key, StringComparison.OrdinalIgnoreCase)
                || c.Name.Equals(key, StringComparison.OrdinalIgnoreCase) || EmcRuleSet.IsDisabled(c.Source, new[] { key }));
            if (f == null) { done(Lang.GetL(lang, "vintagee:compat-unknown", key), true); return; }
            if (f.Disabled == disabled) { done(Lang.GetL(lang, disabled ? "vintagee:compat-alreadyoff" : "vintagee:compat-alreadyon", f.Name), false); return; }
            Config.DisabledCompat.RemoveAll(d => EmcRuleSet.IsDisabled(f.Source, new[] { d }));
            if (disabled) Config.DisabledCompat.Add(f.Source.Substring(f.Source.LastIndexOf('/') + 1).Replace(".json", ""));
            SaveConfig();
            RemapFor(player, disabled ? "/emc compat disable" : "/emc compat enable", report =>
            {
                if (report == null) { done(Lang.GetL(lang, "vintagee:compat-failed"), true); return; }
                int n = report.CompatUsed.TryGetValue(f.Source, out int used) ? used : 0;
                done(Lang.GetL(lang, disabled ? "vintagee:compat-disabled" : "vintagee:compat-enabled", f.Name, n), false);
            });
        }

        void OnCompatSetRequest(IServerPlayer player, EmcCompatSetPacket packet)
        {
            if (packet?.Key == null) return;
            if (!player.HasPrivilege(Privilege.controlserver))
            {
                player.SendMessage(GlobalConstants.GeneralChatGroup, Lang.GetL(player.LanguageCode, "vintagee:error-noprivilege"), EnumChatType.CommandError);
                return;
            }
            SetCompatDisabled(player, packet.Key, packet.Disabled, player.LanguageCode, (message, error) => SendCompatList(player, message, error));
        }

        /// <summary>Opens (or refreshes) the /emc recipe window for a player.</summary>
        public void SendRecipeList(IServerPlayer player, string message = null, bool error = false)
        {
            var problems = LastReport?.CustomRecipeProblems ?? new List<string>();
            var lines = Config.CustomRecipes.ToList();
            serverChannel.SendPacket(new EmcRecipeListPacket
            {
                Lines = lines.ToArray(),
                Problems = lines.Select(l => ProblemOf(problems, l)).ToArray(),
                Values = lines.Select(l =>
                {
                    CustomRecipe r = CustomRecipe.Parse(l, out _);
                    CollectibleObject output = r == null ? null : ResolveCode(r.Output);
                    double v = output == null ? 0 : Emc.GetValue(output);
                    return v > 0 ? EmcFormat.Format(v) : "";
                }).ToArray(),
                Message = message ?? "",
                Error = error,
                FromFiles = Rules?.Recipes?.Count ?? 0
            }, player);
        }

        /// <summary>The problem the mapper had with a recipe line ("" for none): its problems read "line  (why)".</summary>
        static string ProblemOf(List<string> problems, string line)
        {
            string p = problems.FirstOrDefault(x => x.StartsWith(line + "  (", StringComparison.Ordinal));
            return p == null ? "" : p.Substring(line.Length + 3).TrimEnd(')');
        }

        /// <summary>A block or item from a recipe's code: "item:domain:path", "block:…", or "domain:path" (item first).</summary>
        public CollectibleObject ResolveCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return null;
            if (code.StartsWith("item:")) return Sapi.World.GetItem(new AssetLocation(code.Substring(5)));
            if (code.StartsWith("block:")) return Sapi.World.GetBlock(new AssetLocation(code.Substring(6)));
            var loc = new AssetLocation(code);
            return (CollectibleObject)Sapi.World.GetItem(loc) ?? Sapi.World.GetBlock(loc);
        }

        /// <summary>
        /// Adds a hand-written recipe to the server config (replacing <paramref name="replaces"/> when editing) and remaps.
        /// Returns the message for the player; a recipe the mapper can't use is taken back off.
        /// </summary>
        public string AddCustomRecipe(string line, string replaces, string lang, out bool error)
        {
            string message = null;
            bool failed = true;
            AddCustomRecipe(null, line, replaces, lang, (m, e) => { message = m; failed = e; });
            error = failed;
            return message;
        }

        /// <summary>The same for a player: the remaps run in the background (see <see cref="RemapFor"/>), and <paramref name="done"/> gets the message and whether it is an error.</summary>
        public void AddCustomRecipe(IServerPlayer player, string line, string replaces, string lang, Action<string, bool> done)
        {
            CustomRecipe r = CustomRecipe.Parse(line, out string why);
            if (r == null) { done(Lang.GetL(lang, "vintagee:recipe-bad", why), true); return; }
            string clean = r.ToString();
            CollectibleObject output = ResolveCode(r.Output);
            if (output == null) { done(Lang.GetL(lang, "vintagee:recipe-bad", "no block or item " + r.Output), true); return; }
            int at = replaces == null ? -1 : Config.CustomRecipes.IndexOf(replaces);
            if (at >= 0) Config.CustomRecipes.RemoveAt(at);
            if (Config.CustomRecipes.Contains(clean)) { done(Lang.GetL(lang, "vintagee:recipe-already"), false); return; }
            if (at >= 0) Config.CustomRecipes.Insert(at, clean); else Config.CustomRecipes.Add(clean);
            SaveConfig();
            RemapFor(player, "/emc recipe", report =>
            {
                string problem = report == null ? null : ProblemOf(report.CustomRecipeProblems, clean);
                if (!string.IsNullOrEmpty(problem))
                {
                    Config.CustomRecipes.Remove(clean);
                    if (at >= 0) Config.CustomRecipes.Insert(Math.Min(at, Config.CustomRecipes.Count), replaces);
                    SaveConfig();
                    RemapFor(player, "/emc recipe (undone)", _ => done(Lang.GetL(lang, "vintagee:recipe-bad", problem), true));
                    return;
                }
                double v = Emc.GetValue(output);
                done(v > 0
                    ? Lang.GetL(lang, "vintagee:recipe-added", NameOf(output), EmcFormat.Format(v))
                    : Lang.GetL(lang, "vintagee:recipe-addednovalue", NameOf(output)), false);
            });
        }

        /// <summary>Takes a hand-written recipe off the server config and remaps.</summary>
        public string RemoveCustomRecipe(string line, string lang, out bool error)
        {
            string message = null;
            bool failed = true;
            RemoveCustomRecipe(null, line, lang, (m, e) => { message = m; failed = e; });
            error = failed;
            return message;
        }

        /// <summary>The same for a player, remapping in the background.</summary>
        public void RemoveCustomRecipe(IServerPlayer player, string line, string lang, Action<string, bool> done)
        {
            if (!Config.CustomRecipes.Remove(line)) { done(Lang.GetL(lang, "vintagee:recipe-notfound", line), true); return; }
            SaveConfig();
            RemapFor(player, "/emc recipe remove", _ => done(Lang.GetL(lang, "vintagee:recipe-removed", line), false));
        }

        void OnRecipeEditRequest(IServerPlayer player, EmcRecipeEditPacket packet)
        {
            if (packet?.Line == null) return;
            if (!player.HasPrivilege(Privilege.controlserver))
            {
                player.SendMessage(GlobalConstants.GeneralChatGroup, Lang.GetL(player.LanguageCode, "vintagee:error-noprivilege"), EnumChatType.CommandError);
                return;
            }
            Action<string, bool> done = (message, error) => SendRecipeList(player, message, error);
            if (packet.Remove) RemoveCustomRecipe(player, packet.Line, player.LanguageCode, done);
            else AddCustomRecipe(player, packet.Line, packet.Replaces, player.LanguageCode, done);
        }

        /// <summary>Opens the /emc contents window for a player.</summary>
        public void SendContentsList(IServerPlayer player)
        {
            StackDataTable table = Emc.StackData;
            // What each would be without the server config: the table built with an empty StackDataModes.
            var plainConfig = new VintageEConfig { StackDataModes = new Dictionary<string, string>() };
            StackDataTable defaults = StackDataTable.Build(Sapi.World, Rules, plainConfig, table.Variants);
            var keys = new List<string>();
            var kinds = new List<byte>();
            var modes = new List<byte>();
            var defaultModes = new List<byte>();
            var fromConfig = new List<bool>();
            foreach (var kv in table.Kinds)
            {
                string key = PlayerEmc.KeyOf(kv.Key);
                if (key == null) continue;
                keys.Add(key);
                kinds.Add((byte)kv.Value);
                modes.Add((byte)table.ModeOf(kv.Key));
                defaultModes.Add((byte)(defaults.CarriesData(kv.Key) ? defaults.ModeOf(kv.Key) : StackDataMode.Item));
                fromConfig.Add(table.Sources.TryGetValue(kv.Key, out string src) && src == "server config");
            }
            serverChannel.SendPacket(new EmcContentsPacket
            {
                Keys = keys.ToArray(),
                Kinds = kinds.ToArray(),
                Modes = modes.ToArray(),
                DefaultModes = defaultModes.ToArray(),
                FromConfig = fromConfig.ToArray(),
                Version = Version
            }, player);
        }

        /// <summary>
        /// Sets (or with <paramref name="mode"/> null, clears) the server config's contents mode for blocks/items and
        /// sends everyone the new table. Values don't change, so nothing is remapped.
        /// </summary>
        public void SetStackDataModes(IEnumerable<CollectibleObject> items, StackDataMode? mode)
        {
            foreach (CollectibleObject c in items)
            {
                string key = ConfigKey(c);
                if (mode == null) Config.StackDataModes.Remove(key);
                else Config.StackDataModes[key] = StackDataTable.ModeName(mode.Value);
            }
            SaveConfig();
            RefreshStackData();
        }

        void OnContentsSetRequest(IServerPlayer player, EmcContentsSetPacket packet)
        {
            if (packet == null || !player.HasPrivilege(Privilege.controlserver)) return;
            string lang = player.LanguageCode;
            var items = (packet.Keys ?? Array.Empty<string>()).Select(k => PlayerEmc.Resolve(Sapi.World, k)).Where(c => c != null && !(c is IEmcStorageItem)).Distinct().ToList();
            if (items.Count == 0) return;
            StackDataMode? mode = packet.Mode < 0 ? (StackDataMode?)null : (StackDataMode)Math.Clamp(packet.Mode, 0, 2);
            SetStackDataModes(items, mode);
            string modeName = mode == null ? Lang.GetL(lang, "vintagee:contents-mode-default") : Lang.GetL(lang, "vintagee:contents-mode-" + StackDataTable.ModeName(mode.Value));
            string msg = items.Count == 1
                ? Lang.GetL(lang, "vintagee:cmd-contents-set", NameOf(items[0]), modeName)
                : Lang.GetL(lang, "vintagee:cmd-contents-setmany", items.Count, modeName);
            player.SendMessage(GlobalConstants.GeneralChatGroup, msg, EnumChatType.CommandSuccess);
            SendContentsList(player);
        }

        /// <summary>Opens (or refreshes) the /emc configure window for a player.</summary>
        public void SendConfig(IServerPlayer player, string message = null, bool error = false, string selected = null)
        {
            var (names, values) = ConfigureCommand.Snapshot(Config);
            serverChannel.SendPacket(new EmcConfigPacket { Names = names, Values = values, Defaults = ConfigureCommand.DefaultTexts(), Message = message ?? "", Error = error, Selected = selected }, player);
        }

        void OnConfigSetRequest(IServerPlayer player, EmcConfigSetPacket packet)
        {
            if (packet?.Name == null || !player.HasPrivilege(Privilege.controlserver)) return;
            string message;
            bool error = false;
            try
            {
                message = packet.Reset
                    ? ConfigureCommand.Reset(this, packet.Name, player.LanguageCode, player)
                    : ConfigureCommand.SetFromText(this, packet.Name, packet.Text ?? "", player.LanguageCode, player);
            }
            catch (FormatException e)
            {
                message = e.Message;
                error = true;
            }
            SendConfig(player, message, error, packet.Name == "*" ? null : packet.Name);
        }

        /// <summary>Tells every client about a change to the watch's time speed, so their clocks and skies keep up.</summary>
        public void BroadcastWatchSpeed(float modifier) => serverChannel?.BroadcastPacket(new WatchSpeedPacket { Modifier = modifier });

        /// <summary>Opens the /emc missing window (or with <paramref name="blacklist"/>, the /emc blacklist window) for a player.</summary>
        public void SendMissingList(IServerPlayer player, EmcMappingReport report, string file, EmcListKind kind = EmcListKind.Missing)
        {
            string WhyOf(CollectibleObject c) => report.MissingWhy != null && report.MissingWhy.TryGetValue(c, out string w) ? w : "";
            List<CollectibleObject> main, other;
            switch (kind)
            {
                case EmcListKind.Blacklist:
                    main = report.Blacklisted;
                    other = report.Missing; // untick "Hide missing" to mix these in
                    break;
                case EmcListKind.GrayList:
                    main = report.Gray ?? new List<CollectibleObject>();
                    other = report.Missing; // untick "Hide missing" to gray-list some
                    break;
                case EmcListKind.NoTransmute:
                    main = Emc.NoTransmute.OrderBy(c => c.Code.ToString(), StringComparer.Ordinal).ToList();
                    // "Show valued items": everything else in the creative inventory that has a value.
                    other = report.Values.Keys.Where(c => CollectibleIndex.IsListed(c) && !Emc.NoTransmute.Contains(c)).ToList();
                    break;
                default:
                    main = report.Missing;
                    other = report.Blacklisted; // "Show blacklisted"
                    break;
            }
            main = main.Where(c => PlayerEmc.KeyOf(c) != null).ToList();
            other = other.Where(c => PlayerEmc.KeyOf(c) != null).ToList();
            serverChannel.SendPacket(new EmcMissingPacket
            {
                Keys = main.Select(PlayerEmc.KeyOf).ToArray(),
                Why = kind == EmcListKind.Missing ? main.Select(WhyOf).ToArray()
                    : kind == EmcListKind.GrayList ? main.Select(c => report.Values.TryGetValue(c, out double v)
                        ? Lang.GetL(player.LanguageCode, "vintagee:gray-valued", EmcFormat.Format(v))
                        : Lang.GetL(player.LanguageCode, "vintagee:gray-waiting")).ToArray()
                    : null,
                OtherKeys = other.Select(PlayerEmc.KeyOf).ToArray(),
                OtherWhy = kind == EmcListKind.Blacklist || kind == EmcListKind.GrayList ? other.Select(WhyOf).ToArray() : null,
                CreativeTotal = report.CreativeTotal,
                ValueCount = report.Values.Count,
                Version = Version,
                File = file,
                Blacklist = kind == EmcListKind.Blacklist,
                Kind = (byte)kind
            }, player);
        }

        #endregion

        #region Client

        public override void StartClientSide(ICoreClientAPI capi)
        {
            HandbookPatches.Patch(this, Mod.Logger);
            Capi = capi;
            // Shift-click to burn (1.26.8). Switched off in the player's settings: the game's slot click isn't touched at all.
            if (ClientConfig?.ShiftClickBurns != false) ShiftClickBurn.Patch(this, capi);
            LookEvent("client side started (the game's last mod phase): the game holds {0} blocks and {1} items", capi.World?.Blocks?.Count ?? 0, capi.World?.Items?.Count ?? 0);
            // The look hook was put in place in Start (see there); this only makes sure it is still there.
            ClientLookPatches.Mod = this;
            ClientLookPatches.Capi = capi;
            if (ClientConfig?.LookHooks != false && ClientLookPatches.PatchedCount < ClientLookPatches.HookCount) ClientLookPatches.Patch(Mod.Logger);
            ClientCheck.Log(this, "StartClientSide");
            capi.Event.LevelFinalize += () => ClientCheck.Log(this, "LevelFinalize");
            // The server's crafting methods: its recipes are here by now, and the items (smelting, grinding) too.
            capi.Event.LevelFinalize += () =>
            {
                try
                {
                    string methods = CraftingRoutes.Normalize(capi.World?.Config?.GetString(CraftingRoutes.WorldKey, null));
                    int props = CraftingRoutes.ApplyProperties(capi, methods), recipes = CraftingRoutes.ApplyRecipes(capi, methods);
                    if (props + recipes > 0) Mod.Logger.Notification("Crafting methods: {0} on this server ({1} item properties and {2} recipes switched off here).", methods, props, recipes);
                }
                catch (Exception e) { Mod.Logger.Warning("Crafting methods could not be applied on this computer: {0}", e.Message); }
            };
            capi.Event.PlayerJoin += p => { if (p == capi.World.Player) ClientCheck.Log(this, "PlayerJoin"); };
            // Safety net, run once the game has finished loading shapes and textures (BlockTexturesLoaded: all three
            // atlases are done). LevelFinalize is too early for this: it can fire while the shape loaders are still
            // running on their own threads, so it saw "nothing applied" and ordered a reload the hook was about to make
            // unnecessary. If the picked look still never got applied by now, load the shapes once more; that pass goes
            // through the hook, which bakes its textures now that the atlases exist.
            capi.Event.BlockTexturesLoaded += () =>
            {
                atlasesReady = true;
                ClientCheck.Log(this, "BlockTexturesLoaded");
                try
                {
                    string look = clientLook ?? (ClientConfig?.Look == VintageEClientConfig.LookServer ? ProjectELook.NormalizeLook(capi.World?.Config?.GetString(WorldLookKey, null) ?? ProjectELook.LookDefault) : ProjectELook.NormalizeLook(ClientConfig?.Look));
                    bool wanted = ProjectELook.MapFor(look) != null;
                    bool applied = (LookResult?.Models ?? 0) + (LookResult?.Textures ?? 0) > 0;
                    if (wanted && !applied && !lookReloadTried && ClientConfig?.HotLooksReload != true)
                    {
                        lookReloadTried = true;
                        Mod.Logger.Warning("Look: {0} was picked but nothing was applied while loading (hook calls: {1}). Rejoin the world to try again, or turn on HotLooksReload in .vintagee to have it reloaded after the world is in.", look, ClientLookPatches.RawCalls);
                    }
                    else if (wanted && !applied && !lookReloadTried)
                    {
                        lookReloadTried = true;
                        Mod.Logger.Notification("Look: {0} was picked but nothing was applied while loading (hook calls: {1}); reloading shapes once to apply it.", look, ClientLookPatches.RawCalls);
                        // BlockTexturesLoaded fires while the game's start-up tesselation can still be running on its
                        // thread pool; a reload then swaps textures under it and the game crashes (TextureSource).
                        WhenTesselationDone(() => ChangeLookNow("nothing applied while loading, hook calls: " + ClientLookPatches.RawCalls));
                    }
                    else LookEvent("textures loaded: {0}, {1} models and {2} textures applied{3}", look, LookResult?.Models ?? 0, LookResult?.Textures ?? 0, wanted ? ", no reload needed" : "");
                }
                catch (Exception e) { Mod.Logger.Warning("Look: the after-load check failed: {0}", e.Message); }
            };
            clientChannel = capi.Network.GetChannel(ChannelName);
            clientChannel.SetMessageHandler<EmcTablePacket>(Guard.FromServer<EmcTablePacket>(Mod.Logger, OnEmcTableReceived));
            clientChannel.SetMessageHandler<TransmuteResultPacket>(Guard.FromServer<TransmuteResultPacket>(Mod.Logger, OnTransmuteResult));
            clientChannel.SetMessageHandler<PlayerEmcPacket>(Guard.FromServer<PlayerEmcPacket>(Mod.Logger, p => PlayerEmc.ApplyOnClient(p, capi.World.Player?.PlayerUID)));
            clientChannel.SetMessageHandler<EmcMissingPacket>(Guard.FromServer<EmcMissingPacket>(Mod.Logger, OnMissingList));
            clientChannel.SetMessageHandler<EmcContentsPacket>(Guard.FromServer<EmcContentsPacket>(Mod.Logger, OnContentsList));
            clientChannel.SetMessageHandler<EmcConfigPacket>(Guard.FromServer<EmcConfigPacket>(Mod.Logger, OnConfigList));
            clientChannel.SetMessageHandler<WatchSpeedPacket>(Guard.FromServer<WatchSpeedPacket>(Mod.Logger, p =>
            {
                ClientWatchModifier = p.Modifier;
                TrinketEffects.ApplyTimeModifier(capi.World.Calendar, p.Modifier);
                watchHud?.Update();
            }));

            // This computer's settings (the look, the watch's icon and glow), and the .vintagee command that opens them.
            ClientConfig ??= VintageEClientConfig.Load(capi);
            lastLookSetting = ClientConfig?.Look;
            capi.ChatCommands.Create("vintagee")
                .WithDescription("Vintage-E settings for this computer (the look of its blocks and items, how the Watch of Flowing Time shows it's on, the EMC display and the learned line on items)")
                .HandleWith(_ =>
                {
                    clientSettingsDialog?.TryClose();
                    clientSettingsDialog = new GuiDialogClientSettings(capi, this);
                    clientSettingsDialog.TryOpen();
                    return TextCommandResult.Success();
                });
            capi.Event.LevelFinalize += () => watchHud = new HudWatchIndicator(capi, this);
            capi.Event.LevelFinalize += () => emcHud = new HudEmcDisplay(capi, this); // your EMC on screen (1.28.0)
            // Ancient Armory on the server, but this computer's own copy of it gave the game no files (1.25.4): said in
            // this player's chat a few seconds after joining, below the server's own lines. See AncientArmoryCheck.
            capi.Event.LevelFinalize += () => capi.Event.RegisterCallback(Guard.Tick(Mod.Logger, "checking Ancient Armory's files on this computer", () =>
            {
                ArmoryCheckHere = AncientArmoryCheck.LookHere(capi);
                string text = AncientArmoryCheck.Message(ArmoryCheckHere, null, admin: true);
                if (string.IsNullOrEmpty(text)) return;
                Mod.Logger.Warning("{0}", text);
                capi.ShowChatMessage(text);
            }), 5000);

            capi.Event.RegisterGameTickListener(Guard.Tick(Mod.Logger, "the Swiftwolf wind sound", WindTick), 250);
            OnEmcTableUpdated += () => ItemEmcGadget.SetDiviningDurability(capi.World, Emc);

            capi.Input.RegisterHotKey(FireHotkey, Lang.Get("vintagee:hotkey-fire"), GlKeys.R, HotkeyType.CharacterControls);
            capi.Input.SetHotKeyHandler(FireHotkey, _ =>
            {
                ItemSlot slot = capi.World.Player?.InventoryManager?.ActiveHotbarSlot;
                if (!(slot?.Itemstack?.Collectible is IVintageEShooter shooter) || !shooter.CanShoot(slot)) return false;
                clientChannel?.SendPacket(new FireProjectilePacket { Hand = 0 });
                return true;
            });

            // ProjectE's other keys. Defaults the game itself doesn't use: until 1.24.1 the extra function was on G (the
            // game's "sit down") and the gem armour's two on X and Shift + X (X is the game's "swap hands").
            capi.Input.RegisterHotKey(ExtraHotkey, Lang.Get("vintagee:hotkey-extra"), GlKeys.B, HotkeyType.CharacterControls);
            capi.Input.SetHotKeyHandler(ExtraHotkey, _ =>
            {
                ItemSlot slot = capi.World.Player?.InventoryManager?.ActiveHotbarSlot;
                if (slot?.Itemstack == null) return false;
                // The Philosopher's Stone's crafting grid opens here: it's a window on this computer.
                if (slot.Itemstack.Collectible is ItemPhilosophersStone) { ItemPhilosophersStone.OpenCrafting(capi); return true; }
                bool has = slot.Itemstack.Collectible is IExtraFunctionItem || slot.Itemstack.Collectible.CollectibleBehaviors.OfType<IExtraFunctionItem>().Any();
                if (!has) return false;
                clientChannel?.SendPacket(new KeyActionPacket { Action = "extra" });
                return true;
            });
            bool SendCharge(string action)
            {
                ItemSlot slot = capi.World.Player?.InventoryManager?.ActiveHotbarSlot;
                if (slot?.Itemstack == null) return false;
                bool has = slot.Itemstack.Collectible is IChargeableItem || slot.Itemstack.Collectible.CollectibleBehaviors.OfType<IChargeableItem>().Any();
                if (!has) return false;
                clientChannel?.SendPacket(new KeyActionPacket { Action = action });
                return true;
            }
            capi.Input.RegisterHotKey(ChargeHotkey, Lang.Get("vintagee:hotkey-charge"), GlKeys.V, HotkeyType.CharacterControls);
            capi.Input.SetHotKeyHandler(ChargeHotkey, _ => SendCharge("charge"));
            capi.Input.RegisterHotKey(UnchargeHotkey, Lang.Get("vintagee:hotkey-uncharge"), GlKeys.V, HotkeyType.CharacterControls, shiftPressed: true);
            capi.Input.SetHotKeyHandler(UnchargeHotkey, _ => SendCharge("uncharge"));
            capi.Input.RegisterHotKey(TabletHotkey, Lang.Get("vintagee:hotkey-tablet"), GlKeys.K, HotkeyType.CharacterControls);
            capi.Input.SetHotKeyHandler(TabletHotkey, _ =>
            {
                IPlayer me = capi.World.Player;
                bool carries = false;
                foreach (string inv in new[] { GlobalConstants.hotBarInvClassName, GlobalConstants.backpackInvClassName, GlobalConstants.characterInvClassName })
                {
                    IInventory own = me?.InventoryManager?.GetOwnInventory(inv);
                    if (own == null) continue;
                    foreach (ItemSlot s in own) if (s?.Itemstack?.Collectible is ItemTransmutationTablet) { carries = true; break; }
                    if (carries) break;
                }
                // Without a tablet the key is left to whatever else is bound to it (1.25.2), as the gem armour's keys are:
                // until then it took K from every other mod and answered "you aren't carrying a tablet" each time.
                if (!carries) return false;
                OpenTransmutationDialog(null);
                return true;
            });
            // The gem armour's keys do nothing (and leave the key to whatever else is bound to it) unless the piece is
            // worn: until 1.24.1 they took the key from everyone and answered "you aren't wearing..." each time.
            bool SendGem(string action, string part)
            {
                if (GemArmor.Worn(capi.World.Player, part) == null) return false;
                clientChannel?.SendPacket(new KeyActionPacket { Action = action });
                return true;
            }
            capi.Input.RegisterHotKey(NightVisionHotkey, Lang.Get("vintagee:hotkey-nightvision"), GlKeys.N, HotkeyType.CharacterControls, shiftPressed: true);
            capi.Input.SetHotKeyHandler(NightVisionHotkey, _ => SendGem("nightvision", "head"));
            capi.Input.RegisterHotKey(StepAssistHotkey, Lang.Get("vintagee:hotkey-stepassist"), GlKeys.N, HotkeyType.CharacterControls);
            capi.Input.SetHotKeyHandler(StepAssistHotkey, _ => SendGem("stepassist", "legs"));
            clientChannel.SetMessageHandler<KeyActionPacket>(Guard.FromServer<KeyActionPacket>(Mod.Logger, p =>
            {
                if (!string.IsNullOrEmpty(p?.Message)) capi.TriggerIngameDiscovery(this, "vintagee-key", p.Message);
            }));
            gemArmorClient = new GemArmorClient(capi);

            // Admins: set the EMC value of whatever is under the mouse (inventory, handbook, any window).
            capi.Input.RegisterHotKey(SetValueHotkey, Lang.Get("vintagee:hotkey-setvalue"), GlKeys.K, HotkeyType.GUIOrOtherControls, ctrlPressed: true);
            capi.Input.SetHotKeyHandler(SetValueHotkey, _ => OpenSetValueBox());
            // Admins: the EMC doctor (/emc diagnose). Ctrl is part of the key, so the plain letter keeps doing what the game
            // binds it to (H opens the handbook); the game only fires a hotkey whose modifiers match exactly, and the handler
            // reports the press as handled.
            capi.Input.RegisterHotKey(DiagnoseHotkey, Lang.Get("vintagee:hotkey-diagnose"), GlKeys.H, HotkeyType.GUIOrOtherControls, ctrlPressed: true);
            capi.Input.SetHotKeyHandler(DiagnoseHotkey, _ => ToggleDiagnose());
            // With Vintage Doctor installed, that key and /emc diagnose open its window at the EMC pages (see DoctorBridge).
            Guard.Run(Mod.Logger, "setting up the doctor's handover to Vintage Doctor", () => Doctor = DoctorBridge.ForClient(this, capi));
            clientChannel.SetMessageHandler<EmcRecipeListPacket>(Guard.FromServer<EmcRecipeListPacket>(Mod.Logger, OnRecipeList));
            clientChannel.SetMessageHandler<EmcCompatListPacket>(Guard.FromServer<EmcCompatListPacket>(Mod.Logger, OnCompatList));
            clientChannel.SetMessageHandler<EmcItemStatePacket>(Guard.FromServer<EmcItemStatePacket>(Mod.Logger, OnItemState));
            clientChannel.SetMessageHandler<EmcReportPacket>(Guard.FromServer<EmcReportPacket>(Mod.Logger, OnReport));
            clientChannel.SetMessageHandler<EmcCraftPacket>(Guard.FromServer<EmcCraftPacket>(Mod.Logger, OnEmcCraftContents));
            clientChannel.SetMessageHandler<AlchemicalBookStatePacket>(Guard.FromServer<AlchemicalBookStatePacket>(Mod.Logger, p => GuiDialogAlchemicalBook.OnState(Capi, p)));
            // /emc diagnose typed in chat: the server asks this computer to send the request, so it carries this side's information.
            clientChannel.SetMessageHandler<EmcDiagnoseRequestPacket>(Guard.FromServer<EmcDiagnoseRequestPacket>(Mod.Logger, p => SendDiagnose(p?.Action ?? "", p?.Arg ?? "")));

            // Tooltips: give every collectible a tiny client-only behaviour that prints its EMC.
            capi.Event.BlockTexturesLoaded += () =>
            {
                int count = 0;
                foreach (CollectibleObject obj in capi.World.Collectibles)
                {
                    if (obj?.Code == null) continue;
                    var bh = new CollectibleBehaviorEmcTooltip(obj, this);
                    var list = new List<CollectibleBehavior>(obj.CollectibleBehaviors ?? Array.Empty<CollectibleBehavior>()) { bh };
                    obj.CollectibleBehaviors = list.ToArray();
                    count++;
                }
                Mod.Logger.VerboseDebug("Added EMC tooltips to {0} collectibles", count);
            };
        }

        ILoadedSound windSound;

        /// <summary>
        /// ProjectE plays a looping wind while you fly with Swiftwolf's Rending Gale. With ProjectE's sounds on, that plays
        /// while you're in the air on flight the ring switched on - not flight from another mod (an angel belt, say).
        /// </summary>
        void WindTick(float dt)
        {
            IClientPlayer player = Capi?.World?.Player;
            bool flying = player?.WorldData != null && player.Entity != null && PlaysRingWind(Emc.ProjectESounds, player.WorldData.FreeMove,
                player.WorldData.CurrentGameMode, player.Entity.OnGround, player.Entity.WatchedAttributes.GetBool(TrinketEffects.FlightKey));
            if (flying && windSound == null)
            {
                windSound = Capi.World.LoadSound(new SoundParams
                {
                    Location = PESounds.Location(PESounds.WindMagic),
                    ShouldLoop = true,
                    RelativePosition = true,
                    Position = new Vec3f(),
                    DisposeOnFinish = false,
                    Volume = 0.6f,
                    SoundType = EnumSoundType.Ambient
                });
                windSound?.Start();
            }
            else if (!flying && windSound != null)
            {
                windSound.Stop();
                windSound.Dispose();
                windSound = null;
            }
        }

        /// <summary>
        /// Whether the ring's wind plays: ProjectE's sounds on, flying in survival, off the ground, and the flight is the
        /// ring's (<see cref="TrinketEffects.FlightKey"/>, which the server sets only when the ring switched flight on).
        /// </summary>
        public static bool PlaysRingWind(bool projectESounds, bool freeMove, EnumGameMode mode, bool onGround, bool ringFlight) =>
            projectESounds && freeMove && ringFlight && mode == EnumGameMode.Survival && !onGround;

        /// <summary>Goes up by one every time the client gets a new EMC table (windows use it to know their values are stale).</summary>
        public int TableVersion { get; private set; }

        void OnEmcTableReceived(EmcTablePacket packet)
        {
            Emc.LoadFromPacket(packet, Capi.World);
            TableVersion++;
            OnEmcTableUpdated?.Invoke();
        }

        void OnTransmuteResult(TransmuteResultPacket packet)
        {
            if (!string.IsNullOrEmpty(packet.ErrorCode))
            {
                string message = Lang.Get("vintagee:error-" + packet.ErrorCode, packet.Args ?? Array.Empty<string>());
                Capi.TriggerIngameError(this, packet.ErrorCode, message);
                // The handbook hides the error at the top of the screen, so Emc Craft's refusals also go in its window and chat.
                if (emcCraftDialog?.IsOpened() == true && (packet.ErrorCode.StartsWith("emccraft-", StringComparison.Ordinal) || packet.ErrorCode == "notenoughemc"))
                {
                    emcCraftDialog.ShowStatus(message);
                    Capi.ShowChatMessage(Lang.Get("vintagee:emccraft-refused", message));
                }
            }
            // Learned at the table, or by the tablet's magnet while the window is shut.
            if (packet.LearnedKey != null)
            {
                ItemStack learned = PlayerEmc.ResolveStack(Capi.World, packet.LearnedKey);
                if (learned != null)
                {
                    string name;
                    try { name = learned.GetName(); } catch { name = learned.Collectible?.Code?.ToShortString() ?? "?"; }
                    Capi.ShowChatMessage(Lang.Get("vintagee:learned", name));
                }
            }
            transmutationDialog?.OnServerResult(packet);
        }

        public void SendTransmuteRequest(TransmuteRequestPacket packet) => clientChannel?.SendPacket(packet);

        /// <summary>The Alchemical Book's window asks the server (1.29.3).</summary>
        public void SendAlchemicalBookRequest(AlchemicalBookRequestPacket packet) => clientChannel?.SendPacket(packet);

        /// <summary>The server answers the Alchemical Book's window (1.29.3).</summary>
        public void SendAlchemicalBookState(IServerPlayer player, AlchemicalBookStatePacket packet) => serverChannel?.SendPacket(packet, player);

        public void SendEmcCraft(EmcCraftPacket packet) => clientChannel?.SendPacket(packet);

        /// <summary>The Emc Craft helper on the player's side (made on first use).</summary>
        public EmcCraft ClientEmcCraft => Capi == null ? null : (EmcCrafting ??= new EmcCraft(this, Capi));

        GuiDialogEmcCraft emcCraftDialog;
        /// <summary>Whether an Emc Craft window is open on this computer.</summary>
        public bool EmcCraftWindowOpen => emcCraftDialog?.IsOpened() == true;

        /// <summary>Opens the Arcane Tablet's crafting window (toggles it when it's open already).</summary>
        public void OpenEmcCraftDialog(bool toggle = true)
        {
            if (Capi == null) return;
            if (!EmcCraft.CarriesArcaneTablet(Capi.World.Player))
            {
                Capi.TriggerIngameError(this, "emccraft-notablet", Lang.Get("vintagee:error-emccraft-notablet"));
                return;
            }
            _ = ClientEmcCraft;
            if (emcCraftDialog != null && emcCraftDialog.IsOpened())
            {
                if (toggle) emcCraftDialog.TryClose();
                return;
            }
            emcCraftDialog?.Dispose();
            emcCraftDialog = new GuiDialogEmcCraft(Capi, this);
            emcCraftDialog.TryOpen();
        }

        public void SendEmcCraftContents(IServerPlayer player, EmcCraftPacket packet) => serverChannel?.SendPacket(packet, player);

        /// <summary>Asks the player's game to send /emc diagnose itself, so the report has that side's information.</summary>
        public void AskClientToDiagnose(IServerPlayer player, string action, string arg)
        {
            long asked = Sapi.World.ElapsedMilliseconds;
            serverChannel?.SendPacket(new EmcDiagnoseRequestPacket { Action = action ?? "", Arg = arg ?? "" }, player);
            // A game that doesn't answer (another Vintage-E version, say): run it here, without that side's information.
            Sapi.Event.RegisterCallback(Guard.Tick(Mod.Logger, "the /emc diagnose fallback", () =>
            {
                if (player.ConnectionState != EnumClientState.Playing) return;
                if (diagnoseRequestAt.TryGetValue(player.PlayerUID, out long at) && at >= asked) return;
                Mod.Logger.Notification("Vintage-E: {0}'s game didn't send the /emc diagnose request; running it without its side", player.PlayerName);
                SendDiagnosis(player, action, arg, player.InventoryManager?.ActiveHotbarSlot?.Itemstack);
            }), 4000);
        }

        readonly System.Collections.Concurrent.ConcurrentDictionary<string, long> diagnoseRequestAt = new System.Collections.Concurrent.ConcurrentDictionary<string, long>();

        /// <summary>
        /// The server's grid after a fill, shown straight away, ahead of the game's own slot updates (those come on its
        /// next game tick). It was added for the handbook pausing single player, which it couldn't cure: a paused game's
        /// server doesn't handle the fill at all. Since 1.26.2 the Emc Craft window un-pauses the game while it is open
        /// (see EmcCraftPause); this stays as the quick first look at the filled grid.
        /// </summary>
        void OnEmcCraftContents(EmcCraftPacket packet)
        {
            if (packet?.Action != EmcCraftAction.Contents || packet.Stacks == null) return;
            try { emcCraftDialog?.CheckContents(packet.Stacks); }
            catch (Exception e) { Capi.Logger.Warning("Vintage-E: Emc Craft: showing the grid: {0}", e.Message); }
        }

        /// <summary>Emc Craft from the handbook: open the window (if needed) and ask the server to fill it for this recipe.</summary>
        public void EmcCraftFill(GridRecipe recipe)
        {
            if (Capi == null || recipe == null) return;
            OpenEmcCraftDialog(toggle: false);
            if (emcCraftDialog?.IsOpened() != true) return;
            // The window may have been open already when the handbook paused the game: a paused game can't fill the grid.
            emcCraftDialog.KeepRunning();
            emcCraftDialog.ShowStatus("");
            SendEmcCraft(EmcCraft.FillRequest(Capi.World, recipe));
        }

        /// <summary>
        /// Tooltip lines saying when this server scales the numbers a tooltip quotes: trinket and gadget costs
        /// (TrinketCostMultiplier), machine speeds (MachineSpeedMultiplier), the watch's speeds. Nothing at the defaults.
        /// </summary>
        public static void AppendServerScaling(IWorldAccessor world, StringBuilder dsc, bool costs, bool machine = false, bool watch = false)
        {
            EmcRegistry emc = VintageEModSystem.Of(world?.Api)?.Emc;
            if (emc == null) return;
            if (costs && Math.Abs(emc.TrinketCostMultiplier - 1) > 1e-9) dsc.AppendLine(Lang.Get("vintagee:server-costs", emc.TrinketCostMultiplier.ToString("0.##")));
            if (machine && Math.Abs(emc.MachineSpeedMultiplier - 1) > 1e-9) dsc.AppendLine(Lang.Get("vintagee:server-machinespeed", emc.MachineSpeedMultiplier.ToString("0.##")));
            if (watch && (Math.Abs(emc.WatchSpeedUp - 10) > 1e-9 || Math.Abs(emc.WatchSlowDown - 3) > 1e-9)) dsc.AppendLine(Lang.Get("vintagee:server-watch", emc.WatchSpeedUp.ToString("0.##"), emc.WatchSlowDown.ToString("0.##")));
        }

        public const string SetValueHotkey = "vintagee-setvalue";
        public const string DiagnoseHotkey = "vintagee-diagnose";

        /// <summary>Client: this computer's settings (ModConfig/vintagee-client.json).</summary>
        public VintageEClientConfig ClientConfig { get; private set; }
        /// <summary>Client: the watch's change to the world's time speed (0 = none), from the server.</summary>
        public float ClientWatchModifier { get; private set; }
        HudWatchIndicator watchHud;
        HudEmcDisplay emcHud;
        GuiDialogClientSettings clientSettingsDialog;
        LoadedTexture watchGlowTexture;
        string watchGlowColor;

        /// <summary>The client settings changed in their window: save them and show the change.</summary>
        string lastLookSetting;
        bool lookReloadTried;

        long clientSavePending;
        public void OnClientConfigChanged()
        {
            // Coalesced: the settings slider fires for every pixel dragged, and each used to be a file write.
            if (clientSavePending == 0 && Capi != null)
                clientSavePending = Capi.Event.RegisterCallback(_ => { clientSavePending = 0; try { ClientConfig?.Save(Capi); } catch (Exception e) { Mod.Logger.Warning("Vintage-E: could not save the client settings: {0}", e.Message); } }, 400);
            watchHud?.Update(true);
            emcHud?.Update(true);
            string look = ClientConfig?.Look;
            if (look != null && lastLookSetting != null && look != lastLookSetting)
            {
                if (ClientConfig?.HotLooksReload == true) ChangeLookNow("setting changed from " + lastLookSetting + " to " + look);
                else LookEvent("look changed from {0} to {1}; it shows the next time a world is joined (HotLooksReload is off)", lastLookSetting, look);
            }
            lastLookSetting = look;
        }

        /// <summary>
        /// Client: a plain texture of the watch's glow colour, drawn over the watch (as the game draws rot over food)
        /// while it's on; null when the glow is off in the settings.
        /// </summary>
        public LoadedTexture WatchGlowTexture()
        {
            if (Capi == null || ClientConfig == null || !ClientConfig.WatchGlow) return null;
            if (watchGlowTexture != null && watchGlowColor == ClientConfig.WatchGlowColor) return watchGlowTexture;
            if (!VintageEClientConfig.TryParseColor(ClientConfig.WatchGlowColor, out int rgb)) rgb = 0x66CCFF;
            int r = (rgb >> 16) & 255, g = (rgb >> 8) & 255, b = rgb & 255;
            int pixel = (255 << 24) | (b << 16) | (g << 8) | r; // RGBA bytes in memory order
            int[] pixels = Enumerable.Repeat(pixel, 16).ToArray();
            watchGlowTexture ??= new LoadedTexture(Capi, 0, 4, 4);
            watchGlowTexture.Width = 4;
            watchGlowTexture.Height = 4;
            Capi.Render.LoadOrUpdateTextureFromRgba(pixels, false, 0, ref watchGlowTexture);
            watchGlowColor = ClientConfig.WatchGlowColor;
            return watchGlowTexture;
        }

        /// <summary>Tooltip line naming the key the fire-projectile control is bound to now (it can be changed in the game's controls).</summary>
        GemArmorClient gemArmorClient;

        /// <summary>The charge key's line in a tooltip, naming the key this player set.</summary>
        public static void AppendChargeKey(IWorldAccessor world, System.Text.StringBuilder dsc)
        {
            if (!(world?.Api is ICoreClientAPI capi)) return;
            string key = null;
            try { key = capi.Input.GetHotKeyByCode(ChargeHotkey)?.CurrentMapping?.ToString(); }
            catch { /* controls not loaded yet */ }
            if (!string.IsNullOrEmpty(key)) dsc.AppendLine(Lang.Get("vintagee:chargekey-line", key));
        }

        public static void AppendFireKey(IWorldAccessor world, System.Text.StringBuilder dsc)
        {
            if (!(world?.Api is ICoreClientAPI capi)) return;
            string key = null;
            try { key = capi.Input.GetHotKeyByCode(FireHotkey)?.CurrentMapping?.ToString(); }
            catch { /* controls not loaded yet */ }
            dsc.AppendLine(string.IsNullOrEmpty(key) ? Lang.Get("vintagee:firekey-unbound") : Lang.Get("vintagee:firekey-line", key));
        }

        GuiDialogEmcSetValue setValueDialog;

        /// <summary>Ctrl+H: opens the EMC doctor's check-up (the server builds it; admins only), or closes it when it's the window on top.</summary>
        bool ToggleDiagnose()
        {
            IClientPlayer player = Capi?.World?.Player;
            if (player == null) return false;
            if (doctorDialog != null && doctorDialog.IsOpened())
            {
                doctorDialog.TryClose();
                return true;
            }
            // Not an admin: the key isn't theirs to use, so it is left to whatever else is bound to it (1.25.2).
            if (!player.HasPrivilege(Privilege.controlserver)) return false;
            SendDiagnose("", "");
            return true;
        }

        int diagnoseSent, diagnoseAnswered;

        /// <summary>Asks the server for a doctor report; if no answer comes in 12 s, says so (the usual reason: Vintage-E isn't running on the server).</summary>
        void SendDiagnose(string action, string arg)
        {
            // With Vintage Doctor on both sides, its window shows the EMC pages (1.26.0); if it doesn't open, the EMC doctor's own does.
            if (Doctor != null && Doctor.Active && Doctor.Open(action, arg))
            {
                if (doctorDialog != null && doctorDialog.IsOpened()) doctorDialog.TryClose();
                return;
            }
            int seq = ++diagnoseSent;
            clientChannel?.SendPacket(DiagnoseRequest(action, arg));
            Capi.Event.RegisterCallback(Guard.Tick(Mod.Logger, "the doctor's no-answer message", () =>
            {
                if (diagnoseAnswered >= seq || seq != diagnoseSent) return;
                string text = Lang.Get("vintagee:doctor-noanswer");
                if (doctorDialog != null && doctorDialog.IsOpened()) doctorDialog.NoAnswer(text);
                else
                {
                    Capi.TriggerIngameError(this, "noanswer", Lang.Get("vintagee:doctor-noanswer-short"));
                    Capi.ShowChatMessage(text);
                }
            }), 12000);
        }

        bool OpenSetValueBox()
        {
            IClientPlayer player = Capi?.World?.Player;
            if (player == null) return false;
            // Not an admin: the key is left to whatever else is bound to it (1.25.2).
            if (!player.HasPrivilege(Privilege.controlserver)) return false;
            ItemStack stack = HoveredStack.Find(Capi);
            if (stack?.Collectible?.Code == null)
            {
                Capi.TriggerIngameError(this, "nothinghovered", Lang.Get("vintagee:setvalue-nothing"));
                return true;
            }
            string key = PlayerEmc.KeyOf(stack.Collectible);
            if (key == null) return true;
            // Ask the server about its lists first; the box opens when the answer comes (OnItemState).
            pendingSetValueStack = stack.Clone();
            clientChannel?.SendPacket(new EmcItemStateRequestPacket { Key = key });
            return true;
        }

        ItemStack pendingSetValueStack;

        void OnItemState(EmcItemStatePacket packet)
        {
            ItemStack stack = pendingSetValueStack;
            if (stack == null || PlayerEmc.KeyOf(stack.Collectible) != packet.Key) return;
            pendingSetValueStack = null;
            string key = packet.Key;
            setValueDialog?.TryClose();
            setValueDialog = new GuiDialogEmcSetValue(Capi, stack, packet, edit =>
            {
                edit.Key = key;
                clientChannel?.SendPacket(edit);
            }, () =>
            {
                byte[] bytes = null;
                try { bytes = stack.ToBytes(); }
                catch { /* explain a new one instead */ }
                clientChannel?.SendPacket(new EmcDumpRequestPacket { Key = key, Stack = bytes });
            });
            setValueDialog.TryOpen();
        }

        /// <summary>The report window's Set value button: the hovered-item value box, for the item it explains.</summary>
        internal void OpenSetValueFor(string key)
        {
            CollectibleObject c = PlayerEmc.Resolve(Capi.World, key);
            if (c?.Code == null) return;
            pendingSetValueStack = new ItemStack(c);
            clientChannel?.SendPacket(new EmcItemStateRequestPacket { Key = key });
        }

        GuiDialogEmcReport reportDialog;

        /// <summary>What this player holds right now, for diagnose requests ("hold it, then click").</summary>
        byte[] HeldStackBytes()
        {
            try { return Capi?.World?.Player?.InventoryManager?.ActiveHotbarSlot?.Itemstack?.ToBytes(); }
            catch { return null; }
        }

        /// <summary>A diagnose request with everything the server can't see on its own: this game's Vintage-E, its table and patches.</summary>
        internal EmcDiagnoseRequestPacket DiagnoseRequest(string action, string arg)
        {
            var p = new EmcDiagnoseRequestPacket { Action = action, Arg = arg, Stack = HeldStackBytes(), HasClientInfo = true };
            BlockPos lookedAt = Capi?.World?.Player?.CurrentBlockSelection?.Position;
            if (lookedAt != null) { p.HasLookedAt = true; p.LookedAtX = lookedAt.X; p.LookedAtY = lookedAt.Y; p.LookedAtZ = lookedAt.Z; p.LookedAtDim = lookedAt.dimension; }
            try
            {
                p.ClientVersion = Version;
                p.ClientDoctorVersion = DoctorBridge.VersionOn(Capi);
                p.ClientTableCount = Emc.Count;
                p.ClientTableHash = Emc.Fingerprint();
                p.ClientTableVersion = TableVersion;
                p.ClientPatched = ClientLookPatches.PatchedCount;
                CollectibleObject held = Capi?.World?.Player?.InventoryManager?.ActiveHotbarSlot?.Itemstack?.Collectible;
                p.ClientHeldHasTooltip = held?.CollectibleBehaviors?.Any(b => b is CollectibleBehaviorEmcTooltip) ?? false;
                p.ClientLog = EmcDiagnose.ClientLogLines(Capi, 25);
                p.ClientHotkeyConflicts = EmcDiagnose.HotkeyConflicts(Capi, new[] { FireHotkey, SetValueHotkey, DiagnoseHotkey });
                p.ClientLookInfo = string.Join("|", new[]
                {
                    ActiveLook ?? "?", ClientConfig?.Look ?? "?", Capi?.World?.Config?.GetString(WorldLookKey, null) ?? "",
                    LookPrefixCalls.ToString(), LookPrefixCollectibles.ToString(),
                    (LookResult?.Models ?? 0).ToString(), (LookResult?.Textures ?? 0).ToString(), (LookResult?.Collectibles ?? 0).ToString(), (LookResult?.MissingShapes?.Count ?? 0).ToString(),
                    ClientLookPatches.PatchedCount.ToString(), (ClientLookPatches.PatchError ?? "").Replace('|', '/'),
                    ClientLookPatches.RawCalls.ToString(), (ClientLookPatches.LastSkipReason ?? "").Replace('|', '/'), LookAppliedEarly.ToString(),
                    LookTrailText(),
                    ClientConfig?.LookHooks == false ? "0" : "1", ClientConfig?.HotLooksReload == false ? "0" : "1"
                });
                p.ClientPatchOwners = EmcDiagnose.HarmonyPatchOwners(ClientLookPatches.HarmonyId);
                p.ClientEmcCraftInfo = HandbookPatches.Info() + "|" + (EmcCraft.CarriesArcaneTablet(Capi.World.Player) ? "1" : "0") + "|" + (emcCraftDialog?.IsOpened() == true ? "1" : "0")
                    + "|" + (emcCraftDialog?.IsOpened() == true ? emcCraftDialog.SyncInfo() : "-|-");
                lock (CollectibleBehaviorEmcTooltip.Failures)
                {
                    p.ClientTooltipFailures = CollectibleBehaviorEmcTooltip.Failures.OrderByDescending(kv => kv.Value.count).Take(10).Select(kv => kv.Key + ": " + kv.Value.count + ": " + kv.Value.last).ToArray();
                }
            }
            catch (Exception e) { Mod.Logger.Warning("Vintage-E: could not gather client details for the diagnosis: {0}", e.Message); }
            return p;
        }

        GuiDialogEmcDoctor doctorDialog;

        void OnReport(EmcReportPacket packet)
        {
            if (packet?.Kind == EmcReport.DiagnoseKind)
            {
                diagnoseAnswered = diagnoseSent;
                // The doctor has its own window (a checklist); the text window closes if it's open.
                if (reportDialog != null && reportDialog.IsOpened()) reportDialog.TryClose();
                if (doctorDialog != null && doctorDialog.IsOpened())
                {
                    doctorDialog.Show(packet);
                    return;
                }
                doctorDialog = new GuiDialogEmcDoctor(Capi, packet,
                    SendDiagnose,
                    (key, stack) => clientChannel?.SendPacket(new EmcDumpRequestPacket { Key = key, Stack = stack }),
                    OpenSetValueFor);
                doctorDialog.TryOpen();
                return;
            }
            if (reportDialog != null && reportDialog.IsOpened())
            {
                reportDialog.Show(packet);
                return;
            }
            reportDialog = new GuiDialogEmcReport(Capi, packet,
                (key, stack) => clientChannel?.SendPacket(new EmcDumpRequestPacket { Key = key, Stack = stack }),
                () => clientChannel?.SendPacket(new EmcDumpRequestPacket { Loops = true }),
                OpenSetValueFor,
                SendDiagnose);
            reportDialog.TryOpen();
        }

        GuiDialogEmcRecipe recipeDialog;

        void OnRecipeList(EmcRecipeListPacket packet)
        {
            if (recipeDialog != null && recipeDialog.IsOpened())
            {
                recipeDialog.Update(packet);
                return;
            }
            recipeDialog = new GuiDialogEmcRecipe(Capi, packet, (line, replaces) => clientChannel?.SendPacket(new EmcRecipeEditPacket { Line = line, Replaces = replaces }),
                line => clientChannel?.SendPacket(new EmcRecipeEditPacket { Line = line, Remove = true }));
            recipeDialog.TryOpen();
        }

        GuiDialogEmcCompat compatDialog;

        void OnCompatList(EmcCompatListPacket packet)
        {
            if (compatDialog != null && compatDialog.IsOpened())
            {
                compatDialog.Update(packet);
                return;
            }
            compatDialog = new GuiDialogEmcCompat(Capi, packet, (key, disabled) => clientChannel?.SendPacket(new EmcCompatSetPacket { Key = key, Disabled = disabled }));
            compatDialog.TryOpen();
        }

        GuiDialogEmcMissing missingDialog;

        void OnMissingList(EmcMissingPacket packet)
        {
            EmcListKind kind = packet.Kind != 0 ? (EmcListKind)packet.Kind : packet.Blacklist ? EmcListKind.Blacklist : EmcListKind.Missing;
            byte from = (byte)kind;
            // The no-transmute and gray list windows edit their own lists; the missing and blacklist windows edit the blacklist.
            byte list = kind == EmcListKind.NoTransmute || kind == EmcListKind.GrayList ? (byte)kind : (byte)0;
            GuiDialogEmcMissing previous = missingDialog != null && missingDialog.IsOpened() && missingDialog.Kind == kind ? missingDialog : null;
            var dialog = new GuiDialogEmcMissing(Capi, packet, previous,
                (keys, value) => clientChannel?.SendPacket(new EmcSetValuePacket { Keys = keys, Value = value, FromBlacklist = packet.Blacklist, FromKind = from }),
                (keys, add) => clientChannel?.SendPacket(new EmcBlacklistPacket { Keys = keys, Add = add, FromBlacklist = packet.Blacklist, FromKind = from, List = list }),
                (domain, add) => clientChannel?.SendPacket(new EmcBlacklistPacket { Domain = domain, Add = add, FromBlacklist = packet.Blacklist, FromKind = from, List = list }),
                (keys, add) => clientChannel?.SendPacket(new EmcBlacklistPacket { Keys = keys, Add = add, FromKind = from, List = (byte)EmcListKind.GrayList }));
            missingDialog?.TryClose();
            missingDialog?.Dispose();
            missingDialog = dialog;
            missingDialog.TryOpen();
        }

        /// <summary>Opens the transmutation GUI (from a table at <paramref name="tablePos"/>, or from a tablet when null).</summary>
        GuiDialogEmcConfig configDialog;

        void OnConfigList(EmcConfigPacket packet)
        {
            if (configDialog != null && configDialog.IsOpened())
            {
                configDialog.Update(packet);
                return;
            }
            configDialog = new GuiDialogEmcConfig(Capi, packet, (name, text) => clientChannel.SendPacket(new EmcConfigSetPacket { Name = name, Text = text }),
                name => clientChannel.SendPacket(new EmcConfigSetPacket { Name = name, Reset = true }));
            configDialog.TryOpen();
        }

        GuiDialogEmcContents contentsDialog;

        void OnContentsList(EmcContentsPacket packet)
        {
            GuiDialogEmcContents previous = contentsDialog != null && contentsDialog.IsOpened() ? contentsDialog : null;
            var dialog = new GuiDialogEmcContents(Capi, packet, previous, (keys, mode) => clientChannel.SendPacket(new EmcContentsSetPacket { Keys = keys, Mode = mode }));
            previous?.TryClose();
            previous?.Dispose();
            contentsDialog = dialog;
            dialog.TryOpen();
        }

        /// <summary>The Transmutation Table's or a tablet's window is open on this player's game.</summary>
        public bool TableWindowOpen => transmutationDialog?.IsOpened() == true;

        /// <param name="tabletSlot">For a tablet: the one that was right-clicked, which the window stays with (1.26.5).</param>
        public void OpenTransmutationDialog(Vintagestory.API.MathTools.BlockPos tablePos, ItemSlot tabletSlot = null)
        {
            if (Capi == null) return;
            if (transmutationDialog != null && transmutationDialog.IsOpened())
            {
                transmutationDialog.TryClose();
                return;
            }
            transmutationDialog?.Dispose();
            transmutationDialog = new GuiDialogTransmutation(Capi, this, tablePos, tabletSlot);
            transmutationDialog.OnClosed += () =>
            {
                SendTransmuteRequest(new TransmuteRequestPacket { Action = TransmuteAction.Close });
            };
            transmutationDialog.TryOpen();
        }

        GuiDialogGemFilter gemFilterDialog;

        /// <summary>Opens (or closes) the Gem of Eternal Density's filter window, from the gem's tool modes.</summary>
        public void OpenGemFilterDialog()
        {
            if (Capi == null) return;
            if (gemFilterDialog != null && gemFilterDialog.IsOpened()) { gemFilterDialog.TryClose(); return; }
            gemFilterDialog?.Dispose();
            gemFilterDialog = new GuiDialogGemFilter(Capi, this);
            gemFilterDialog.TryOpen();
        }

        #endregion

        public override void Dispose()
        {
            ShiftClickBurn.Forget(this);
            if (Sapi != null) TabletMining.Stop();
            transmutationDialog?.Dispose();
            try { if (gemFilterDialog?.IsOpened() == true) gemFilterDialog.TryClose(); } catch { }
            gemFilterDialog?.Dispose();
            missingDialog?.Dispose();
            watchHud?.Dispose();
            emcHud?.Dispose();
            watchGlowTexture?.Dispose();
            windSound?.Stop();
            windSound?.Dispose();
            windSound = null;
            if (Capi != null)
            {
                ProjectELook.DisposeMeshes(Capi);
                ClientLookPatches.Forget(this);
                GuiDialogTransmutation.ForgetWorld();
                PlayerEmc.ForgetClient();
            }
            PlayerEmc.ForgetWorld();
            if (ReferenceEquals(serverInstance, this)) serverInstance = null;
            if (ReferenceEquals(clientInstance, this)) clientInstance = null;
            try { (Sapi?.World ?? (IWorldAccessor)Capi?.World)?.Calendar?.RemoveTimeSpeedModifier(TrinketEffects.TimeModifierName); }
            catch { /* world already gone */ }
            base.Dispose();
        }
    }
}
