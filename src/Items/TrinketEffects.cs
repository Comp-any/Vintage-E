using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace VintageE
{
    /// <summary>
    /// What the rings, stones, amulets, talisman and watch do, run on the server twice a second for every player
    /// carrying an active one (and by pedestals for a fixed spot). Costs are paid with <see cref="EmcWallet"/>;
    /// the Ring of Arcana is free, as in ProjectE.
    /// </summary>
    public class TrinketEffects
    {
        /// <summary>The walk speed bonus older versions gave Swiftwolf's Rending Gale; removed from players on sight.</summary>
        public const string GaleStatCode = "vintageegale";
        /// <summary>On the player entity: flight was switched on by a ring (so only we switch it off again).</summary>
        public const string FlightKey = "vintageeFlight";
        /// <summary>On the player entity: their move speed before Swiftwolf's Rending Gale sped them up (restored afterwards).</summary>
        public const string SpeedBaseKey = "vintageeSpeedBase";
        /// <summary>What Swiftwolf's speed last made the move speed multiplier (see <see cref="SpeedBoost"/>).</summary>
        public const string SpeedSetKey = "vintageeSpeedSet";
        const float Interval = 0.5f;

        // ProjectE: 0.32 EMC a tick each for flying and for the shield.
        public const double FlightCostPerSecond = 6.4, ShieldCostPerSecond = 6.4;
        /// <summary>Swiftwolf's shield: how far it keeps hostile creatures (1.9.2: 8 blocks, was 5) and how often it pushes (every 0.1 s).</summary>
        public const float ShieldRadius = 8;
        /// <summary>How far the Black Hole Band pulls items from; the Void Ring, the better ring, reaches further.</summary>
        public const float BandPullRadius = 7, VoidPullRadius = 12;
        const int ShieldTickMs = 100;
        /// <summary>Players whose shield is up and paid for, with their entity: pushed for by <see cref="ShieldTick"/>.</summary>
        readonly Dictionary<string, Entity> shielded = new Dictionary<string, Entity>();
        /// <summary>Seconds after ring flight ends during which falling doesn't hurt.</summary>
        public const double FlightGraceSeconds = 15;
        /// <summary>Swiftwolf's lightning shot (ProjectE: 832 EMC).</summary>
        public const double LightningCost = 832;
        /// <summary>Zero Ring burst (sneak + right-click): a wide freeze with snow.</summary>
        public const double FreezeBurstCost = 32;
        /// <summary>Mind Stone: EMC a second while it holds your body temperature at normal.</summary>
        public const double TemperCostPerSecond = 1;
        /// <summary>Dark Matter Sword / Red Matter Katar area attack: EMC per creature hit, and how far it reaches.</summary>
        public const double SlayCostEach = 8;
        public const float SlayRadius = 6;

        readonly VintageEModSystem mod;
        readonly ICoreServerAPI sapi;
        readonly Dictionary<string, Dictionary<string, float>> timers = new Dictionary<string, Dictionary<string, float>>();
        readonly Dictionary<string, long> flightEndedMs = new Dictionary<string, long>();
        readonly Dictionary<string, long> lastTeleportMs = new Dictionary<string, long>();
        readonly Dictionary<string, long> lastLightningMs = new Dictionary<string, long>();
        readonly HashSet<string> statsCleaned = new HashSet<string>();
        readonly Dictionary<string, SpeedBoost> speedBoosts = new Dictionary<string, SpeedBoost>();
        readonly Random rand = new Random();
        AssetLocation[] hostile;
        /// <summary>
        /// Whether each kind of creature met so far is on the HostileCreatures list. The list's patterns used to be
        /// matched against every creature in reach on every search (a shield searches ten times a second).
        /// </summary>
        readonly Dictionary<AssetLocation, bool> hostileByCode = new Dictionary<AssetLocation, bool>();
        /// <summary>The searches' filters, made once (a new one used to be made for every search).</summary>
        readonly ActionConsumable<Entity> hostileMatch, repelMatch;

        /// <summary>Forget the cached hostile creature list (after HostileCreatures changes).</summary>
        public void ResetHostile()
        {
            hostile = null;
            hostileByCode.Clear();
        }

        /// <summary>Name of this mod's time speed modifier on the world calendar (the Watch of Flowing Time).</summary>
        public const string TimeModifierName = "vintageewatch";
        /// <summary>The calendar modifier currently applied (0 = none). Mirrored to clients.</summary>
        public float WatchTimeModifier { get; private set; }
        int watchFaster, watchSlower; // players with an active watch this tick, by mode

        public TrinketEffects(VintageEModSystem mod, ICoreServerAPI sapi)
        {
            this.mod = mod;
            this.sapi = sapi;
            hostileMatch = IsHostile;
            repelMatch = e => e is IProjectile || IsHostile(e);
            sapi.Event.RegisterGameTickListener(Guard.Tick(sapi.Logger, "the trinkets' tick", OnTick), (int)(Interval * 1000));
            sapi.Event.RegisterGameTickListener(Guard.Tick(sapi.Logger, "the Swiftwolf shield", ShieldTick), ShieldTickMs);
            sapi.Event.RegisterGameTickListener(Guard.Tick(sapi.Logger, "the trinkets' fast tick", FastTick), ShieldTickMs);
            sapi.Event.PlayerDisconnect += p =>
            {
                Guard.Run(sapi.Logger, "taking the trinkets' flight and speed off a leaving player", () => Release(p));
                speedBoosts.Remove(p.PlayerUID);
                timers.Remove(p.PlayerUID);
                shielded.Remove(p.PlayerUID);
                statsCleaned.Remove(p.PlayerUID);
                flightEndedMs.Remove(p.PlayerUID);
                lastTeleportMs.Remove(p.PlayerUID);
                lastLightningMs.Remove(p.PlayerUID);
                lastFireWallMs.Remove(p.PlayerUID);
                lastY.Remove(p.PlayerUID);
                smiteAcc.Remove(p.PlayerUID);
            };
        }

        double Cost(double baseCost) => baseCost * mod.Config.TrinketCostMultiplier;

        /// <summary>
        /// Whether an effect may change this block: the player's own claim rules, or, for a pedestal (no player),
        /// only unclaimed land and land claimed by the owner of the claim the pedestal itself stands in
        /// (<paramref name="from"/>: where the pedestal is). A pedestal just outside a claim used to harvest the crops
        /// and freeze the ponds inside it; from 1.21.1 to 1.24.0 a pedestal then touched no claim at all, its owner's
        /// own farm included.
        /// </summary>
        bool MayChange(IPlayer byPlayer, BlockPos pos, BlockPos from = null)
        {
            try
            {
                if (byPlayer != null) return sapi.World.Claims.TryAccess(byPlayer, pos, EnumBlockAccessFlags.BuildOrBreak);
                if (from != null) return MayTakeFrom(from, pos);
                LandClaim[] claims = sapi.World.Claims.Get(pos);
                return claims == null || claims.Length == 0;
            }
            catch { return false; }
        }

        // ------------------------------------------------------------------ pedestal weather

        /// <summary>Loaded pedestals holding an Evertide or Volcanite Amulet, and which.</summary>
        readonly Dictionary<BlockPos, string> weatherPedestals = new Dictionary<BlockPos, string>();
        /// <summary>Savegame key: the game's precipitation override was set by a pedestal (so only we reset it).</summary>
        const string WeatherOwnedKey = "vintageePedestalWeather";

        /// <summary>
        /// A pedestal's amulet changed (null: none, or the pedestal was removed/unloaded). An Evertide Amulet on any
        /// loaded pedestal brings rain; otherwise a Volcanite Amulet stops it; with neither, the weather is the game's again.
        /// </summary>
        /// <summary>
        /// At server start nothing of ours is running yet, so anything left behind by a crash is cleared: the watch's
        /// time-speed modifier (its first tick only removes it on a change) and a pedestal's rain override, which
        /// the pedestal re-asserts itself once its chunk loads.
        /// </summary>
        public void ReconcileAfterStart()
        {
            try { sapi.World.Calendar?.RemoveTimeSpeedModifier(TimeModifierName); } catch { }
            try
            {
                if (sapi.WorldManager.SaveGame.GetData<bool>(WeatherOwnedKey, false) && weatherPedestals.Count == 0 && SetPrecipitationOverride(null))
                    sapi.WorldManager.SaveGame.StoreData(WeatherOwnedKey, false);
            }
            catch { }
        }

        public void SetPedestalWeather(BlockPos pos, string kind)
        {
            if (pos == null) return;
            if (kind == "evertideamulet" || kind == "volcaniteamulet") weatherPedestals[pos.Copy()] = kind;
            else if (!weatherPedestals.Remove(pos)) return;
            float? want = weatherPedestals.ContainsValue("evertideamulet") ? 1f : weatherPedestals.ContainsValue("volcaniteamulet") ? 0f : (float?)null;
            bool owned = sapi.WorldManager.SaveGame.GetData<bool>(WeatherOwnedKey, false);
            if (want == null && !owned) return;
            if (SetPrecipitationOverride(want)) sapi.WorldManager.SaveGame.StoreData(WeatherOwnedKey, want != null);
        }

        /// <summary>
        /// Sets the game's precipitation override (what /weather setprecip does; null = automatic) and tells the clients.
        /// The command itself can't be used: it needs a player to run it.
        /// </summary>
        bool SetPrecipitationOverride(float? level)
        {
            try
            {
                ModSystem weather = sapi.ModLoader.Systems.FirstOrDefault(s => s.GetType().Name == "WeatherSystemServer");
                var prop = weather?.GetType().GetProperty("OverridePrecipitation");
                if (prop == null) return false;
                if (Equals(prop.GetValue(weather), level)) return true;
                prop.SetValue(weather, level);
                weather.GetType().GetMethod("broadCastConfigUpdate", Type.EmptyTypes)?.Invoke(weather, null);
                return true;
            }
            catch (Exception e)
            {
                sapi.Logger.Warning("Vintage-E: could not change the weather for a pedestal: {0}", e.Message);
                return false;
            }
        }

        /// <summary>Pays <paramref name="baseCost"/> × the cost multiplier, or tells the player they can't.</summary>
        public bool Pay(IServerPlayer player, double baseCost)
        {
            double cost = Cost(baseCost);
            if (EmcWallet.TryPay(player, cost)) return true;
            ItemEmcGadget.Tell(player, Lang.GetL(player.LanguageCode, "vintagee:error-notenoughemc", EmcFormat.Format(cost), EmcFormat.Total(EmcWallet.Balance(player))));
            return false;
        }

        public bool IsHostile(Entity e)
        {
            if (e == null || !e.Alive || e is EntityPlayer || !(e is EntityAgent) || e.Code == null) return false;
            if (hostileByCode.TryGetValue(e.Code, out bool known)) return known;
            bool match = MatchesHostileList(e.Code, out bool settled);
            if (settled) hostileByCode[e.Code] = match;
            return match;
        }

        /// <summary>
        /// The HostileCreatures patterns against one creature code, as it was done for every creature on every search
        /// before 1.21.1. <paramref name="settled"/> is false when a pattern turned out unusable and was dropped (the
        /// answer is then "no" for this once, and nothing is remembered).
        /// </summary>
        public bool MatchesHostileList(AssetLocation code, out bool settled)
        {
            settled = true;
            hostile ??= mod.Config.HostileCreatures.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => new AssetLocation(p)).ToArray();
            foreach (AssetLocation pattern in hostile)
            {
                // A bad pattern (an unfinished @regex in the settings) must not take a tick listener down.
                try { if (WildcardUtil.Match(pattern, code)) return true; }
                catch (Exception ex)
                {
                    mod.Mod.Logger.Warning("Vintage-E: HostileCreatures entry {0} can't be used: {1}", pattern, ex.Message);
                    hostile = hostile.Where(h => h != pattern).ToArray();
                    hostileByCode.Clear();
                    settled = false;
                    return false;
                }
            }
            return false;
        }

        /// <summary>True once per <paramref name="seconds"/> for this player and key.</summary>
        bool Every(string uid, string key, float seconds)
        {
            if (!timers.TryGetValue(uid, out var t)) timers[uid] = t = new Dictionary<string, float>();
            t.TryGetValue(key, out float acc);
            acc += Interval;
            if (acc + 1e-4 < seconds) { t[key] = acc; return false; }
            t[key] = 0;
            return true;
        }

        void OnTick(float dt)
        {
            watchFaster = watchSlower = 0;
            foreach (IPlayer p in sapi.World.AllOnlinePlayers)
            {
                if (!(p is IServerPlayer player) || player.ConnectionState != EnumClientState.Playing || player.Entity == null || !player.Entity.Alive) continue;
                try { TickPlayer(player); }
                catch (Exception e) { sapi.Logger.Warning("Vintage-E trinkets for {0}: {1}", player.PlayerName, e.Message); }
            }
            UpdateWorldTime();
        }

        /// <summary>
        /// The Watch of Flowing Time changes how fast time passes for the whole world (like sleeping does), as long as
        /// someone has one switched on and can pay for it. Speeding up wins over slowing down.
        /// </summary>
        void UpdateWorldTime()
        {
            float want = 0;
            if (mod.Config.WatchChangesWorldTime)
            {
                // The game's base is 60 "time speed"; the modifier is added to it.
                if (watchFaster > 0) want = 60f * Math.Max(0, (float)mod.Config.WatchSpeedUp - 1);
                else if (watchSlower > 0) want = -60f * (1 - 1 / Math.Max(1, (float)mod.Config.WatchSlowDown));
            }
            if (Math.Abs(want - WatchTimeModifier) < 0.01f) return;
            WatchTimeModifier = want;
            ApplyTimeModifier(sapi.World.Calendar, want);
            mod.BroadcastWatchSpeed(want);
        }

        public static void ApplyTimeModifier(IGameCalendar calendar, float value)
        {
            if (calendar == null) return;
            if (Math.Abs(value) < 0.01f) calendar.RemoveTimeSpeedModifier(TimeModifierName);
            else calendar.SetTimeSpeedModifier(TimeModifierName, value);
        }

        public static IEnumerable<(ItemSlot slot, ItemEmcTrinket trinket)> CarriedTrinkets(IPlayer player)
        {
            foreach (ItemSlot slot in EmcWallet.CarriedSlots(player))
            {
                if (slot.Itemstack.Collectible is ItemEmcTrinket t) yield return (slot, t);
            }
        }

        /// <summary>Trinkets that are working: switched-on ones and the always-on talisman.</summary>
        public static IEnumerable<(ItemSlot slot, ItemEmcTrinket trinket)> ActiveTrinkets(IPlayer player)
        {
            foreach (var (slot, t) in CarriedTrinkets(player))
            {
                if (t.IsAlwaysOn || (t.IsToggleable && ItemEmcTrinket.IsActive(slot.Itemstack))) yield return (slot, t);
            }
        }

        /// <summary>The ring each Ring of Arcana effect copies, in <see cref="ItemEmcTrinket.ArcanaModes"/> order.</summary>
        static readonly string[] ArcanaRings = { "zeroring", "ignitionring", "harvestgoddessband", "swiftwolfsrendinggale" };

        /// <summary>
        /// The effects of an active trinket: its own kind; for the Ring of Arcana every one of its four ring effects
        /// that is switched on; for the Void Ring the Gem of Eternal Density and the Black Hole Band.
        /// </summary>
        public static IEnumerable<string> EffectsOf(ItemEmcTrinket t, ItemStack stack)
        {
            if (t.Kind == "ringofarcana")
            {
                for (int i = 0; i < ArcanaRings.Length; i++)
                {
                    if (ItemEmcTrinket.ArcanaEnabled(stack, i)) yield return ArcanaRings[i];
                }
                yield break;
            }
            if (t.Kind == "voidring")
            {
                yield return "gemofeternaldensity";
                yield return "voidpull"; // the band's pull, with the ring's longer reach
                yield break;
            }
            yield return t.Kind;
        }

        /// <summary>A switched-on Swiftwolf's Rending Gale whose mode includes flight (shield-only mode never pays for flight, so it gives no fall protection).</summary>
        public static bool HasGaleFlight(IPlayer player)
        {
            foreach (var (slot, t) in ActiveTrinkets(player))
            {
                if (!EffectsOf(t, slot.Itemstack).Contains("swiftwolfsrendinggale")) continue;
                bool free = t.Kind == "ringofarcana"; // the Arcana's flight is free and always on
                int mode = free ? 0 : GameMath.Clamp(ItemEmcTrinket.GetMode(slot.Itemstack), 0, ItemEmcTrinket.GaleModes.Length - 1);
                if (mode != 2) return true;
            }
            return false;
        }

        public static bool HasActiveEffect(IPlayer player, string effect)
        {
            foreach (var (slot, t) in ActiveTrinkets(player))
            {
                if (EffectsOf(t, slot.Itemstack).Contains(effect)) return true;
            }
            return false;
        }

        /// <summary>ProjectE's fire protection: carrying an Ignition Ring, Volcanite Amulet or Ring of Arcana (on or off).</summary>
        public static bool IsFireProof(IPlayer player)
        {
            foreach (var (_, t) in CarriedTrinkets(player))
            {
                if (t.Kind == "ignitionring" || t.Kind == "volcaniteamulet" || t.Kind == "ringofarcana") return true;
            }
            return false;
        }

        /// <summary>Flying on a ring now, or stopped within the last <see cref="FlightGraceSeconds"/> (so the landing doesn't hurt).</summary>
        public bool FlightProtects(IPlayer player)
        {
            if (player?.Entity?.WatchedAttributes.GetBool(FlightKey) == true) return true;
            return flightEndedMs.TryGetValue(player?.PlayerUID ?? "", out long ms) && sapi.World.ElapsedMilliseconds - ms < FlightGraceSeconds * 1000;
        }

        // What one player's tick works with, kept between players and ticks: every player's inventories were walked
        // three times a tick through iterators, with new lists and sets each time, whether they carried a trinket or not.
        readonly List<(ItemSlot slot, ItemEmcTrinket trinket)> carriedBuffer = new List<(ItemSlot slot, ItemEmcTrinket trinket)>();
        readonly List<ItemSlot> paidGaleSlots = new List<ItemSlot>();
        readonly HashSet<string> done = new HashSet<string>();
        readonly string[] effectBuffer = new string[4];

        /// <summary>The trinkets a player carries (hotbar, backpack, worn), in <see cref="EmcWallet.CarriedSlots"/> order, into <paramref name="into"/>.</summary>
        public static void CollectTrinkets(IPlayer player, List<(ItemSlot slot, ItemEmcTrinket trinket)> into)
        {
            into.Clear();
            var inv = player?.InventoryManager;
            if (inv == null) return;
            foreach (string name in EmcWallet.CarriedInventories)
            {
                IInventory own = inv.GetOwnInventory(name);
                if (own == null) continue;
                int count = own.Count;
                for (int i = 0; i < count; i++)
                {
                    ItemSlot slot = own[i];
                    if (slot?.Itemstack?.Collectible is ItemEmcTrinket t) into.Add((slot, t));
                }
            }
        }

        /// <summary><see cref="EffectsOf"/> into a buffer of four; returns how many.</summary>
        internal static int EffectsInto(ItemEmcTrinket t, ItemStack stack, string[] into)
        {
            string kind = t.Kind;
            if (kind == "ringofarcana")
            {
                int n = 0;
                for (int i = 0; i < ArcanaRings.Length; i++)
                {
                    if (ItemEmcTrinket.ArcanaEnabled(stack, i)) into[n++] = ArcanaRings[i];
                }
                return n;
            }
            if (kind == "voidring")
            {
                into[0] = "gemofeternaldensity";
                into[1] = "voidpull";
                return 2;
            }
            into[0] = kind;
            return 1;
        }

        void TickPlayer(IServerPlayer player)
        {
            string uid = player.PlayerUID;
            EntityPlayer entity = player.Entity;
            if (statsCleaned.Add(uid)) entity.Stats?.Remove("walkspeed", GaleStatCode);

            bool wantFlight = false, wantShield = false, flightFree = false, shieldFree = false;
            float speed = 1;
            paidGaleSlots.Clear();
            done.Clear(); // the same effect twice doesn't stack
            CollectTrinkets(player, carriedBuffer);
            bool carriesHarvestBand = false;

            bool putOutFires = false;
            for (int carriedIndex = 0; carriedIndex < carriedBuffer.Count; carriedIndex++)
            {
                var (slot, t) = carriedBuffer[carriedIndex];
                if (t.Kind == "harvestgoddessband") carriesHarvestBand = true;
                // ProjectE: an Ignition Ring that is switched off puts out fire right around you.
                if (t.Kind == "ignitionring" && slot.Itemstack != null && !ItemEmcTrinket.IsActive(slot.Itemstack)) putOutFires = true;
                // Only the ones that are working: switched on, or the always-on talisman.
                if (slot.Itemstack == null || !(t.IsAlwaysOn || (t.IsToggleable && ItemEmcTrinket.IsActive(slot.Itemstack)))) continue;
                bool free = t.Kind == "ringofarcana"; // ProjectE's Arcana costs nothing
                int effects = EffectsInto(t, slot.Itemstack, effectBuffer);
                for (int effectIndex = 0; effectIndex < effects; effectIndex++)
                {
                    string effect = effectBuffer[effectIndex];
                    if (effect == "swiftwolfsrendinggale")
                    {
                        int mode = free ? 0 : GameMath.Clamp(ItemEmcTrinket.GetMode(slot.Itemstack), 0, ItemEmcTrinket.GaleModes.Length - 1);
                        bool flight = mode != 2, shield = mode != 1;
                        wantFlight |= flight;
                        wantShield |= shield;
                        if (free) { flightFree |= flight; shieldFree |= shield; }
                        else
                        {
                            paidGaleSlots.Add(slot);
                            // The speed is for flying (and running) with it: shield-only mode leaves your speed alone.
                            if (flight) speed = Math.Max(speed, ItemEmcTrinket.GaleSpeeds[ItemEmcTrinket.GetSpeedLevel(slot.Itemstack)]);
                        }
                        continue;
                    }
                    string key = effect + (effect == "gemofeternaldensity" ? slot.GetHashCode().ToString() : "");
                    if (!done.Add(key)) continue;
                    IServerPlayer payer = free ? null : player;
                    switch (effect)
                    {
                        case "blackholeband":
                            Attract(entity.Pos.XYZ.Add(0, 0.5, 0), BandPullRadius);
                            break;
                        case "voidpull":
                            Attract(entity.Pos.XYZ.Add(0, 0.5, 0), VoidPullRadius);
                            break;
                        case "harvestgoddessband":
                            if (Every(uid, effect, 1))
                            {
                                Grow(entity.Pos.AsBlockPos, 5, 6, payer, payer == null ? 0 : Cost(4));
                                Harvest(entity.Pos.AsBlockPos, 5, player);
                            }
                            break;
                        case "watchofflowingtime":
                            bool faster = ItemEmcTrinket.GetMode(slot.Itemstack) == 0;
                            if (!EmcWallet.TryPay(player, Cost((faster ? 8 : 4) * Interval))) break;
                            if (faster)
                            {
                                watchFaster++;
                                if (Every(uid, effect, 1)) Grow(entity.Pos.AsBlockPos, 6, 4, null, 0);
                            }
                            else
                            {
                                watchSlower++;
                                Slow(entity.Pos.XYZ, 10);
                            }
                            break;
                        case "ignitionring":
                            if (Every(uid, effect, 1)) Burn(entity.Pos.XYZ, 5, entity, payer, payer == null ? 0 : Cost(4));
                            break;
                        case "zeroring":
                            Freeze(entity.Pos.AsBlockPos, 3, player);
                            if (Every(uid, "snow", 1)) LaySnow(entity.Pos.AsBlockPos, 3, 3, player);
                            break;
                        case "mindstone":
                            Temper(player);
                            break;
                        case "bodystone":
                            if (Every(uid, effect, 2)) Feed(player, ItemEmcTrinket.FeedsNutrition(slot.Itemstack));
                            break;
                        case "soulstone":
                            if (Every(uid, effect, 1)) Heal(player);
                            break;
                        case "lifestone":
                            if (Every(uid, "life-feed", 2)) Feed(player, ItemEmcTrinket.FeedsNutrition(slot.Itemstack));
                            if (Every(uid, "life-heal", 1)) Heal(player);
                            break;
                        case "repairtalisman":
                            if (Every(uid, effect, 1)) Repair(player);
                            break;
                        case "gemofeternaldensity":
                            if (Every(uid, key, 2)) Condense(player, slot); // per slot: two gems used to share one timer
                            break;
                    }
                }
            }

            if (putOutFires)
            {
                Vec3d p = entity.Pos.XYZ;
                FireUtil.PutOut(sapi.World, new BlockPos((int)Math.Floor(p.X - 1.3), (int)Math.Floor(p.Y - 1), (int)Math.Floor(p.Z - 1.3), entity.Pos.Dimension),
                    new BlockPos((int)Math.Floor(p.X + 1.3), (int)Math.Floor(p.Y + 2.9), (int)Math.Floor(p.Z + 1.3), entity.Pos.Dimension), pos => MayChange(player, pos));
            }

            GemArmor.ServerTick(this, player, Every(uid, "gem-heal", 1), Every(uid, "gem-feed", 1));

            // Gem helmet: you never run out of air (ProjectE's gives water breathing).
            if (EntityBehaviorVintageE.ArmorPieces(player, "gem", out _) > 0 && WearsGemHead(player))
            {
                ITreeAttribute oxygen = entity.WatchedAttributes.GetTreeAttribute("oxygen");
                if (oxygen != null)
                {
                    float max = oxygen.GetFloat("maxoxygen", 0), cur = oxygen.GetFloat("currentoxygen", 0);
                    if (max > 0 && cur < max) { oxygen.SetFloat("currentoxygen", max); entity.WatchedAttributes.MarkPathDirty("oxygen"); }
                }
            }

            // ProjectE: a Harvest Goddess Band that is switched off still makes nearby crops grow, slowly and for free.
            if (!done.Contains("harvestgoddessband") && carriesHarvestBand && Every(uid, "harvest-passive", 2))
            {
                Grow(entity.Pos.AsBlockPos, 5, 3, null, 0);
            }

            // Swiftwolf's Rending Gale: shield and flight, paid for per second (the ring switches off when you can't pay).
            bool outOfEmc = false;
            bool shieldUp = false;
            if (wantShield)
            {
                if (shieldFree || EmcWallet.TryPay(player, Cost(ShieldCostPerSecond * Interval))) shieldUp = true;
                else outOfEmc = true;
            }
            if (shieldUp) shielded[uid] = entity; // pushed every 0.1 s by ShieldTick
            else shielded.Remove(uid);
            // Moving costs more the faster you go: flying 6.4 EMC/s × speed, running 6.4 EMC/s × (speed - 1).
            // Only real flight is paid: a jump, a fall or a ladder with the ring on used to cost 6.4 EMC/s too.
            bool airborne = !entity.OnGround && !entity.Swimming;
            bool flying = wantFlight && airborne && player.WorldData.FreeMove && entity.Controls.IsFlying;
            double moveCost = flying && !flightFree ? FlightCostPerSecond * speed
                : !flying && speed > 1 && entity.Controls.TriesToMove ? FlightCostPerSecond * (speed - 1) : 0;
            if (moveCost > 0 && !EmcWallet.TryPay(player, Cost(moveCost * Interval)))
            {
                outOfEmc = true;
            }
            if (outOfEmc && !flightFree && !shieldFree)
            {
                foreach (ItemSlot s in paidGaleSlots)
                {
                    s.Itemstack.Attributes.SetBool(ItemEmcTrinket.ActiveKey, false);
                    s.MarkDirty();
                }
                ItemEmcGadget.Tell(player, Lang.GetL(player.LanguageCode, "vintagee:gale-outofemc"));
                wantFlight = false;
                speed = 1;
            }
            SetFlight(player, wantFlight);
            // Speed comes with the paid ring: while flying for free on the Ring of Arcana, nothing is paid, so no speed.
            bool speedPaid = paidGaleSlots.Count > 0 && !outOfEmc && !(flying && flightFree);
            SetSpeed(player, speedPaid ? speed : 1);
        }

        static bool WearsGemHead(IPlayer player)
        {
            IInventory gear = player?.InventoryManager?.GetOwnInventory(GlobalConstants.characterInvClassName);
            if (gear == null) return false;
            foreach (ItemSlot slot in gear)
            {
                AssetLocation code = slot?.Itemstack?.Collectible?.Code;
                if (code != null && code.Domain == VintageEModSystem.ModId && code.Path == "matterarmor-gem-head") return true;
            }
            return false;
        }

        /// <summary>
        /// Swiftwolf's speed: multiplies the player's move speed (running and flying) by <paramref name="factor"/>,
        /// remembering what it was so it can be put back. Creative and spectator players are left alone.
        /// </summary>
        void SetSpeed(IServerPlayer player, float factor, bool tellClients = true)
        {
            IWorldPlayerData wd = player.WorldData;
            if (wd == null || player.Entity == null) return;
            if (wd.CurrentGameMode == EnumGameMode.Creative || wd.CurrentGameMode == EnumGameMode.Spectator) return;
            SyncedTreeAttribute attrs = player.Entity.WatchedAttributes;
            // The base and the last number written are kept with the player (the multiplier itself is saved too, so a
            // restart with the ring on carries on); the rest only matters while the server runs.
            bool ours = attrs.HasAttribute(SpeedBaseKey);
            speedBoosts.TryGetValue(player.PlayerUID, out SpeedBoost boost);
            if (!ours) boost = default;
            boost.Base = ours ? attrs.GetFloat(SpeedBaseKey, 1) : (float?)null;
            // No record of the last number (the ring was on when 1.25.2 went in): what's there now counts as the ring's.
            boost.Set = ours ? attrs.GetFloat(SpeedSetKey, wd.MoveSpeedMultiplier) : 0;
            float? next = boost.Next(factor, wd.MoveSpeedMultiplier);
            if (boost.Base == null)
            {
                speedBoosts.Remove(player.PlayerUID);
                if (ours) { attrs.RemoveAttribute(SpeedBaseKey); attrs.RemoveAttribute(SpeedSetKey); }
            }
            else
            {
                speedBoosts[player.PlayerUID] = boost;
                if (!ours || Math.Abs(attrs.GetFloat(SpeedBaseKey, 1) - boost.Base.Value) > 1e-6f) attrs.SetFloat(SpeedBaseKey, boost.Base.Value);
                if (!attrs.HasAttribute(SpeedSetKey) || Math.Abs(attrs.GetFloat(SpeedSetKey) - boost.Set) > 1e-6f) attrs.SetFloat(SpeedSetKey, boost.Set);
            }
            if (next != null)
            {
                wd.MoveSpeedMultiplier = next.Value;
                if (tellClients) player.BroadcastPlayerData();
            }
        }

        /// <summary>
        /// A player is leaving: what the trinkets and the gem leggings changed on them is taken off again before the
        /// game saves them (1.25.2), and put back half a second after they next join. Flight, move speed and the walk
        /// and jump stats are saved with the player, so a server that later ran without Vintage-E, or without the ring,
        /// left them flying, fast and jumping high for good.
        /// </summary>
        void Release(IServerPlayer player)
        {
            if (player?.Entity == null || player.WorldData == null) return;
            SetSpeed(player, 1, tellClients: false);
            SetFlight(player, false, tellClients: false);
            GemArmor.ClearStats(player.Entity);
        }

        /// <summary>Switches flying (the game's free move) on or off for a survival player. Only undoes flight it switched on.</summary>
        void SetFlight(IServerPlayer player, bool on, bool tellClients = true)
        {
            IWorldPlayerData wd = player.WorldData;
            if (wd == null || player.Entity == null) return;
            if (wd.CurrentGameMode == EnumGameMode.Creative || wd.CurrentGameMode == EnumGameMode.Spectator) return;
            SyncedTreeAttribute attrs = player.Entity.WatchedAttributes;
            bool ours = attrs.GetBool(FlightKey);
            if (on)
            {
                if (!wd.FreeMove)
                {
                    wd.FreeMove = true;
                    attrs.SetBool(FlightKey, true);
                    player.BroadcastPlayerData();
                }
            }
            else if (ours)
            {
                attrs.RemoveAttribute(FlightKey);
                if (wd.FreeMove)
                {
                    wd.FreeMove = false;
                    if (tellClients) player.BroadcastPlayerData();
                }
                flightEndedMs[player.PlayerUID] = sapi.World.ElapsedMilliseconds;
            }
        }

        // ------------------------------------------------------------------ effects (also used by pedestals)

        /// <summary>
        /// Whether a block at <paramref name="at"/> (a pedestal, a chest) may take what lies at <paramref name="pos"/>:
        /// unclaimed land, or a claim of the same owner as the one the block itself stands in. Nothing is pulled out of
        /// someone else's claim.
        /// </summary>
        bool MayTakeFrom(BlockPos at, BlockPos pos)
        {
            try
            {
                LandClaim[] there = sapi.World.Claims.Get(pos);
                if (there == null || there.Length == 0) return true;
                LandClaim[] here = sapi.World.Claims.Get(at);
                if (here == null || here.Length == 0) return false;
                foreach (LandClaim c in there)
                {
                    if (!here.Any(h => ReferenceEquals(h, c) || (h.OwnedByPlayerUid != null && h.OwnedByPlayerUid == c.OwnedByPlayerUid))) return false;
                }
                return true;
            }
            catch { return false; }
        }

        /// <summary>Pulls loose items towards <paramref name="center"/>. With <paramref name="outsideClaimsOnly"/> (a block, no player), only from unclaimed land or the block's own claim.</summary>
        public void Attract(Vec3d center, float radius, bool outsideClaimsOnly = false)
        {
            BlockPos at = center.AsBlockPos;
            foreach (Entity e in sapi.World.GetEntitiesAround(center, radius, radius, x => x is EntityItem && x.Alive))
            {
                // A pedestal or chest (no player) leaves what lies inside someone else's claim alone.
                if (outsideClaimsOnly && !MayTakeFrom(at, e.Pos.AsBlockPos)) continue;
                Vec3d dir = center.SubCopy(e.Pos.XYZ);
                double dist = dir.Length();
                if (dist < 0.75) continue;
                dir.Mul(Math.Min(0.35, 0.08 + dist * 0.04) / dist);
                e.Pos.Motion.Set(dir.X, dir.Y + 0.04, dir.Z);
            }
        }

        /// <summary>Advances random crops around <paramref name="center"/> by one growth stage.</summary>
        public int Grow(BlockPos center, int radius, int attempts, IServerPlayer payer, double costEach)
        {
            IBlockAccessor ba = sapi.World.BlockAccessor;
            int grown = 0;
            // One position moved from spot to spot (a new one used to be made for every try and every scanned block).
            ReadyBlockTables();
            BlockPos pos = center.Copy();
            for (int i = 0; i < attempts; i++)
            {
                int dx = rand.Next(-radius, radius + 1), dy = rand.Next(-2, 3), dz = rand.Next(-radius, radius + 1);
                pos.Set(center.X + dx, center.Y + dy, center.Z + dz);
                Block block = ba.GetBlock(pos);
                Block next = NextCropStageCached(block);
                if (next == null) continue;
                if (payer != null && !EmcWallet.TryPay(payer, costEach)) break;
                ba.ExchangeBlock(next.BlockId, pos.Copy());
                grown++;
            }
            return grown;
        }

        // What the scans ask of a block, remembered per block id (blocks don't change while a world runs): the
        // next crop stage, whether a crop is ripe, whether a fluid is still water. 0 = not asked yet.
        Block[] nextStageById = Array.Empty<Block>();
        byte[] nextStageKnown = Array.Empty<byte>(), ripeById = Array.Empty<byte>(), stillWaterById = Array.Empty<byte>();
        Block iceBlock, snowBlock;

        /// <summary>Sizes the per-block tables to the world's block list (once; again only if the list grew).</summary>
        void ReadyBlockTables()
        {
            int count = sapi.World.Blocks.Count;
            if (ripeById.Length >= count) return;
            nextStageById = new Block[count];
            nextStageKnown = new byte[count];
            ripeById = new byte[count];
            stillWaterById = new byte[count];
        }

        Block NextCropStageCached(Block block)
        {
            if (block == null) return null;
            int id = block.Id;
            byte[] known = nextStageKnown;
            if ((uint)id >= (uint)known.Length) return NextCropStage(block);
            if (known[id] == 0)
            {
                nextStageById[id] = NextCropStage(block);
                known[id] = 1;
            }
            return nextStageById[id];
        }

        bool IsRipeCropCached(Block block)
        {
            if (block == null) return false;
            int id = block.Id;
            byte[] cache = ripeById;
            if ((uint)id >= (uint)cache.Length) return IsRipeCrop(block);
            if (cache[id] == 0) cache[id] = IsRipeCrop(block) ? (byte)1 : (byte)2;
            return cache[id] == 1;
        }

        bool IsStillWaterCached(Block fluid)
        {
            if (fluid == null) return false;
            int id = fluid.Id;
            byte[] cache = stillWaterById;
            if ((uint)id >= (uint)cache.Length) return IsStillWater(fluid);
            if (cache[id] == 0) cache[id] = IsStillWater(fluid) ? (byte)1 : (byte)2;
            return cache[id] == 1;
        }

        static bool IsStillWater(Block fluid) => fluid?.Code != null && fluid.Code.Path.StartsWith("water-still", StringComparison.Ordinal);

        public Block NextCropStage(Block block)
        {
            if (block?.Code == null || !block.Code.Path.StartsWith("crop-", StringComparison.Ordinal)) return null;
            string path = block.Code.Path;
            int dash = path.LastIndexOf('-');
            if (dash < 0 || !int.TryParse(path.Substring(dash + 1), out int stage)) return null;
            Block next = sapi.World.GetBlock(new AssetLocation(block.Code.Domain, path.Substring(0, dash + 1) + (stage + 1)));
            return next == null || next.Id == 0 ? null : next;
        }

        public static bool IsRipeCrop(Block block)
        {
            if (block?.CropProps == null || block.Code == null) return false;
            string path = block.Code.Path;
            int dash = path.LastIndexOf('-');
            return dash >= 0 && int.TryParse(path.Substring(dash + 1), out int stage) && stage >= block.CropProps.GrowthStages;
        }

        /// <summary>ProjectE's Harvest Goddess Band also harvests fully grown crops around you.</summary>
        public int Harvest(BlockPos center, int radius, IServerPlayer byPlayer)
        {
            IBlockAccessor ba = sapi.World.BlockAccessor;
            int harvested = 0;
            ReadyBlockTables();
            BlockPos scan = center.Copy();
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dz = -radius; dz <= radius; dz++)
                {
                    for (int dy = -2; dy <= 2; dy++)
                    {
                        scan.Set(center.X + dx, center.Y + dy, center.Z + dz);
                        if (!IsRipeCropCached(ba.GetBlock(scan))) continue;
                        BlockPos pos = scan.Copy();
                        if (!MayChange(byPlayer, pos, center)) continue;
                        ba.BreakBlock(pos, byPlayer);
                        harvested++;
                    }
                }
            }
            return harvested;
        }

        /// <summary>
        /// Harvest Goddess Band right-click: plants the seeds the player carries on empty farmland within
        /// <paramref name="radius"/> blocks of the clicked farmland. Returns how many were planted (0 = not farmland).
        /// </summary>
        public int PlantSeeds(IServerPlayer player, BlockSelection sel, int radius)
        {
            IBlockAccessor ba = sapi.World.BlockAccessor;
            if (!(ba.GetBlockEntity(sel.Position) is BlockEntityFarmland)) return 0;
            var seeds = new List<(ItemSlot slot, Block crop)>();
            foreach (ItemSlot slot in EmcWallet.CarriedSlots(player))
            {
                ItemStack stack = slot.Itemstack;
                if (stack?.Class != EnumItemClass.Item || !stack.Collectible.Code.Path.StartsWith("seeds-", StringComparison.Ordinal)) continue;
                Block crop = sapi.World.GetBlock(stack.Collectible.CodeWithPath("crop-" + stack.Collectible.LastCodePart() + "-1"));
                if (crop?.CropProps != null) seeds.Add((slot, crop));
            }
            if (seeds.Count == 0) return 0;

            int planted = 0;
            for (int dx = -radius; dx <= radius && seeds.Count > 0; dx++)
            {
                for (int dz = -radius; dz <= radius && seeds.Count > 0; dz++)
                {
                    BlockPos pos = sel.Position.AddCopy(dx, 0, dz);
                    if (!(ba.GetBlockEntity(pos) is BlockEntityFarmland farmland) || !farmland.CanPlant()) continue;
                    if (!sapi.World.Claims.TryAccess(player, pos.UpCopy(), EnumBlockAccessFlags.BuildOrBreak)) continue;
                    var (slot, crop) = seeds[0];
                    if (!farmland.TryPlant(crop, slot, player.Entity, new BlockSelection { Position = pos, Face = BlockFacing.UP, HitPosition = new Vec3d(0.5, 1, 0.5) })) continue;
                    slot.TakeOut(1);
                    slot.MarkDirty();
                    planted++;
                    if (slot.Empty) seeds.RemoveAt(0);
                }
            }
            if (planted > 0) sapi.World.PlaySoundAt(new AssetLocation("game:sounds/block/plant"), sel.Position.X + 0.5, sel.Position.Y + 1, sel.Position.Z + 0.5, null, true, 12, 0.8f);
            return planted;
        }

        /// <summary>Sets nearby hostile creatures on fire. <paramref name="payer"/> null = free (pedestal, Ring of Arcana).</summary>
        public int Burn(Vec3d center, float radius, Entity source, IServerPlayer payer, double costEach, float damage = 3f)
        {
            int hit = 0;
            foreach (Entity e in sapi.World.GetEntitiesAround(center, radius, radius / 2, hostileMatch))
            {
                if (payer != null && !EmcWallet.TryPay(payer, costEach)) break;
                e.ReceiveDamage(new DamageSource
                {
                    Source = source != null ? EnumDamageSource.Player : EnumDamageSource.Block,
                    SourceEntity = source,
                    CauseEntity = source,
                    Type = EnumDamageType.Fire
                }, damage);
                e.Ignite();
                hit++;
            }
            return hit;
        }

        /// <summary>Turns still water around and below <paramref name="center"/> into ice.</summary>
        public int Freeze(BlockPos center, int radius, IServerPlayer byPlayer)
        {
            IBlockAccessor ba = sapi.World.BlockAccessor;
            Block ice = iceBlock ??= sapi.World.GetBlock(new AssetLocation("game:lakeice"));
            if (ice == null || ice.Id == 0) return 0;
            int frozen = 0;
            ReadyBlockTables();
            BlockPos scan = center.Copy();
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dz = -radius; dz <= radius; dz++)
                {
                    if (dx * dx + dz * dz > radius * radius) continue;
                    for (int dy = -2; dy <= 0; dy++)
                    {
                        scan.Set(center.X + dx, center.Y + dy, center.Z + dz);
                        if (!IsStillWaterCached(ba.GetBlock(scan, BlockLayersAccess.Fluid))) continue;
                        if (ba.GetBlock(scan, BlockLayersAccess.Solid)?.Id > 0) continue;
                        BlockPos pos = scan.Copy();
                        if (!MayChange(byPlayer, pos, center)) continue;
                        if (!ice.ForFluidsLayer) ba.SetBlock(0, pos, BlockLayersAccess.Fluid);
                        ba.SetBlock(ice.BlockId, pos);
                        frozen++;
                    }
                }
            }
            return frozen;
        }

        /// <summary>Puts out burning creatures around <paramref name="center"/> (Zero Ring on a pedestal).</summary>
        public void Extinguish(Vec3d center, float radius)
        {
            foreach (Entity e in sapi.World.GetEntitiesAround(center, radius, radius, x => x.IsOnFire))
            {
                e.IsOnFire = false;
            }
        }

        /// <summary>Damps the movement of hostile creatures around <paramref name="center"/> (watch in slow mode).</summary>
        public void Slow(Vec3d center, float radius)
        {
            foreach (Entity e in sapi.World.GetEntitiesAround(center, radius, radius / 2, hostileMatch))
            {
                e.Pos.Motion.Mul(0.4, 1, 0.4);
            }
        }

        /// <summary>Swiftwolf's shield, ten times a second, so creatures can't walk in between pushes.</summary>
        void ShieldTick(float dt)
        {
            if (shielded.Count == 0) return;
            foreach (var kv in shielded.ToList())
            {
                Entity owner = kv.Value;
                if (owner == null || !owner.Alive) { shielded.Remove(kv.Key); continue; }
                try
                {
                    Repel(owner.Pos.XYZ, ShieldRadius);
                    RepelProjectiles(owner, ShieldRadius);
                }
                catch (Exception e) { sapi.Logger.Warning("Vintage-E shield for {0}: {1}", kv.Key, e.Message); }
            }
        }

        /// <summary>
        /// Pushes hostile creatures away from <paramref name="center"/> (interdiction torch, Swiftwolf's shield): the nearer
        /// they are, the harder, and anything heading inwards has that cancelled, so they can't walk up to you between pushes.
        /// </summary>
        public void Repel(Vec3d center, float radius)
        {
            foreach (Entity e in sapi.World.GetEntitiesAround(center, radius, radius, hostileMatch)) Push(e, center, radius);
        }

        static void Push(Entity e, Vec3d center, float radius)
        {
            Vec3d dir = e.Pos.XYZ.SubCopy(center);
            dir.Y = 0;
            double dist = Math.Max(0.2, dir.Length());
            dir.Mul(1 / dist);
            double push = 0.15 + 0.45 * (1 - Math.Min(1, dist / radius));
            double inward = e.Pos.Motion.X * dir.X + e.Pos.Motion.Z * dir.Z; // < 0: coming closer
            double keep = inward < 0 ? -inward : 0;
            e.Pos.Motion.Add(dir.X * (push + keep), e.OnGround ? 0.05 : 0, dir.Z * (push + keep));
        }

        /// <summary>
        /// The Interdiction Torch's two pushes (hostile creatures away, other people's projectiles turned) from one
        /// search of the area: it made two, four times a second, each going through every creature in the chunks around.
        /// </summary>
        public void RepelAll(Vec3d center, float radius)
        {
            foreach (Entity e in sapi.World.GetEntitiesAround(center, radius, radius, repelMatch))
            {
                if (IsHostile(e)) Push(e, center, radius);
                if (e is IProjectile) Turn(e, center, null);
            }
        }

        /// <summary>Swiftwolf's shield: turns arrows and other projectiles that someone else fired away from <paramref name="owner"/>.</summary>
        public void RepelProjectiles(Entity owner, float radius) => RepelProjectiles(owner.Pos.XYZ.Add(0, 1, 0), radius, owner);

        /// <summary>Turns projectiles within <paramref name="radius"/> of <paramref name="center"/> away from it; <paramref name="owner"/>'s own fly on (null: a player's are left alone - the interdiction torch).</summary>
        public void RepelProjectiles(Vec3d center, float radius, Entity owner)
        {
            foreach (Entity e in sapi.World.GetEntitiesAround(center, radius, radius, x => x is IProjectile)) Turn(e, center, owner);
        }

        static void Turn(Entity e, Vec3d center, Entity owner)
        {
            Entity by = ((IProjectile)e).FiredBy;
            if (owner != null ? by?.EntityId == owner.EntityId : by is EntityPlayer) return;
            Vec3d away = e.Pos.XYZ.SubCopy(center);
            double dist = away.Length();
            double speed = Math.Max(0.2, e.Pos.Motion.Length());
            if (dist < 0.01) return;
            away.Mul(speed / dist);
            e.Pos.Motion.Set(away.X, away.Y, away.Z);
        }

        /// <summary>EMC per point of saturation: plain feeding, and the nutrition mode (which also fills the food groups).</summary>
        public const double FeedCost = 0.5, NutritionFeedCost = 1;

        void Feed(IServerPlayer player, bool nutrition)
        {
            // Hunger, and with a thirst mod thirst (1.29.13): one sound for the two.
            bool fed = FeedHunger(player, nutrition), drank = Quench(player);
            if (fed || drank) PESounds.Play(sapi.World, PESounds.Heal, null, player.Entity, 8); // ProjectE's stones play it each time they feed or heal
        }

        bool FeedHunger(IServerPlayer player, bool nutrition)
        {
            ITreeAttribute hunger = player.Entity.WatchedAttributes.GetTreeAttribute("hunger");
            if (hunger == null) return false;
            float cur = hunger.GetFloat("currentsaturation"), max = hunger.GetFloat("maxsaturation");
            if (max <= 0 || cur > max - 100) return false;
            float add = Math.Min(200, max - cur);
            if (!EmcWallet.TryPay(player, Cost(add * (nutrition ? NutritionFeedCost : FeedCost)))) return false;
            GiveSaturation(player.Entity, add, nutrition);
            return true;
        }

        /// <summary>
        /// Thirst, the way hunger is fed (1.29.13): once the player is 100 below full, up to 200 points every time, for
        /// <see cref="Thirst.Cost"/> EMC each. Only with a thirst mod (Hydrate or Diedrate) and the setting on. It is
        /// paid for after it was given, and only what was given, so nothing is ever paid for a drink that didn't happen.
        /// </summary>
        bool Quench(IServerPlayer player) => QuenchFor(player.Entity, mod.Config, c => EmcWallet.Balance(player) >= (decimal)c, c => EmcWallet.TryPay(player, c));

        /// <summary>The same with the wallet handed in, so the server test can run it on a stand-in with no player.</summary>
        public static bool QuenchFor(Entity entity, VintageEConfig config, System.Func<double, bool> canPay, System.Func<double, bool> pay)
        {
            if (config == null || !config.StonesQuenchThirst) return false;
            // 100 below full and 200 at a time are for the thirst mod's usual full bar of 1,500, and scale with it:
            // a server that sets a full bar of 100 would otherwise never see a stone quench anything (1.29.16).
            if (!Thirst.TryRead(entity, out float cur, out float max)) return false;
            float scale = max / Thirst.UsualMax;
            if (cur > max - 100 * scale) return false;
            float add = Math.Min(200 * scale, max - cur);
            if (!canPay(add * Thirst.Cost * config.TrinketCostMultiplier)) return false;
            float got = Thirst.Give(entity, add);
            if (got <= 0) return false;
            pay(got * Thirst.Cost * config.TrinketCostMultiplier);
            return true;
        }

        static readonly (EnumFoodCategory cat, string level)[] FoodGroups =
        {
            (EnumFoodCategory.Fruit, "fruitLevel"), (EnumFoodCategory.Vegetable, "vegetableLevel"), (EnumFoodCategory.Grain, "grainLevel"),
            (EnumFoodCategory.Protein, "proteinLevel"), (EnumFoodCategory.Dairy, "dairyLevel")
        };

        /// <summary>
        /// Feeds <paramref name="amount"/> saturation. With <paramref name="nutrition"/> it's eaten as food through the
        /// game (so its hunger behaviour adds nutrition too), in small portions each going to the emptiest food group.
        /// </summary>
        public static void GiveSaturation(EntityAgent entity, float amount, bool nutrition)
        {
            if (amount <= 0) return;
            if (!nutrition)
            {
                ITreeAttribute hunger = entity.WatchedAttributes.GetTreeAttribute("hunger");
                if (hunger == null) return;
                float cur = hunger.GetFloat("currentsaturation"), max = hunger.GetFloat("maxsaturation");
                hunger.SetFloat("currentsaturation", Math.Min(max, cur + amount));
                entity.WatchedAttributes.MarkPathDirty("hunger");
                return;
            }
            const float portion = 25;
            for (float left = amount; left > 0.01f; left -= portion)
            {
                ITreeAttribute hunger = entity.WatchedAttributes.GetTreeAttribute("hunger");
                var group = FoodGroups.OrderBy(g => hunger?.GetFloat(g.level) ?? 0).First();
                entity.ReceiveSaturation(Math.Min(portion, left), group.cat);
            }
        }

        void Heal(IServerPlayer player)
        {
            ITreeAttribute health = player.Entity.WatchedAttributes.GetTreeAttribute("health");
            if (health == null) return;
            float cur = health.GetFloat("currenthealth"), max = health.GetFloat("maxhealth");
            if (max <= 0 || cur >= max) return;
            if (!EmcWallet.TryPay(player, Cost(64))) return;
            player.Entity.ReceiveDamage(new DamageSource { Source = EnumDamageSource.Internal, Type = EnumDamageType.Heal }, 1f);
            PESounds.Play(sapi.World, PESounds.Heal, null, player.Entity, 8);
        }

        void Repair(IServerPlayer player)
        {
            foreach (ItemSlot slot in EmcWallet.CarriedSlots(player)) RepairOnce(slot, mod.Config);
        }

        /// <summary>
        /// One second of the Repair Talisman on one item: +1 durability for tools, weapons and armour, and - if the
        /// server allows it - clothing condition back up by the configured percent per minute, between the configured
        /// minimum and maximum condition. Called once a second for carried items and by pedestals.
        /// </summary>
        public static void RepairOnce(ItemSlot slot, VintageEConfig config)
        {
            ItemStack stack = slot?.Itemstack;
            if (stack == null) return;
            CollectibleObject c = stack.Collectible;
            bool changed = false;
            int max = c.GetMaxDurability(stack);
            if (max > 0)
            {
                int remaining = c.GetRemainingDurability(stack);
                if (remaining > 0 && remaining < max)
                {
                    c.SetDurability(stack, remaining + 1);
                    changed = true;
                }
            }
            if (config != null && config.RepairTalismanRepairsClothing && config.RepairTalismanClothingPercentPerMinute > 0 && stack.Attributes.HasAttribute("condition"))
            {
                float condition = stack.Attributes.GetFloat("condition", 1);
                float low = (float)(config.RepairTalismanClothingMinCondition / 100), high = (float)(config.RepairTalismanClothingMaxCondition / 100);
                if (condition >= low && condition < high)
                {
                    float step = (float)(config.RepairTalismanClothingPercentPerMinute / 100 / 60);
                    stack.Attributes.SetFloat("condition", Math.Min(high, condition + step));
                    changed = true;
                }
            }
            if (changed) slot.MarkDirty();
        }

        /// <summary>
        /// Gem of Eternal Density / Void Ring: burns cheap junk you carry (anything worth 8 EMC or less — stone,
        /// soil, sand, gravel, sticks...) and turns it into the selected target (iron, gold, diamond, dark or red matter).
        /// </summary>
        void Condense(IServerPlayer player, ItemSlot gemSlot)
        {
            int mode = GameMath.Clamp(ItemEmcTrinket.GetMode(gemSlot.Itemstack), 0, ItemEmcTrinket.DensityTargets.Length - 1);
            CollectibleObject target = ItemEmcTrinket.Resolve(sapi.World, ItemEmcTrinket.DensityTargets[mode]);
            double targetValue = target == null || mod.Emc.IsNoTransmute(target) ? 0 : mod.Emc.GetValue(target);
            if (targetValue <= 0) return;
            double maxInput = gemSlot.Itemstack.Collectible.Attributes?["maxInputValue"].AsDouble(8) ?? 8;

            decimal stored = StoredEmc.Get(gemSlot.Itemstack), each = EmcAmount.From(targetValue);
            if (each <= 0) return; // a value too small to count: nothing is made for nothing
            var inv = player.InventoryManager;
            foreach (string name in new[] { GlobalConstants.hotBarInvClassName, GlobalConstants.backpackInvClassName })
            {
                IInventory own = inv.GetOwnInventory(name);
                if (own == null) continue;
                foreach (ItemSlot slot in own)
                {
                    ItemStack stack = slot?.Itemstack;
                    if (stack == null || slot == gemSlot || slot is ItemSlotBackpack) continue;
                    CollectibleObject c = stack.Collectible;
                    if (c == target || c is ItemEmcTrinket || c is IEmcStorageItem || c.GetMaxDurability(stack) > 0) continue;
                    if (StackContents.HasNestedStacks(stack)) continue;
                    if (!GemFilter.Passes(gemSlot.Itemstack, c, sapi.World)) continue;
                    double value = mod.Emc.IsNoTransmute(c) ? 0 : mod.Emc.GetValue(stack);
                    if (value <= 0 || value > maxInput) continue;
                    stored = EmcAmount.Add(stored, EmcAmount.From(value * stack.StackSize));
                    slot.Itemstack = null;
                    slot.MarkDirty();
                }
            }

            int made = 0;
            while (stored >= each && made < 64)
            {
                stored -= each;
                var stack = new ItemStack(target);
                if (!inv.TryGiveItemstack(stack, true)) sapi.World.SpawnItemEntity(stack, player.Entity.Pos.XYZ);
                made++;
            }
            StoredEmc.Set(gemSlot.Itemstack, stored);
            gemSlot.MarkDirty();
        }

        /// <summary>
        /// Zero Ring: lays snow on bare ground around <paramref name="center"/> (ProjectE's ring does too), a few random
        /// spots at a time so it drifts in rather than blankets everything at once.
        /// </summary>
        public int LaySnow(BlockPos center, int radius, int attempts, IServerPlayer byPlayer)
        {
            IBlockAccessor ba = sapi.World.BlockAccessor;
            Block snow = snowBlock ??= sapi.World.GetBlock(new AssetLocation("game:snowlayer-1"));
            if (snow == null || snow.Id == 0) return 0;
            int laid = 0;
            BlockPos scan = center.Copy();
            for (int i = 0; i < attempts; i++)
            {
                int x = center.X + rand.Next(-radius, radius + 1), y = center.Y + rand.Next(-1, 2), z = center.Z + rand.Next(-radius, radius + 1);
                scan.Set(x, y, z);
                if (ba.GetBlock(scan).Id != 0 || ba.GetBlock(scan, BlockLayersAccess.Fluid).Id != 0) continue;
                Block below = ba.GetBlock(scan.Set(x, y - 1, z));
                if (below == null || below.Id == 0 || !below.SideSolid[BlockFacing.UP.Index]) continue;
                BlockPos pos = scan.Set(x, y, z).Copy();
                if (!MayChange(byPlayer, pos, center)) continue;
                ba.SetBlock(snow.BlockId, pos);
                laid++;
            }
            return laid;
        }

        /// <summary>Zero Ring sneak + right-click: freezes water within 8 blocks and lays snow within 6, for <see cref="FreezeBurstCost"/>.</summary>
        public void FreezeBurst(IServerPlayer player, bool free)
        {
            if (!free && !Pay(player, FreezeBurstCost)) return;
            BlockPos at = player.Entity.Pos.AsBlockPos;
            Freeze(at, 8, player);
            LaySnow(at, 6, 60, player);
            Extinguish(player.Entity.Pos.XYZ, 8);
            PESounds.Play(sapi.World, PESounds.WaterMagic, "game:sounds/effect/extinguish", player.Entity, 16, 0.8f);
        }

        /// <summary>Harvest Goddess Band sneak + right-click: harvests every ripe crop within 8 blocks and grows the rest a stage, 4 EMC a stage.</summary>
        public void HarvestBurst(IServerPlayer player, bool free)
        {
            BlockPos at = player.Entity.Pos.AsBlockPos;
            int harvested = Harvest(at, 8, player);
            int grown = Grow(at, 8, 64, free ? null : player, free ? 0 : Cost(4));
            if (harvested + grown > 0) sapi.World.PlaySoundAt(new AssetLocation("game:sounds/block/plant"), player.Entity, null, true, 16, 0.8f);
        }

        /// <summary>
        /// Mind Stone: keeps the player's body temperature from dropping below normal, for <see cref="TemperCostPerSecond"/>
        /// while it has to. Normal is the game's own figure for the player (37 °C unless a mod changes it).
        /// </summary>
        void Temper(IServerPlayer player)
        {
            ITreeAttribute temp = player.Entity.WatchedAttributes.GetTreeAttribute("bodyTemp");
            if (temp == null) return;
            float normal = player.Entity.GetBehavior<EntityBehaviorBodyTemperature>()?.NormalBodyTemperature ?? 37f;
            float? to = TemperTo(temp.GetFloat("bodytemp", normal), normal);
            if (to == null) return;
            if (!EmcWallet.TryPay(player, Cost(TemperCostPerSecond * Interval))) return;
            temp.SetFloat("bodytemp", to.Value);
            player.Entity.WatchedAttributes.MarkPathDirty("bodyTemp");
        }

        /// <summary>
        /// What the Mind Stone makes of a body temperature, or null to leave it alone. It only ever warms: in the game a
        /// body warmer than normal (by a fire, in the sun, just after waking: up to 45 °C) does no harm, it is what
        /// keeps the cold off for a while afterwards. Until 1.25.2 the stone pulled that back down to 37 °C and charged
        /// EMC for it, every second for as long as the player stayed warm.
        /// </summary>
        public static float? TemperTo(float current, float normal) => current < normal - 0.05f ? normal : (float?)null;

        /// <summary>
        /// Swiftwolf's Rending Gale fire-projectile key: a lightning strike where the player looks (up to 64 blocks),
        /// through the game's weather system; without it, the creatures there are shocked directly. In a thunderstorm
        /// three more bolts fall around it, and aimed at the sky while it rains it brings a thunderstorm (ProjectE's
        /// shot does both).
        /// </summary>
        public bool Lightning(IServerPlayer player, bool free)
        {
            EntityPlayer e = player.Entity;
            long now = sapi.World.ElapsedMilliseconds;
            if (lastLightningMs.TryGetValue(player.PlayerUID, out long last) && now - last < 1000) return false; // once a second
            Vec3d eye = e.Pos.XYZ.Add(0, e.LocalEyePos.Y, 0);
            BlockSelection blockSel = null;
            EntitySelection entitySel = null;
            sapi.World.RayTraceForSelection(eye, e.Pos.Pitch, e.Pos.Yaw, 64, ref blockSel, ref entitySel, null, x => x != e);
            Vec3d target = entitySel?.Entity?.Pos.XYZ ?? (blockSel != null ? blockSel.Position.ToVec3d().Add(0.5, 1, 0.5) : null);
            if (target == null)
            {
                // Nothing in reach: aimed up into the rain, it calls a thunderstorm.
                Vec3d look = eye.AheadCopy(1, e.Pos.Pitch, e.Pos.Yaw).Sub(eye);
                if (look.Y < 0.5 || !WeatherControl.IsRaining(sapi, eye)) return false;
                lastLightningMs[player.PlayerUID] = now;
                if (!WeatherControl.StartThunderstorm(sapi, eye)) return false;
                sapi.World.PlaySoundAt(new AssetLocation("game:sounds/weather/lightning-distant"), e, null, true, 64, 1f);
                return true;
            }
            if (!sapi.World.Claims.TryAccess(player, target.AsBlockPos, EnumBlockAccessFlags.Use)) return false;
            if (!free && !Pay(player, LightningCost)) return false;
            lastLightningMs[player.PlayerUID] = now;
            bool flashed = WeatherControl.Strike(sapi, target);
            if (!flashed)
            {
                foreach (Entity hit in sapi.World.GetEntitiesAround(target, 3, 3, x => x != e && x is EntityAgent && x.Alive))
                {
                    hit.ReceiveDamage(new DamageSource { Source = EnumDamageSource.Player, SourceEntity = e, CauseEntity = e, Type = EnumDamageType.Electricity }, 12f);
                    hit.Ignite();
                }
                sapi.World.PlaySoundAt(new AssetLocation("game:sounds/weather/lightning-near"), target.X, target.Y, target.Z, null, true, 48, 1f);
            }
            else if (WeatherControl.IsThundering(sapi, target))
            {
                // ProjectE: in a thunderstorm three more bolts fall close by.
                for (int i = 0; i < 3; i++) WeatherControl.Strike(sapi, target.AddCopy(Gauss(), Gauss(), Gauss()));
            }
            return true;
        }

        double Gauss()
        {
            double u1 = 1 - rand.NextDouble(), u2 = rand.NextDouble();
            return Math.Sqrt(-2 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2);
        }

        // ------------------------------------------------------------------ Ring of Arcana fire wall

        readonly Dictionary<string, long> lastFireWallMs = new Dictionary<string, long>();

        /// <summary>
        /// The Ring of Arcana's extra-function key with Ignition on (ProjectE's "giant fire row"): across where the player
        /// faces, 30 blocks to each side, 5 up and down and 3 deep, every creature but players and pets is set alight
        /// (3 fire damage) and burnable blocks open to the air catch fire (at most 300). At most once a second.
        /// Returns what it set alight (at least 1 when it ran).
        /// </summary>
        public int FireWall(IServerPlayer player)
        {
            long now = sapi.World.ElapsedMilliseconds;
            if (lastFireWallMs.TryGetValue(player.PlayerUID, out long last) && now - last < 1000) return 0;
            lastFireWallMs[player.PlayerUID] = now;
            EntityPlayer e = player.Entity;
            Vec3d eye = e.Pos.XYZ.Add(0, e.LocalEyePos.Y, 0);
            Vec3d look = eye.AheadCopy(1, e.Pos.Pitch, e.Pos.Yaw).Sub(eye);
            bool alongZ = Math.Abs(look.Z) >= Math.Abs(look.X); // facing north or south: the wall runs east-west
            return FireWallAt(e.Pos.XYZ, alongZ, e, player);
        }

        /// <summary>The fire wall itself, around <paramref name="center"/> (the self-test calls it without a player).</summary>
        public int FireWallAt(Vec3d center, bool alongZ, Entity by, IServerPlayer player)
        {
            int hx = alongZ ? 30 : 3, hz = alongZ ? 3 : 30, hy = 5;
            BlockPos c = center.AsBlockPos;
            int lit = 0;
            foreach (Entity target in sapi.World.GetEntitiesAround(center, Math.Max(hx, hz) + 1, hy + 2, x => x != by && x is EntityAgent && !(x is EntityPlayer) && x.Alive && !IsPet(x)))
            {
                if (Math.Abs(target.Pos.X - center.X) > hx + 0.5 || Math.Abs(target.Pos.Z - center.Z) > hz + 0.5) continue;
                target.ReceiveDamage(new DamageSource { Source = by != null ? EnumDamageSource.Player : EnumDamageSource.Block, SourceEntity = by, CauseEntity = by, Type = EnumDamageType.Fire }, 3f);
                target.Ignite();
                lit++;
            }

            IBlockAccessor ba = sapi.World.BlockAccessor;
            var pos = new BlockPos(c.dimension);
            var above = new BlockPos(c.dimension);
            int blocks = 0;
            for (int x = c.X - hx; x <= c.X + hx && blocks < 300; x++)
                for (int z = c.Z - hz; z <= c.Z + hz && blocks < 300; z++)
                    for (int y = c.Y - hy; y <= c.Y + hy && blocks < 300; y++)
                    {
                        pos.Set(x, y, z);
                        Block b = ba.GetBlock(pos);
                        if (b == null || b.Id == 0 || !(b.CombustibleProps?.BurnDuration > 0)) continue;
                        above.Set(x, y + 1, z);
                        if (ba.GetBlock(above).Id != 0) continue; // only what is open to the air above
                        var sel = new BlockSelection { Position = pos.Copy(), Face = BlockFacing.UP, HitPosition = new Vec3d(0.5, 1, 0.5) };
                        if (FireUtil.TryLight(sapi.World, sel, by as EntityAgent, player?.PlayerUID, p => MayChange(player, p))) { blocks++; lit++; }
                    }
            PESounds.Play(sapi.World, PESounds.Power, "game:sounds/effect/swoosh", center.X, center.Y, center.Z, 24, 1f);
            return Math.Max(lit, 1);
        }

        // ------------------------------------------------------------------ every 0.1 s: gem leggings, smite

        readonly Dictionary<string, double> lastY = new Dictionary<string, double>();
        readonly Dictionary<string, float> smiteAcc = new Dictionary<string, float>();

        /// <summary>
        /// Ten times a second for every player: the gem leggings' push and landing hits while sneaking, and an
        /// Archangel's Smite that is switched on firing (ProjectE fires one every tick; here five a second).
        /// </summary>
        void FastTick(float dt)
        {
            foreach (IPlayer p in sapi.World.AllOnlinePlayers)
            {
                if (!(p is IServerPlayer player) || player.ConnectionState != EnumClientState.Playing || player.Entity == null || !player.Entity.Alive) continue;
                try
                {
                    EntityPlayer e = player.Entity;
                    double y = e.Pos.Y;
                    double vy = lastY.TryGetValue(player.PlayerUID, out double ly) && dt > 0 ? (y - ly) / dt : 0; // blocks a second
                    lastY[player.PlayerUID] = y;
                    if (e.Controls.Sneak && GemArmor.Worn(player, "legs") != null) GemArmor.LegsTick(this, player, vy);
                    SmiteTick(player, dt);
                }
                catch (Exception ex) { sapi.Logger.Warning("Vintage-E fast tick for {0}: {1}", player.PlayerName, ex.Message); }
            }
        }

        void SmiteTick(IServerPlayer player, float dt)
        {
            ItemSlot smite = null;
            foreach (ItemSlot slot in EmcWallet.CarriedSlots(player))
            {
                if (slot.Itemstack?.Collectible is ItemEmcGadget g && g.Kind == "archangelssmite" && ItemEmcTrinket.IsActive(slot.Itemstack)) { smite = slot; break; }
            }
            if (smite == null) { smiteAcc.Remove(player.PlayerUID); return; }
            smiteAcc.TryGetValue(player.PlayerUID, out float acc);
            acc += dt;
            if (acc < ItemEmcGadget.SmiteAutoSeconds) { smiteAcc[player.PlayerUID] = acc; return; }
            smiteAcc[player.PlayerUID] = 0;
            if (ItemEmcGadget.FireArrows(mod, player, 1, 0.03f, quiet: true) == 0)
            {
                // Out of EMC: it switches itself off, as Swiftwolf's ring does.
                smite.Itemstack.Attributes.SetBool(ItemEmcTrinket.ActiveKey, false);
                smite.MarkDirty();
                ItemEmcGadget.Tell(player, Lang.GetL(player.LanguageCode, "vintagee:smite-outofemc"));
            }
        }

        /// <summary>
        /// Pushes every creature (not players or pets) and projectiles others fired away from <paramref name="owner"/>
        /// (ProjectE's gem leggings while sneaking: 3.5 blocks).
        /// </summary>
        public void RepelCreatures(Entity owner, float radius)
        {
            Vec3d center = owner.Pos.XYZ;
            foreach (Entity e in sapi.World.GetEntitiesAround(center, radius, radius, x => x != owner && x.Alive && ((x is EntityAgent && !(x is EntityPlayer) && !IsPet(x)) || x is IProjectile)))
            {
                if (e is IProjectile) Turn(e, center.AddCopy(0, 1, 0), owner);
                else Push(e, center, radius);
            }
        }

        /// <summary>
        /// ProjectE's gem leggings: falling fast while sneaking, the creatures you come down on take 6 × the fall speed
        /// (in blocks a tick) as damage. Returns how many were hit.
        /// </summary>
        public int Stomp(Entity by, double fallBlocksPerSecond)
        {
            float damage = (float)(Math.Abs(fallBlocksPerSecond) / 20 * 6);
            if (damage <= 0 || by == null) return 0;
            int hit = 0;
            Vec3d below = by.Pos.XYZ.Add(0, fallBlocksPerSecond * 0.1, 0);
            foreach (Entity target in sapi.World.GetEntitiesAround(below, 2.5f, 3f, x => x != by && x is EntityAgent && x.Alive && !(x is EntityPlayer)))
            {
                if (target.Pos.Y > by.Pos.Y + 0.5) continue;
                target.ReceiveDamage(new DamageSource { Source = by is EntityPlayer ? EnumDamageSource.Player : EnumDamageSource.Entity, SourceEntity = by, CauseEntity = by, Type = EnumDamageType.BluntAttack }, damage);
                hit++;
            }
            return hit;
        }

        // ------------------------------------------------------------------ shears

        /// <summary>
        /// Matter shears right-clicked in the air: every creature in <see cref="VintageEConfig.ShearableCreatures"/>
        /// within 2^(2 + charge) blocks gives its listed drop, doubled as ProjectE doubles it, once per
        /// <see cref="VintageEConfig.ShearRegrowHours"/> in-game hours each. Creatures a mod made shearable (a behaviour
        /// with "shear" in its name, as ShearLib's) and that aren't listed are sheared through that mod (see ShearTheModsWay). Returns how many were sheared (-1: nothing around can be).
        /// </summary>
        public int Shear(IServerPlayer player, int charge)
        {
            var list = mod.Config.ShearableCreatures;
            EntityPlayer e = player.Entity;
            ItemSlot shears = player.InventoryManager?.ActiveHotbarSlot;
            float r = AreaTools.ShearRadius(charge);
            double hours = sapi.World.Calendar.TotalHours;
            int sheared = 0;
            bool any = false;
            foreach (Entity target in sapi.World.GetEntitiesAround(e.Pos.XYZ, r, r / 2, x => x is EntityAgent && !(x is EntityPlayer) && x.Alive))
            {
                string drop = ShearDropFor(target.Code);
                bool modShearable = drop == null && HasShearBehavior(target);
                if (string.IsNullOrWhiteSpace(drop) && !modShearable) continue;
                any = true;
                if (!sapi.World.Claims.TryAccess(player, target.Pos.AsBlockPos, EnumBlockAccessFlags.Use)) continue;
                if (modShearable)
                {
                    try { if (ShearTheModsWay(target, e, shears)) sheared++; }
                    catch (Exception ex) { sapi.Logger.Warning("Vintage-E: shearing {0}: {1}", target.Code, (ex.InnerException ?? ex).Message); }
                    continue;
                }
                double at = target.WatchedAttributes.GetDouble("vintageeShearedHours", double.NegativeInfinity);
                if (hours - at < mod.Config.ShearRegrowHours) continue;
                ItemStack stack = ParseDrop(drop);
                if (stack == null) continue;
                stack.StackSize *= 2;
                target.WatchedAttributes.SetDouble("vintageeShearedHours", hours);
                sapi.World.SpawnItemEntity(stack, target.Pos.XYZ.Add(0, 0.5, 0));
                sheared++;
            }
            if (sheared > 0) PESounds.Play(sapi.World, PESounds.Destruct, null, e, 16, 0.6f);
            return any || (list != null && list.Count > 0) ? sheared : -1;
        }

        /// <summary>
        /// Shears a creature through the mod that made it shearable: ShearLib's behaviour has TryShear(shearer, shears slot),
        /// which does what a player shearing it by hand gets; any other such behaviour gets the click a player would give.
        /// Returns whether it was sheared (as far as the mod says).
        /// </summary>
        static bool ShearTheModsWay(Entity target, EntityAgent by, ItemSlot shears)
        {
            foreach (EntityBehavior b in target.SidedProperties.Behaviors)
            {
                if (!IsShearBehavior(b)) continue;
                var tryShear = b.GetType().GetMethod("TryShear", new[] { typeof(EntityAgent), typeof(ItemSlot) });
                if (tryShear == null) continue;
                object result = tryShear.Invoke(b, new object[] { by, shears });
                return !(result is bool ok) || ok;
            }
            target.OnInteract(by, shears, target.Pos.XYZ.Add(0, target.SelectionBox.Y2 / 2, 0), EnumInteractMode.Interact);
            return true;
        }

        /// <summary>A creature some mod made shearable: one of its behaviours has "shear" in its name or code.</summary>
        public static bool HasShearBehavior(Entity e)
        {
            var behaviors = e?.SidedProperties?.Behaviors;
            if (behaviors == null) return false;
            foreach (var b in behaviors) if (IsShearBehavior(b)) return true;
            return false;
        }

        public static bool IsShearBehavior(EntityBehavior b)
        {
            if (b == null) return false;
            string code = null;
            try { code = b.PropertyName(); } catch { }
            return b.GetType().Name.IndexOf("shear", StringComparison.OrdinalIgnoreCase) >= 0 || code?.IndexOf("shear", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>The drop listed for this creature in ShearableCreatures (first matching pattern), or null.</summary>
        public string ShearDropFor(AssetLocation creature)
        {
            var list = mod.Config.ShearableCreatures;
            if (list == null || creature == null) return null;
            foreach (var kv in list)
            {
                try { if (WildcardUtil.Match(new AssetLocation(kv.Key), creature)) return kv.Value; }
                catch { }
            }
            return null;
        }

        /// <summary>"game:flaxfibers" or "game:flaxfibers*3".</summary>
        public ItemStack ParseDrop(string text)
        {
            string code = text.Trim();
            int count = 1;
            int star = code.IndexOf('*');
            if (star > 0)
            {
                if (!int.TryParse(code.Substring(star + 1).Trim(), out count)) count = 1;
                code = code.Substring(0, star).Trim();
            }
            var loc = new AssetLocation(code);
            CollectibleObject c = (CollectibleObject)sapi.World.GetItem(loc) ?? sapi.World.GetBlock(loc);
            if (c == null || c.Id == 0) return null;
            return new ItemStack(c, Math.Max(1, count));
        }

        /// <summary>
        /// Dark Matter Sword / Red Matter Katar right-click: hits every hostile creature (or, in "all" mode, every creature
        /// but players and the tamed) within <see cref="SlayRadius"/>, for <see cref="SlayCostEach"/> each.
        /// </summary>
        public int Slay(IServerPlayer player, float damage, bool all)
        {
            EntityPlayer e = player.Entity;
            int hit = 0;
            foreach (Entity target in sapi.World.GetEntitiesAround(e.Pos.XYZ, SlayRadius, SlayRadius / 2, x => all ? x is EntityAgent && !(x is EntityPlayer) && x.Alive && !IsPet(x) : IsHostile(x)))
            {
                if (!EmcWallet.TryPay(player, Cost(SlayCostEach))) break;
                target.ReceiveDamage(new DamageSource { Source = EnumDamageSource.Player, SourceEntity = e, CauseEntity = e, Type = EnumDamageType.SlashingAttack, KnockbackStrength = 1 }, damage);
                hit++;
            }
            if (hit > 0) PESounds.Play(sapi.World, PESounds.Power, "game:sounds/player/strike", e, 16, 0.8f);
            return hit;
        }

        /// <summary>Tamed or owned by someone: the game's domestication, and the owner marks pet mods use.</summary>
        public static bool IsPet(Entity e)
        {
            var attrs = e.WatchedAttributes;
            if (attrs == null) return false;
            if (attrs.GetString("ownerUid") != null || attrs.GetString("owner") != null) return true;
            ITreeAttribute dom = attrs.GetTreeAttribute("domesticationstatus");
            return dom != null && (dom.GetString("owner") != null || dom.GetBool("domesticated"));
        }

        /// <summary>Black Hole Band / Void Ring right-click: removes a water or lava source block. Returns false if there is none.</summary>
        public bool RemoveLiquidSource(IServerPlayer player, BlockPos pos)
        {
            IBlockAccessor ba = sapi.World.BlockAccessor;
            Block fluid = ba.GetBlock(pos, BlockLayersAccess.Fluid);
            if (fluid == null || !fluid.IsLiquid() || fluid.LiquidLevel < 7) return false;
            if (!sapi.World.Claims.TryAccess(player, pos, EnumBlockAccessFlags.BuildOrBreak)) return true;
            ba.SetBlock(0, pos, BlockLayersAccess.Fluid);
            ba.TriggerNeighbourBlockUpdate(pos);
            sapi.World.PlaySoundAt(new AssetLocation("game:sounds/effect/water-pour"), pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5, null, true, 12, 0.6f);
            return true;
        }

        /// <summary>Void Ring: teleports the player to the block they look at (or <paramref name="range"/>/2 ahead), at most twice a second.</summary>
        public void Teleport(IServerPlayer player, float range)
        {
            long now = sapi.World.ElapsedMilliseconds;
            if (lastTeleportMs.TryGetValue(player.PlayerUID, out long last) && now - last < 500) return;
            EntityPlayer e = player.Entity;
            Vec3d eye = e.Pos.XYZ.Add(0, e.LocalEyePos.Y, 0);
            BlockSelection blockSel = null;
            EntitySelection entitySel = null;
            sapi.World.RayTraceForSelection(eye, e.Pos.Pitch, e.Pos.Yaw, range, ref blockSel, ref entitySel);
            Vec3d target;
            if (blockSel != null)
            {
                BlockPos stand = blockSel.Position.AddCopy(blockSel.Face);
                target = new Vec3d(stand.X + 0.5, stand.Y, stand.Z + 0.5);
            }
            else
            {
                target = eye.AheadCopy(range / 2, e.Pos.Pitch, e.Pos.Yaw);
            }
            if (!sapi.World.Claims.TryAccess(player, target.AsBlockPos, EnumBlockAccessFlags.Use)) return;
            lastTeleportMs[player.PlayerUID] = now;
            e.TeleportToDouble(target.X, target.Y, target.Z);
            sapi.World.PlaySoundAt(new AssetLocation("game:sounds/effect/translocate-breakdimension"), e, null, true, 16, 0.6f);
        }

        /// <summary>Places a water or lava source block at <paramref name="pos"/> if nothing solid is in the way. Returns true if placed.</summary>
        public static bool PlaceLiquidAt(IWorldAccessor world, BlockPos pos, bool lava)
        {
            IBlockAccessor ba = world.BlockAccessor;
            Block solid = ba.GetBlock(pos, BlockLayersAccess.Solid);
            if (solid != null && solid.Id != 0 && solid.Replaceable < 6000) return false;
            Block liquid = world.GetBlock(new AssetLocation(lava ? "game:lava-still-7" : "game:water-still-7"));
            if (liquid == null || liquid.Id == 0) return false;
            if (solid != null && solid.Id != 0) ba.SetBlock(0, pos, BlockLayersAccess.Solid);
            ba.SetBlock(liquid.BlockId, pos);
            ba.TriggerNeighbourBlockUpdate(pos);
            // ProjectE: the Volcanite Amulet's lava plays its transmute sound, the Evertide Amulet's water its water magic.
            PESounds.Play(world, lava ? PESounds.Transmute : PESounds.WaterMagic, lava ? "game:sounds/effect/extinguish" : "game:sounds/environment/waterfall", pos, 12, 0.6f);
            return true;
        }

        /// <summary>Evertide (water, free) and Volcanite (lava, 32 EMC) amulets: places a source block where you click.</summary>
        public void PlaceLiquid(ItemEmcTrinket amulet, IServerPlayer player, BlockSelection blockSel)
        {
            bool lava = amulet.Kind == "volcaniteamulet";
            BlockPos pos = blockSel.Position.AddCopy(blockSel.Face);
            if (!sapi.World.Claims.TryAccess(player, pos, EnumBlockAccessFlags.BuildOrBreak)) return;
            Block solid = sapi.World.BlockAccessor.GetBlock(pos, BlockLayersAccess.Solid);
            if (solid != null && solid.Id != 0 && solid.Replaceable < 6000) return;
            if (lava && !Pay(player, ItemEmcTrinket.LavaCost)) return;
            PlaceLiquidAt(sapi.World, pos, lava);
        }
    }

    /// <summary>
    /// The Gem of Eternal Density's (and Void Ring's) filter: a row of items on the gem, either "eat everything cheap
    /// except these" (the default, with nothing listed: everything cheap) or "eat only these". Stored on the gem with
    /// the tablet magnet's keys, so the same slots and clicks serve both.
    /// </summary>
    public static class GemFilter
    {
        public const string OnlyKey = "vintageeGemOnly";

        public static bool Only(ItemStack gem) => gem?.Attributes?.GetBool(OnlyKey) == true;

        public static bool Passes(ItemStack gem, CollectibleObject c)
        {
            string key = PlayerEmc.KeyOf(c);
            bool listed = key != null && TabletMagnet.GetFilter(gem).Contains(key);
            return Only(gem) ? listed : !listed;
        }

        /// <summary>The same answer for the ticks that ask it of every carried or stored stack, from the filter's items found once.</summary>
        public static bool Passes(ItemStack gem, CollectibleObject c, IWorldAccessor world)
        {
            bool listed = c != null && Array.IndexOf(TabletMagnet.FilterItems(gem, world), c) >= 0;
            return Only(gem) ? listed : !listed;
        }

        /// <summary>The gem the player is using: the one in hand if it's a gem or Void Ring, otherwise the first carried.</summary>
        public static ItemSlot Find(IPlayer player)
        {
            ItemSlot hand = player?.InventoryManager?.ActiveHotbarSlot;
            if ((hand?.Itemstack?.Collectible as ItemEmcTrinket)?.UsesDensityModes == true) return hand;
            return EmcWallet.CarriedSlots(player).FirstOrDefault(s => (s.Itemstack?.Collectible as ItemEmcTrinket)?.UsesDensityModes == true);
        }

        /// <summary>Handles the filter window's clicks (server side).</summary>
        public static void OnRequest(IServerPlayer player, TransmuteRequestPacket req, Action<string, string[]> fail)
        {
            ItemSlot gemSlot = Find(player);
            if (gemSlot == null) { fail("nogem", Array.Empty<string>()); return; }
            ItemStack gem = gemSlot.Itemstack;
            if (req.Action == TransmuteAction.GemMode)
            {
                gem.Attributes.SetBool(OnlyKey, !Only(gem));
                gemSlot.MarkDirty();
                return;
            }
            int i = req.Mode;
            if (i < 0 || i >= TabletMagnet.FilterSlots) return;
            string[] keys = TabletMagnet.GetFilter(gem);
            ItemStack cursor = player.InventoryManager.MouseItemSlot?.Itemstack;
            string key = cursor != null ? PlayerEmc.KeyOf(cursor.Collectible) : null;
            if (key != null && keys.Contains(key)) return;
            keys[i] = key;
            (gem.Attributes as TreeAttribute)?.SetStringArray(TabletMagnet.FilterKey, keys.Select(k => k ?? "").ToArray());
            gemSlot.MarkDirty();
        }
    }
}
