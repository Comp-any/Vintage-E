using System;
using System.Collections.Generic;
using System.Linq;

namespace VintageE
{
    /// <summary>
    /// Server settings, stored in ModConfig/vintagee.json. Created with defaults on first launch.
    /// Base EMC values live in assets (config/vintagee-emc.json) so other mods can ship or patch them;
    /// the dictionaries here are for the server owner and always win over asset values.
    /// </summary>
    public class VintageEConfig
    {
        /// <summary>Extra base values. Keys are codes or wildcards ("game:rock-*", "block:game:log-*", "item:*:gear-*"). Applied after all asset files, so they override them.</summary>
        [System.ComponentModel.Description("Extra base values. Keys are codes or wildcards (\"game:rock-*\", \"block:game:log-*\", \"item:*:gear-*\"). Applied after all asset files, so they override them.")]
        public Dictionary<string, double> BaseValues = new Dictionary<string, double>();

        /// <summary>Hard overrides set by hand or with /emc set. Applied last; recipes never change them. A value of 0 removes the item's EMC entirely.</summary>
        [System.ComponentModel.Description("Hard overrides set by hand or with /emc set. Applied last; recipes never change them. A value of 0 removes the item's EMC entirely.")]
        public Dictionary<string, double> FixedValues = new Dictionary<string, double>();

        /// <summary>Codes/wildcards that never get an EMC value, on top of the asset blacklist. The /emc missing window's Blacklist button adds to this.</summary>
        [System.ComponentModel.Description("Codes/wildcards that never get an EMC value, on top of the asset blacklist. The /emc missing window's Blacklist button adds to this.")]
        public List<string> Blacklist = new List<string>();

        /// <summary>Exceptions to the built-in (asset) blacklist. The /emc blacklist window's "Remove from blacklist" button adds to this.</summary>
        [System.ComponentModel.Description("Exceptions to the built-in (asset) blacklist. The /emc blacklist window's \"Remove from blacklist\" button adds to this.")]
        public List<string> Allow = new List<string>();

        /// <summary>Ignore the default value file shipped with this mod (assets/vintagee/config/vintagee-emc.json). Other mods' files still load.</summary>
        [System.ComponentModel.Description("Ignore the default value file shipped with this mod (assets/vintagee/config/vintagee-emc.json). Other mods' files still load.")]
        public bool DisableBuiltInBaseValues = false;

        /// <summary>Compatibility value files to leave out, by file name ("primitivesurvival") or asset location. These files give other mods' raw materials last-resort values; /emc compat lists them and switches them here.</summary>
        [System.ComponentModel.Description("Compatibility value files to leave out, by file name (\"primitivesurvival\") or asset location. These files give other mods' raw materials last-resort values; /emc compat lists them and switches them here.")]
        public List<string> DisabledCompat = new List<string>();

        /// <summary>When an ore, raw food etc. has no value but what it smelts/grinds/crushes/dries into does, work the input value out backwards.</summary>
        [System.ComponentModel.Description("When an ore, raw food etc. has no value but what it smelts/grinds/crushes/dries into does, work the input value out backwards.")]
        public bool InferValuesFromProcessing = true;

        /// <summary>
        /// Also work values out backwards from crafting: if a recipe's result has a value and only one of its ingredients
        /// doesn't, that ingredient is worth what's left over (e.g. a loot-only part used in a recipe). Uses the highest
        /// such value so nothing already valued gets cheaper. Needs InferValuesFromProcessing.
        /// </summary>
        [System.ComponentModel.Description("Also work values out backwards from crafting: if a recipe's result has a value and only one of its ingredients doesn't, that ingredient is worth what's left over (e.g. a loot-only part used in a recipe). Uses the highest such value so nothing already valued gets cheaper. Needs InferValuesFromProcessing.")]
        public bool InferValuesFromCrafting = true;

        /// <summary>
        /// Let a cheaper recipe another mod adds lower a value Vintage-E sets itself (1.29.6): Vintage Engineering's
        /// temporal forge makes a temporal gear for less than its 4,096. The base game's own recipes never do, and values
        /// set in BaseValues/FixedValues, by an item's emcValue or by another mod's value file never change.
        /// </summary>
        [System.ComponentModel.Description("Let a cheaper recipe that another mod adds lower a value Vintage-E sets itself (a temporal gear made by Vintage Engineering's temporal forge, say). The base game's own recipes never do, and values you set here (BaseValues, FixedValues), an item's own emcValue or another mod's value file never change. Only recipes whose ingredients are valued from real recipes and base values count, not from guesses.")]
        public bool ModRecipesLowerBaseValues = true;

        /// <summary>
        /// For ModRecipesLowerBaseValues (1.29.7): the confidence (0-100) a guessed ingredient needs for its recipe to count.
        /// 80 lets hand-written ratio rules (85) and value or compatibility files' defaults (80) through, and keeps out
        /// trader prices (75), copies from other variants, estimates and values worked out backwards.
        /// </summary>
        [System.ComponentModel.Description("For ModRecipesLowerBaseValues: how sure (0-100) a guessed ingredient must be for its recipe to lower a base value. 80 (the default) counts hand-written ratio rules and value or compatibility files' defaults, and leaves out trader prices, copies from other variants, fuel and food estimates and values worked out backwards. 101 counts no guess at all.")]
        public int LowerBaseMinConfidence = 80;

        /// <summary>As a last resort, give anything still unvalued the value of its closest variant (e.g. the same ore in a different rock). Uses the highest sibling value, so it can't be exploited.</summary>
        [System.ComponentModel.Description("As a last resort, give anything still unvalued the value of its closest variant (e.g. the same ore in a different rock). Uses the highest sibling value, so it can't be exploited.")]
        public bool InferFromVariantSiblings = true;

        /// <summary>
        /// For things nothing else can value: fuels by how hot and long they burn (compared with charcoal and coal),
        /// food by how filling it is (compared with valued food of the same kind).
        /// </summary>
        [System.ComponentModel.Description("For things nothing else can value: fuels by how hot and long they burn (compared with charcoal and coal), food by how filling it is (compared with valued food of the same kind).")]
        public bool EstimateFuelAndFood = true;

        /// <summary>
        /// Blocks/items that hold things or are made of something stored on them (buckets, pots, bags, round shields,
        /// lanterns, chiseled blocks...): code or wildcard → "item" (item only: burns and is created as the plain item),
        /// "full" (item + contents: worth both, and you learn and create exactly that version) or "itemprice" (exactly that
        /// version, but it costs and burns for the item only - its contents are free). Overrides the built-in choice.
        /// Easiest to change with /emc contents.
        /// </summary>
        [System.ComponentModel.Description("Blocks/items that hold things or are made of something stored on them (buckets, pots, bags, round shields, lanterns, chiseled blocks...): code or wildcard → \"item\" (item only: burns and is created as the plain item), \"full\" (item + contents: worth both, and you learn and create exactly that version) or \"itemprice\" (exactly that version, but it costs and burns for the item only - its contents are free). Overrides the built-in choice. Easiest to change with /emc contents.")]
        public Dictionary<string, string> StackDataModes = new Dictionary<string, string>();

        /// <summary>How many exact versions (a filled bucket, a gold shield, a chiseled block...) one player can know.</summary>
        [System.ComponentModel.Description("How many exact versions (a filled bucket, a gold shield, a chiseled block...) one player can know.")]
        public int MaxExactKnowledge = 500;

        /// <summary>
        /// Value things nothing else can value (clothes, loot armour, decorations...) from what traders buy and sell them for.
        /// The worth of one rusty gear is measured on traded items that already have a value, so prices stay in line with everything else.
        /// </summary>
        [System.ComponentModel.Description("Value things nothing else can value (clothes, loot armour, decorations...) from what traders buy and sell them for. The worth of one rusty gear is measured on traded items that already have a value, so prices stay in line with everything else.")]
        public bool UseTraderPrices = true;

        /// <summary>
        /// Flat EMC value given to any creative-inventory block/item that still has no value after everything else (0 = off).
        /// Careful: anything valued this way can be created for that price, so a low number makes rare loot cheap.
        /// Check the server log or /emc missing first and prefer giving those items real values in BaseValues.
        /// </summary>
        [System.ComponentModel.Description("Flat EMC value given to any creative-inventory block/item that still has no value after everything else (0 = off). Careful: anything valued this way can be created for that price, so a low number makes rare loot cheap. Check the server log or /emc missing first and prefer giving those items real values in BaseValues.")]
        public double FallbackValue = 0;

        /// <summary>
        /// Save mapped values per world (ModData/vintagee/cache) and reuse them on the next start when the game version,
        /// mods, config, value files and all recipe/item data are unchanged. /emc recalc always remaps.
        /// </summary>
        [System.ComponentModel.Description("Save mapped values per world (ModData/vintagee/cache) and reuse them on the next start when the game version, mods, config, value files and all recipe/item data are unchanged. /emc recalc always remaps.")]
        public bool CacheEmcValues = true;

        /// <summary>
        /// Extra EMC added per in-game day an item takes to transform on its own, by transition type
        /// (dry, cure, ripen, harden, melt, convert). The time counted is fresh hours + transition hours.
        /// Example: tall grass that takes 1 day to become dry grass makes the dry grass worth 64 more. 0 or missing = no bonus.
        /// </summary>
        [System.ComponentModel.Description("Extra EMC added per in-game day an item takes to transform on its own, by transition type (dry, cure, ripen, harden, melt, convert). The time counted is fresh hours + transition hours. Example: tall grass that takes 1 day to become dry grass makes the dry grass worth 64 more. 0 or missing = no bonus.")]
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public Dictionary<string, double> TransitionEmcPerDay = new Dictionary<string, double> { ["dry"] = 64 };

        /// <summary>Upper bound on relaxation passes over the recipe graph. Values still falling after this are recipe loops and get dropped.</summary>
        [System.ComponentModel.Description("Upper bound on relaxation passes over the recipe graph. Values still falling after this are recipe loops and get dropped.")]
        public int MaxMappingPasses = 120;

        /// <summary>Scale a damaged tool's EMC by its remaining durability.</summary>
        [System.ComponentModel.Description("Scale a damaged tool's EMC by its remaining durability.")]
        public bool DurabilityScalesEmc = true;

        /// <summary>Write every mapped value to the log at startup (verbose).</summary>
        [System.ComponentModel.Description("Write every mapped value to the log at startup (verbose).")]
        public bool LogAllValues = false;

        /// <summary>
        /// Write ModData/vintagee/emc-values.csv (every value and what it was worked out from) after each mapping,
        /// like /emc dump does. Handy for modpack authors checking values.
        /// </summary>
        [System.ComponentModel.Description("Write ModData/vintagee/emc-values.csv (every value and what it was worked out from) after each mapping, like /emc dump does. Handy for modpack authors checking values.")]
        public bool DumpValuesOnStart = false;

        /// <summary>How close (in blocks) a player must stay to the transmutation table they opened.</summary>
        [System.ComponentModel.Description("How close (in blocks) a player must stay to the transmutation table they opened.")]
        public double TableUseRange = 8;

        /// <summary>Multiplies every collector's output and every condenser's speed. Per-tier base rates live in the block JSON attributes.</summary>
        [System.ComponentModel.Description("Multiplies every collector's output and every condenser's speed. Per-tier base rates live in the block JSON attributes.")]
        public double MachineSpeedMultiplier = 1.0;

        /// <summary>
        /// How dark/red matter, alchemical fuels, the philosopher's stone, covalence dust and the iron band are made:
        /// "Grid" (the crafting grid only, as in ProjectE), "Realistic" (only the game's own ways: heating in a firepit
        /// or forge, the quern, the barrel, the anvil; cheaper) or "Both". EMC values follow the cheapest route that's on.
        /// Takes effect after a restart.
        /// </summary>
        [System.ComponentModel.Description("How dark/red matter, alchemical fuels, the philosopher's stone, covalence dust and the iron band are made: \"Grid\" (the crafting grid only, as in ProjectE), \"Realistic\" (only the game's own ways: heating in a firepit or forge, the quern, the barrel, the anvil; cheaper) or \"Both\". EMC values follow the cheapest route that's on. Takes effect after a restart.")]
        public string CraftingMethods = CraftingRoutes.Both;

        /// <summary>
        /// Project Expansion's tiers (1.29.0): Energy Collectors and Anti-Matter Relays MK4 to MK16, magenta to fading
        /// matter and their blocks, the Final Star Shard, and the Magnum, Colossal and Gargantuan stars. Off: none of them
        /// exist on this server at all (no blocks, items, recipes or handbook pages); see <see cref="ExpansionTiers"/>.
        /// Takes effect after a restart.
        /// </summary>
        [System.ComponentModel.Description("Project Expansion's tiers: Energy Collectors and Anti-Matter Relays MK4 to MK16, magenta to fading matter and their blocks, the Final Star Shard, and the Magnum, Colossal and Gargantuan stars. Off: none of them exist on this server at all (no blocks, items, recipes or handbook pages). Takes effect after a restart. Decide before players make any: switching it off in a world that already has these blocks and items loses them.")]
        public bool Expansion = true;

        /// <summary>Multiplies what every Power Flower makes (1.29.2). Their base rates are 18 collectors and 30 relay bonuses of their tier, in the block JSON.</summary>
        [System.ComponentModel.Description("Multiplies what every Power Flower makes. Their base rates (18 collectors and 30 relay bonuses of their tier) are in the block JSON.")]
        public double PowerFlowerMultiplier = 1.0;

        /// <summary>Multiplies every EMC Link's limits a second (1.29.2): EMC taken in, items made and burned, litres made. Final links have none.</summary>
        [System.ComponentModel.Description("Multiplies every EMC Link's limits a second: EMC taken in, items made and burned, litres made. Final links have no limits.")]
        public double EmcLinkLimitMultiplier = 1.0;

        /// <summary>How many times more a Power Flower makes with a Compact Sun under it, and a collector with one on top (1.29.2, 10 as in Project Expansion).</summary>
        [System.ComponentModel.Description("How many times more a Power Flower makes with a Compact Sun under it. A collector with a Compact Sun on top works at full light, times this.")]
        public int CompactSunBonus = 10;

        /// <summary>Multiplies what the Alchemical Books charge a block of distance (1.29.3; Project Expansion's 1,000, 500, 100 and free).</summary>
        [System.ComponentModel.Description("Multiplies what the Alchemical Books charge a block of distance: Project Expansion's 1,000 EMC (Basic), 500 (Advanced), 100 (Master) and nothing (Arcane).")]
        public double AlchemicalBookCostMultiplier = 1.0;

        /// <summary>Whether the Alchemical Books work during a temporal storm (1.29.3; off by default).</summary>
        [System.ComponentModel.Description("Whether the Alchemical Books can teleport during a temporal storm. Off by default.")]
        public bool AlchemicalBookInStorms = false;

        /// <summary>Whether reading a Knowledge Sharing Book uses it up, as in Project Expansion (1.29.3; off by default: it can be passed on).</summary>
        [System.ComponentModel.Description("Whether reading a Knowledge Sharing Book uses it up, as in Project Expansion. Off by default: the book can be read by one player after another.")]
        public bool KnowledgeBookConsumed = false;

        /// <summary>Fraction of output a collector keeps at night or underground (0 = nothing without sun).</summary>
        [System.ComponentModel.Description("Fraction of output a collector keeps at night or underground (0 = nothing without sun).")]
        public double CollectorDarkFactor = 0.0;

        /// <summary>Allow sneak + right-click with an empty hand (or a Klein star) on a collector or relay to move its stored EMC into your personal EMC (or the star).</summary>
        [System.ComponentModel.Description("Allow sneak + right-click with an empty hand (or a Klein star) on a collector or relay to move its stored EMC into your personal EMC (or the star).")]
        public bool CollectorsChargePlayers = true;

        /// <summary>
        /// The fuels an Energy Collector upgrades (ProjectE's collector fuel slot), in any order: it climbs them by EMC
        /// value, paying the difference from its store, up to the fuel set as its lock (or the most valuable one).
        /// Codes that aren't in the game, or have no EMC value, are skipped.
        /// </summary>
        [System.ComponentModel.Description("The fuels an Energy Collector upgrades (ProjectE's collector fuel slot), in any order: it climbs them by EMC value, paying the difference from its store, up to the fuel set as its lock (or the most valuable one). Codes that aren't in the game, or have no EMC value, are skipped.")]
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public List<string> CollectorFuels = new List<string>
        {
            "game:charcoal", "game:ore-lignite", "game:ore-bituminouscoal", "game:ore-anthracite", "game:coke",
            "vintagee:alchemicalfuel-alchemicalcoal", "vintagee:alchemicalfuel-mobiusfuel", "vintagee:alchemicalfuel-aeternalisfuel",
            // Project Expansion's (1.29.4): only there with the Expansion setting on; the fuel slot skips what isn't.
            "vintagee:alchemicalfuel-magentafuel", "vintagee:alchemicalfuel-pinkfuel", "vintagee:alchemicalfuel-purplefuel",
            "vintagee:alchemicalfuel-violetfuel", "vintagee:alchemicalfuel-bluefuel", "vintagee:alchemicalfuel-cyanfuel",
            "vintagee:alchemicalfuel-greenfuel", "vintagee:alchemicalfuel-limefuel", "vintagee:alchemicalfuel-yellowfuel",
            "vintagee:alchemicalfuel-orangefuel", "vintagee:alchemicalfuel-whitefuel"
        };

        /// <summary>Project Expansion's fuels after aeternalis (1.29.4), in order: added to a saved CollectorFuels once.</summary>
        public static readonly string[] ExpansionFuels =
        {
            "vintagee:alchemicalfuel-magentafuel", "vintagee:alchemicalfuel-pinkfuel", "vintagee:alchemicalfuel-purplefuel",
            "vintagee:alchemicalfuel-violetfuel", "vintagee:alchemicalfuel-bluefuel", "vintagee:alchemicalfuel-cyanfuel",
            "vintagee:alchemicalfuel-greenfuel", "vintagee:alchemicalfuel-limefuel", "vintagee:alchemicalfuel-yellowfuel",
            "vintagee:alchemicalfuel-orangefuel", "vintagee:alchemicalfuel-whitefuel"
        };

        /// <summary>
        /// Which additions to CollectorFuels this settings file has had (1.29.4: 1 = Project Expansion's fuels). Not a
        /// setting: kept in the file so a list an admin trimmed afterwards isn't added to again.
        /// </summary>
        [Newtonsoft.Json.JsonProperty("CollectorFuelsVersion")]
        int collectorFuelsVersion;

        /// <summary>
        /// What matter shears get from creatures when right-clicked in the air (ProjectE shears every shearable creature
        /// around): creature code (wildcards allowed) = item code, optionally *count. Vintage Story's own creatures have
        /// nothing to shear, so this is empty until a mod adds woolly ones. ProjectE doubles what shearing gives; so does this.
        /// </summary>
        [System.ComponentModel.Description("What matter shears get from creatures when right-clicked in the air (ProjectE shears every shearable creature around): creature code (wildcards allowed) = item code, optionally *count. Vintage Story's own creatures have nothing to shear, so this is empty until a mod adds woolly ones. ProjectE doubles what shearing gives; so does this.")]
        public Dictionary<string, string> ShearableCreatures = new Dictionary<string, string>();

        /// <summary>In-game hours before a sheared creature can be sheared again.</summary>
        [System.ComponentModel.Description("In-game hours before a sheared creature can be sheared again.")]
        public double ShearRegrowHours = 24;

        /// <summary>Refuse to burn bags, pots and other containers that still hold something.</summary>
        [System.ComponentModel.Description("Refuse to burn bags, pots and other containers that still hold something.")]
        public bool ProtectContainersWithContents = true;

        /// <summary>
        /// With the mod Storage Tweaks installed: whether its "store nearby" button also fills Vintage-E's Alchemical
        /// Chest (1.29.9). That mod only uses containers on its own list, and the chest isn't on it. "Ask" (the
        /// default): an admin who joins is asked in chat and answers /emc yes or /emc no. "Yes": the chest is put on
        /// that mod's list (its AdditionalContainerWhitelist setting), again at every start if it is missing. "No":
        /// never, and nobody is asked. See <see cref="StorageTweaksLink"/>.
        /// </summary>
        [System.ComponentModel.Description("With the mod Storage Tweaks installed: whether its \"store nearby\" button also fills the Alchemical Chest. That mod only uses containers on its own list. Ask (the default): an admin who joins is asked in chat and answers /emc yes or /emc no. Yes: Vintage-E puts the chest on that mod's list (its AdditionalContainerWhitelist setting), again at every start if it is missing; it works at once, no restart. No: never, and nobody is asked. Changing Yes to No doesn't take the chest off that list again: remove it from ModConfig/storagetweaks-server.json.")]
        public string StorageTweaksContainers = StorageTweaksLink.Ask;

        /// <summary>
        /// Post a chat line with the mod version and how many EMC values were calculated / are missing,
        /// to each player when they join and to everyone after /emc recalc, set or clear.
        /// </summary>
        [System.ComponentModel.Description("Post a chat line with the mod version and how many EMC values were calculated / are missing, to each player when they join and to everyone after /emc recalc, set or clear.")]
        public bool AnnounceInChat = true;

        /// <summary>
        /// Creatures the Ignition Ring burns, the Interdiction Torch repels and the Archangel's Smite targets
        /// (entity codes, wildcards allowed). Livestock and players are never affected.
        /// </summary>
        [System.ComponentModel.Description("Creatures the Ignition Ring burns, the Interdiction Torch repels and the Archangel's Smite targets (entity codes, wildcards allowed). Livestock and players are never affected.")]
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public List<string> HostileCreatures = new List<string>
        {
            "game:drifter-*", "game:locust-*", "game:bell-*", "game:shiver-*", "game:bowtorn-*", "game:wolf-*", "game:bear-*",
            "game:hyena-*", "game:eidolon-*", "game:erel-*"
        };

        /// <summary>
        /// The Watch of Flowing Time speeds up (or slows down) time for the whole world while someone has one switched on,
        /// the way sleeping does. Set to false to make it only affect the area around its owner (crops, creatures).
        /// </summary>
        [System.ComponentModel.Description("The Watch of Flowing Time speeds up (or slows down) time for the whole world while someone has one switched on, the way sleeping does. Set to false to make it only affect the area around its owner (crops, creatures).")]
        public bool WatchChangesWorldTime = true;

        /// <summary>How many times faster time runs while a Watch of Flowing Time is on in "faster" mode.</summary>
        [System.ComponentModel.Description("How many times faster time runs while a Watch of Flowing Time is on in \"faster\" mode.")]
        public double WatchSpeedUp = 10;

        /// <summary>How many times slower time runs while a Watch of Flowing Time is on in "slower" mode.</summary>
        [System.ComponentModel.Description("How many times slower time runs while a Watch of Flowing Time is on in \"slower\" mode.")]
        public double WatchSlowDown = 3;

        /// <summary>After every mapping, run the /emc diagnose check-up and tell admins who join how many things it found worth fixing (0 = nothing said).</summary>
        [System.ComponentModel.Description("After every mapping, run the /emc diagnose check-up and tell admins who join how many things it found worth fixing (nothing is said when it finds none).")]
        public bool CheckupOnStart = true;

        /// <summary>Development only: builds a few test furnaces/projectiles near spawn after start-up and writes ModData/vintagee/selftest.txt. Used by the GitHub server test.</summary>
        [System.ComponentModel.Description("Development only: builds a few test furnaces/projectiles near spawn after start-up and writes ModData/vintagee/selftest.txt. Used by the GitHub server test.")]
        public bool SelfTestOnStart = false;

        /// <summary>Dark and Red Matter arrows go back to whoever shot them a moment after they land (1.29.15). False: they stay where they land.</summary>
        [System.ComponentModel.Description("Dark and Red Matter arrows come back into the inventory of whoever shot them, a second after they come to rest, for MatterArrowReturnCost EMC each. False: they stay where they land, to be picked up like any arrow (they never break either way).")]
        public bool MatterArrowsReturn = true;

        /// <summary>EMC taken from the shooter for each matter arrow that comes back. 0 = free.</summary>
        [System.ComponentModel.Description("EMC it takes for one Dark or Red Matter arrow to come back to whoever shot it. 0 makes it free. An arrow whose shooter can't pay stays where it landed.")]
        public double MatterArrowReturnCost = 8;

        /// <summary>With a thirst mod (Hydrate or Diedrate), whatever feeds a player quenches their thirst too (1.29.13). False turns that off.</summary>
        [System.ComponentModel.Description("With Hydrate or Diedrate installed, the Body Stone and Life Stone (0.5 EMC a point, like food), a pedestal holding one and the gem chestplate (both free) quench thirst as well as hunger. False turns that off. Without a thirst mod it does nothing.")]
        public bool StonesQuenchThirst = true;

        /// <summary>The Dark Matter Quiver and the Ever-full Pouch keep their slots stocked from the wearer's EMC (1.29.17). False: they are plain 4-slot bags.</summary>
        [System.ComponentModel.Description("The Dark Matter Quiver and the Ever-full Pouch, worn in a bag slot, keep each of their slots at the most it has held: whatever is used or taken is made again for its EMC value from the wearer's EMC. False: they are plain 4-slot bags.")]
        public bool QuiversRestock = true;

        /// <summary>The quiver and the pouch only make more of what the wearer has learned.</summary>
        [System.ComponentModel.Description("The Dark Matter Quiver and the Ever-full Pouch only make more of things the wearer has learned (burned in a Transmutation Table or tablet). False: anything with an EMC value that may be transmuted, as an Energy Condenser does.")]
        public bool QuiversNeedLearned = true;

        /// <summary>The Repair Talisman also restores clothing condition (clothes you wear or carry). False turns that off.</summary>
        [System.ComponentModel.Description("The Repair Talisman also restores clothing condition (clothes you wear or carry). False turns that off.")]
        public bool RepairTalismanRepairsClothing = true;

        /// <summary>How fast the Repair Talisman restores clothing condition, in percent per minute.</summary>
        [System.ComponentModel.Description("How fast the Repair Talisman restores clothing condition, in percent per minute.")]
        public double RepairTalismanClothingPercentPerMinute = 1;

        /// <summary>Clothes below this condition (percent) are left for a sewing kit. 0 = it repairs clothes in any condition.</summary>
        [System.ComponentModel.Description("Clothes below this condition (percent) are left for a sewing kit. 0 = it repairs clothes in any condition.")]
        public double RepairTalismanClothingMinCondition = 0;

        /// <summary>The Repair Talisman stops restoring clothing at this condition (percent). 100 = good as new.</summary>
        [System.ComponentModel.Description("The Repair Talisman stops restoring clothing at this condition (percent). 100 = good as new.")]
        public double RepairTalismanClothingMaxCondition = 100;

        /// <summary>
        /// Containers in which a Repair Talisman also works (block codes, wildcards allowed; "*" = every container), e.g.
        /// "game:chest-*", "game:storagevessel-*". In them it repairs everything stored beside it, as in the Alchemical
        /// Chest. Empty (the default): it only works carried, in an Alchemical Chest and on a pedestal.
        /// </summary>
        [System.ComponentModel.Description("Containers in which a Repair Talisman also works: block codes, wildcards allowed, \"*\" for every container (e.g. game:chest-*, game:storagevessel-*). In them it repairs everything stored beside it, as in the Alchemical Chest. Empty (the default): it only works carried, in an Alchemical Chest and on a pedestal.")]
        public List<string> RepairTalismanContainers = new List<string>();

        /// <summary>Divining rods also list the most valuable kinds of block they found, this many of them (ProjectE's rods list three). 0 = only the totals.</summary>
        [System.ComponentModel.Description("Divining rods also list the most valuable kinds of block they found, this many of them (ProjectE's rods list three). 0 = only the totals.")]
        public int DiviningRodListsTop = 3;

        /// <summary>Multiplies the EMC that rings, stones, amulets and gadgets cost to run.</summary>
        [System.ComponentModel.Description("Multiplies the EMC that rings, stones, amulets and gadgets cost to run.")]
        public double TrinketCostMultiplier = 1.0;

        /// <summary>Codes or wildcards of blocks/items that keep their EMC value (recipes still use it) but can't be burned for EMC, learned or created from EMC: not at the transmutation table, in condensers, or by the tablet's magnet. Change it in game with /emc notransmute.</summary>
        [System.ComponentModel.Description("Codes or wildcards of blocks/items that keep their EMC value (recipes still use it) but can't be burned for EMC, learned or created from EMC: not at the transmutation table, in condensers, or by the tablet's magnet. Change it in game with /emc notransmute.")]
        public List<string> NoTransmute = new List<string>();

        /// <summary>Codes or wildcards that have no EMC value themselves (they can't be burned or created) but cost nothing in recipes that use them, like a schematic that isn't used up. Added to the value files' freeIngredients.</summary>
        [System.ComponentModel.Description("Codes or wildcards that have no EMC value themselves (they can't be burned or created) but cost nothing in recipes that use them, like a schematic that isn't used up. Added to the value files' freeIngredients.")]
        public List<string> FreeIngredients = new List<string>();

        /// <summary>Codes or wildcards of blocks/items on the gray list: they're left out of /emc missing and nothing guesses a value for them, but as soon as any recipe can make them (another mod adds one, say) they get its value. For things nothing makes yet that might be used later. Change it in game with /emc graylist.</summary>
        [System.ComponentModel.Description("Codes or wildcards of blocks/items on the gray list: they're left out of /emc missing and nothing guesses a value for them, but as soon as any recipe can make them (another mod adds one, say) they get its value. For things nothing makes yet that might be used later. Change it in game with /emc graylist.")]
        public List<string> GrayList = new List<string>();

        /// <summary>Recipes of your own, for things the mapper can't see being made (another mod's boats built on the spot, say). One per entry: "output = ingredients", like "item:shipwright:longship-oak = 40 game:plank-oak + 8 game:rope"; a number before a code is how many (2 game:stick), and an ingredient may be a wildcard (the cheapest match counts). Easiest made with the /emc recipe window.</summary>
        [System.ComponentModel.Description("Recipes of your own, for things the mapper can't see being made (another mod's boats built on the spot, say). One per entry: \"output = ingredients\", like \"item:shipwright:longship-oak = 40 game:plank-oak + 8 game:rope\"; a number before a code is how many (2 game:stick), and an ingredient may be a wildcard (the cheapest match counts). Easiest made with the /emc recipe window.")]
        public List<string> CustomRecipes = new List<string>();

        /// <summary>Other mods' crafting methods: EMC per unit of each energy unit (unit code → EMC), e.g. "vintagecreation:work": 0.002. Wins over a price worked out from the mod's engines or the mod's suggestion. /emc diagnose methods lists the units and their prices.</summary>
        [System.ComponentModel.Description("Other mods' crafting methods: EMC per unit of each energy unit (unit code → EMC), e.g. \"vintagecreation:work\": 0.002. Wins over a price worked out from the mod's engines or the mod's suggestion. /emc diagnose methods lists the units and their prices.")]
        public Dictionary<string, double> EnergyEmc = new Dictionary<string, double>();

        /// <summary>Other mods' crafting methods: charge the energy (power) a machine's recipe uses as part of what it makes.</summary>
        [System.ComponentModel.Description("Other mods' crafting methods: charge the energy (power) a machine's recipe uses as part of what it makes.")]
        public bool ChargeMethodEnergy = true;

        /// <summary>Other mods' crafting methods: charge the heat a recipe asks for, at what the fuel for it would cost (charcoal and coal's EMC per °C·s).</summary>
        [System.ComponentModel.Description("Other mods' crafting methods: charge the heat a recipe asks for, at what the fuel for it would cost (charcoal and coal's EMC per °C·s).")]
        public bool ChargeMethodHeat = true;

        /// <summary>Other mods' crafting methods: charge the share of a tool a recipe wears out or breaks (its wear ÷ its durability, plus its chance of breaking).</summary>
        [System.ComponentModel.Description("Other mods' crafting methods: charge the share of a tool a recipe wears out or breaks (its wear ÷ its durability, plus its chance of breaking).")]
        public bool ChargeMethodWear = true;

        /// <summary>Other mods' crafting methods: EMC per second of machine time a recipe takes (0 = time is free; energy already covers most machines).</summary>
        [System.ComponentModel.Description("Other mods' crafting methods: EMC per second of machine time a recipe takes (0 = time is free; energy already covers most machines).")]
        public double MethodEmcPerSecond = 0;

        /// <summary>Other mods' crafting methods to leave out: a mod id (all of its methods), a method ("vintagecreation:press") or one recipe ("vintagecreation:press/plate"). /emc diagnose methods switches them here.</summary>
        [System.ComponentModel.Description("Other mods' crafting methods to leave out: a mod id (all of its methods), a method (\"vintagecreation:press\") or one recipe (\"vintagecreation:press/plate\"). /emc diagnose methods switches them here.")]
        public List<string> DisabledMethods = new List<string>();

        /// <summary>The look players get unless they pick their own in the .vintagee window: "New" (the default; models in Vintage Story's own style, built from the game's planks, metals, stone and gems), "Middle" (Vintage-E's own flat textures) or "Original" (ProjectE's original textures; rings and stones light up while switched on). Looks are applied on each player's own computer, so changing this reaches players the next time they join.</summary>
        [System.ComponentModel.Description("The look players get unless they pick their own in the .vintagee window: New (the default; models in Vintage Story's own style, built from the game's planks, metals, stone and gems), Middle (Vintage-E's own flat textures) or Original (ProjectE's original textures; rings and stones light up while switched on). Players see a change the next time they join.")]
        public string Look = ProjectELook.LookDefault;

        /// <summary>Before 1.13.0 the look was the switch ProjectETextures; true there means Look = Original. Read once, then dropped from the file.</summary>
        [Newtonsoft.Json.JsonProperty("ProjectETextures", NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        bool? legacyProjectETextures;

        /// <summary>Use ProjectE's original sounds (charge, uncharge, heal, power, destruct, transmute, water and wind magic) for the things ProjectE plays them for. False = Vintage-E's own sounds. Takes effect straight away.</summary>
        [System.ComponentModel.Description("Use ProjectE's original sounds (charge, uncharge, heal, power, destruct, transmute, water and wind magic) for the things ProjectE plays them for. False = Vintage-E's own sounds. Takes effect straight away.")]
        public bool ProjectESounds = false;

        public void Normalize()
        {
            BaseValues ??= new Dictionary<string, double>();
            FixedValues ??= new Dictionary<string, double>();
            Blacklist ??= new List<string>();
            Allow ??= new List<string>();
            FreeIngredients ??= new List<string>();
            NoTransmute ??= new List<string>();
            GrayList ??= new List<string>();
            CustomRecipes ??= new List<string>();
            TransitionEmcPerDay ??= new Dictionary<string, double>();
            HostileCreatures ??= new List<string>();
            StackDataModes ??= new Dictionary<string, string>();
            CollectorFuels ??= new List<string>();
            StorageTweaksContainers = StorageTweaksLink.Normalize(StorageTweaksContainers);
            // The game's settings loader adds a saved list to the default one instead of replacing it, so the file's
            // fuels came back after the defaults, and every save wrote the longer list: it grew at each restart (1.29.4).
            // Since 1.29.12 the three settings that come with entries (CollectorFuels, HostileCreatures and
            // TransitionEmcPerDay) are read in place of their defaults (ObjectCreationHandling.Replace on each), so an
            // entry an admin took out stays out; the lines here tidy a file that already grew.
            CollectorFuels = CollectorFuels.Where(f => !string.IsNullOrWhiteSpace(f)).Select(f => f.Trim()).Distinct().ToList();
            HostileCreatures = HostileCreatures.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).Distinct().ToList();
            // A list saved before 1.29.4 that still ends with aeternalis gets Project Expansion's fuels after it, once.
            if (collectorFuelsVersion < 1)
            {
                if (CollectorFuels.Count > 0 && CollectorFuels[CollectorFuels.Count - 1] == "vintagee:alchemicalfuel-aeternalisfuel")
                    CollectorFuels.AddRange(ExpansionFuels.Where(f => !CollectorFuels.Contains(f)));
                collectorFuelsVersion = 1;
            }
            ShearableCreatures ??= new Dictionary<string, string>();
            if (double.IsNaN(ShearRegrowHours) || double.IsInfinity(ShearRegrowHours) || ShearRegrowHours < 0) ShearRegrowHours = 24;
            if (MaxExactKnowledge < 0) MaxExactKnowledge = 0;
            DisabledCompat ??= new List<string>();
            EnergyEmc ??= new Dictionary<string, double>();
            DisabledMethods ??= new List<string>();
            foreach (string k in EnergyEmc.Where(kv => double.IsNaN(kv.Value) || double.IsInfinity(kv.Value) || kv.Value < 0).Select(kv => kv.Key).ToList()) EnergyEmc.Remove(k);
            if (double.IsNaN(MethodEmcPerSecond) || double.IsInfinity(MethodEmcPerSecond) || MethodEmcPerSecond < 0) MethodEmcPerSecond = 0;
            // A hand-edited NaN or Infinity (Newtonsoft reads both) would poison every sum it touches: Klein stars
            // emptied by a NaN cost, a collector stuck at NaN. Such values go back to their defaults.
            static bool Bad(double v) => double.IsNaN(v) || double.IsInfinity(v);
            // 1.21.1: the settings below were not covered. A NaN CollectorDarkFactor makes every collector's store NaN
            // (Math.Max and Math.Clamp both hand a NaN on), a NaN TableUseRange shuts every table.
            if (Bad(RepairTalismanClothingPercentPerMinute)) RepairTalismanClothingPercentPerMinute = 1;
            if (Bad(RepairTalismanClothingMinCondition)) RepairTalismanClothingMinCondition = 0;
            if (Bad(RepairTalismanClothingMaxCondition)) RepairTalismanClothingMaxCondition = 100;
            if (Bad(CollectorDarkFactor) || CollectorDarkFactor < 0) CollectorDarkFactor = 0;
            if (Bad(FallbackValue) || FallbackValue < 0) FallbackValue = 0;
            if (Bad(TableUseRange)) TableUseRange = 8;
            RepairTalismanClothingPercentPerMinute = Math.Max(0, RepairTalismanClothingPercentPerMinute);
            RepairTalismanClothingMinCondition = Math.Clamp(RepairTalismanClothingMinCondition, 0, 100);
            RepairTalismanClothingMaxCondition = Math.Clamp(RepairTalismanClothingMaxCondition, RepairTalismanClothingMinCondition, 100);
            if (legacyProjectETextures == true) Look = ProjectELook.LookOriginal;
            legacyProjectETextures = null;
            Look = ProjectELook.NormalizeLook(Look);
            if (Bad(TrinketCostMultiplier)) TrinketCostMultiplier = 1;
            DiviningRodListsTop = Math.Clamp(DiviningRodListsTop, 0, 20);
            if (TrinketCostMultiplier < 0) TrinketCostMultiplier = 0;
            if (Bad(WatchSpeedUp)) WatchSpeedUp = 10;
            if (WatchSpeedUp < 1) WatchSpeedUp = 1;
            if (Bad(WatchSlowDown)) WatchSlowDown = 3;
            if (WatchSlowDown < 1) WatchSlowDown = 1;
            if (Bad(MachineSpeedMultiplier) || MachineSpeedMultiplier <= 0) MachineSpeedMultiplier = 1.0;
            if (Bad(PowerFlowerMultiplier) || PowerFlowerMultiplier < 0) PowerFlowerMultiplier = 1.0;
            if (Bad(EmcLinkLimitMultiplier) || EmcLinkLimitMultiplier < 0) EmcLinkLimitMultiplier = 1.0;
            CompactSunBonus = Math.Clamp(CompactSunBonus, 1, 1000);
            if (Bad(AlchemicalBookCostMultiplier) || AlchemicalBookCostMultiplier < 0) AlchemicalBookCostMultiplier = 1.0;
            if (MaxMappingPasses < 4) MaxMappingPasses = 4;
            if (TableUseRange < 2) TableUseRange = 2;
            CraftingMethods = CraftingRoutes.Normalize(CraftingMethods);
        }
    }
}
