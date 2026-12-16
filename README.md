# Vintage-E

**Equivalent exchange for [Vintage Story](https://www.vintagestory.at/) 1.22**, inspired by the Minecraft mod [ProjectE](https://github.com/sinkillerj/ProjectE).

Burn items into **EMC**, learn them, and transmute your EMC back into anything you've learned. Every block and item gets its EMC value **worked out automatically from the recipes loaded in your game** when the server starts — so items added by other mods get values too, without anyone writing a compatibility patch.

![The New look](docs/preview-new.png)

## What's in it

| | |
|---|---|
| **Philosopher's Stone** | Right-click a block to transmute it: rock types cycle (granite → andesite → basalt …), wood types cycle, sand ↔ gravel, bare soil ↔ grassy soil, water ↔ ice. Sneak to go backwards. Turning a block into one worth more EMC (rock → halite, sand → gravel) costs the difference. As ProjectE's: a **cube**, a **panel** or a **line**, 1 to 9 wide, picked with the tool-mode key (**F**; the charge key **V** changes the size). Right-click in the air (or the extra-function key **B**) to open the crafting grid. Also the catalyst for the alchemy recipes (never used up). |
| **Transmutation Table / Tablet** | Drop items on the **burn slot** to turn them into EMC and learn them, or on the **learn slot** to learn them and keep them (like the slots around ProjectE's circle). Then click anything you've learned to create it from your EMC (left-click: one, right-click: a stack, shift-click: a stack straight into your inventory, Ctrl + right-click: forget it). Searchable, sortable (most or least EMC first, name A–Z or Z–A), paged. Forgetting asks first. A **Charge slot** takes Klein Stars: drop one on it to fill it from your EMC, right-click to empty it into your EMC. The tablet works anywhere, and has a **magnet slot**: put a Black Hole Band or Void Ring in it, choose items in its filter (only these, or all except these), and while you carry the tablet those items on the ground within 7 blocks are pulled in and transmuted into your EMC. Items that hold things or keep their material on the item can be learned and created as exactly that version (see below). The table is a thin slab, like ProjectE's. A **hopper or chute** pointing into a table feeds it items, which it burns into its owner's EMC (whoever placed it; an older table belongs to the next person to open it) and teaches them, up to 16 a second while the owner is online; it only takes things it can burn. |
| **Arcane Tablet** | A Transmutation Tablet upgraded with four red matter (it keeps the tablet's magnet and filter), with a **crafting window**: sneak + right-click it, or press **Emc Craft window** in the tablet. While you carry it, every crafting recipe in the handbook has an **Emc Craft** button that puts the ingredients in the grid from your EMC, using the cheapest thing you've learned for each and the cheapest of the item's recipes; ingredients you haven't learned are marked red. Tools you carry are used; missing ones are made from EMC and burned back into EMC when you close the window. |
| **Alchemical Coal → Mobius Fuel → Aeternalis Fuel** | Each tier is 4× the last. Hotter and much longer burning than charcoal; they work in forges and fire pits. |
| **Dark Matter / Red Matter** | Plus blocks of each. |
| **Matter tools** | Pickaxe, shovel, axe, sword, hoe and **sledgehammer** in dark and red matter, as 3D tools held, swung and displayed like the game's own (they use the vanilla tool models and animations with matter textures; the sledgehammer has its own model). They **never wear out**. The pickaxe/shovel/axe dig 1×1 by default and 3×3 (dark) or up to 5×5 (red) with the tool-mode key **F**; the sledgehammers smash stone and ore **3×3 from the start** (red: 5×5 with **F**). Sneak to dig a single block. The axe still fells trees and the hoe still tills. Red matter also digs 3 tall, 3 wide or 3 long (**F**). The swords strike every hostile creature within 6 blocks on right-click, and every creature but players and pets on sneak + right-click in the air, for 8 EMC each. ProjectE's right-click actions: the pickaxe (and Morning Star) mines a whole **ore vein**, the shovel (and Morning Star) a whole patch of **gravel or clay** and otherwise digs a flat square, the axe **clears the logs** and the shears **the leaves** around you, and the shears in the air **shear** the creatures around you (mods' woolly ones, and what the server's `ShearableCreatures` lists). The area mode is ProjectE's charge: the **charge key (V)** steps it too. |
| **More matter tools** | Knife, saw, chisel, scythe, prospecting pick, smithing hammer, spear and bow in dark and red matter: the game's own tools (they butcher, saw, chisel, sweep, prospect, smith, throw and shoot exactly like them) that never wear out. Any matter tool counts as the game's tool of that kind in recipes. **Dark and Red Matter arrows** go with the bows, and with any other bow: they add 3.5 and 4.5 damage (a steel arrow adds 2.5), never break, and a second after one lands it comes back into your inventory for a little EMC. |
| **Energy Collectors MK1–MK3** | Turn sunlight into EMC (4 / 12 / 40 EMC per second in full sun). They feed condensers, matter furnaces and relays next to them every second, or sneak + right-click with an empty hand to take it into your personal EMC. Right-click with a Klein Star to put it in: it's charged before anything else (an empty hand takes it out). ProjectE's **fuel slot**: right-click with coal or an alchemical fuel and the collector spends its EMC turning it into better fuel, up to the fuel you sneak + right-click it with (its lock). |
| **Energy Condensers MK1–MK2** | Put an item in the target slot. The condenser burns everything else inside it (plus EMC from collectors) and makes copies of the target: MK1 burns up to 20 items and makes up to 20 copies a second, MK2 64 of each, as in ProjectE. A Klein Star in the target slot is charged instead of copied. Hoppers and chutes fill its storage from any side, and only the finished copies come out: through a chute underneath (or an elbow or T on its side that turns down), a hopper underneath with a container below it, or one or two straight chutes on its side that run into a chest (see [Hoppers and chutes](#hoppers-and-chutes)). |
| **Klein Stars** | Ein → Omega (50k to 51.2M EMC). Portable EMC: right-click to empty into your EMC, sneak + right-click to fill. Rings and gadgets draw from carried stars. They're also charged on the table's **Charge** slot, in a condenser's target slot, and in collectors and relays. Can be worn in the **emblem** slot, where it shows on your chest and still counts as carried. |
| **Project Expansion tiers** | From [Project Expansion](https://github.com/DonovanDMC/ProjectExpansion), a ProjectE add-on: **Energy Collectors and Anti-Matter Relays MK4 to MK16** (Magenta, Pink, Purple, Violet, Blue, Cyan, Green, Lime, Yellow, Orange, White, Fading, Final), continuing MK1–3's numbers (every two tiers ×10: collectors up to 120 million EMC a second, relays passing on up to 1.92 billion); **magenta to fading matter** and their blocks, each 3 of the one before between 6 aeternalis fuel; the **Final Star Shard** (8 Colossal Star Omegas around 8 temporal gears), the Final tier's matter; and the **Magnum, Colossal and Gargantuan stars**, Ein to Omega (204.8 million to 3.5 quintillion EMC), each four of the one before, keeping their EMC, and wearable. The server setting `Expansion` (on by default) leaves them out completely; it takes effect after a restart, and is meant to be decided before any are made. |
| **Power Flowers, EMC Links, Compact Sun, Matter Upgrader** | Also from Project Expansion. **Power Flowers MK1–MK16** make EMC day and night with no sun (as much as 18 collectors and 30 relay bonuses of their tier: 102 EMC a second at MK1) and pay it straight into the personal EMC of whoever placed them, keeping it while they're away. A flower stands on the ground or goes on a wall or a ceiling: its base plate goes against the side you place it on, and a wrench moves it to another side. **EMC Links MK1–MK16** tie your personal EMC to automation: set one to something you've learned and it makes it from your EMC into chutes, as a condenser hands out copies (or into a barrel, for a liquid, or your hand); what hoppers put in is burned into your EMC and learned, and EMC from collectors and relays goes to you; within Project Expansion's limits a second (16^MK EMC, 2^(MK−1) items, 3 input slots a tier; the Final link has none). The **Matter Upgrader** turns a collector, relay, flower or link into the next tier where it stands, for the difference in value. MK4 and up, the **Final Star** and the **Compact Sun** (×10 for a flower whose base plate is against it, so one standing on it, or a collector under it) come with the `Expansion` setting. Admins can give a flower or link to someone else with `/emc setowner <player>`. |
| **Books and Burn what I mine** | Also from Project Expansion. The **Knowledge Sharing Book**: write what you've learned into it (sneak + right-click), and whoever reads it learns it all; it isn't used up (`KnowledgeBookConsumed`), and its tooltip says how many things are in it and how many you'd learn. The **Basic, Advanced, Master and Arcane Alchemical Books**: save places and teleport back to them for 1,000 / 500 / 100 / 0 EMC a block (`AlchemicalBookCostMultiplier`), with Back; the better ones can be bound to you so your places travel with you; not during temporal storms (`AlchemicalBookInStorms`). **Burn what I mine**, a switch on the Transmutation Tablet: what drops from the blocks you break (and what the matter tools' area actions and the Destruction Catalyst break) is burned into your EMC and learned, through the magnet's filter; a broken container's contents never are. |
| **Storm Collector and fuel tiers** | The **Storm Collector MK1–MK3** makes EMC from the weather: rain or snow on it (8 / 24 / 80 a second), three times that in a thunderstorm, more during a temporal storm (40 / 120 / 400, even under a roof), and a burst when lightning strikes it (4,000 / 12,000 / 40,000); it is a lightning rod too, drawing the strikes around it. **Magenta to White Fuel** and their blocks (Project Expansion, with `Expansion`): each 4 of the one before with the philosopher's stone, burning 4 times as long; collectors' fuel slots upgrade through them. |
| **Rings, stones, amulets** | Black Hole Band, Swiftwolf's Rending Gale (flight, shield and 1x–3x speed), Harvest Goddess Band, Ignition Ring, Zero Ring, Ring of Arcana (every effect switchable on its own), Void Ring, Body/Soul/Mind/Life Stones, Repair Talisman, Gem of Eternal Density, Evertide and Volcanite Amulets, Watch of Flowing Time. They work from your hotbar or backpack; right-click switches them on/off. The rings can also be worn in the **hand** slot, where they show on your hand and keep working. The Body and Life Stones have a mode that feeds nutrition too; with the mod Hydrate or Diedrate installed they quench thirst the same way (as do a pedestal holding one and the gem chestplate). The Watch of Flowing Time glows and shows an icon on screen while it's on (`.vintagee` in chat to move, resize, recolour or hide them). Swiftwolf's fire-projectile key calls lightning where you look (64 blocks, 832 EMC; 3 more bolts in a thunderstorm; aimed at the sky in the rain, it brings a thunderstorm). The Ignition Ring lights blocks on right-click and, switched off, puts out fire around you; the Ring of Arcana's fire-projectile key takes turns between a snowball, a fireball and lightning, and its extra-function key (**B**) lays a wall of fire. The Evertide Amulet fills barrels and buckets with water and never runs dry; water and lava shots quench lava and dry water on the way, and shot into the sky bring or stop the rain. The Zero Ring also lays snow; sneak + right-click with it freezes water and lays snow within 8 blocks (32 EMC), and with the Harvest Goddess Band harvests every ripe crop within 8 blocks and grows the rest a stage (4 EMC a stage). The Mind Stone keeps your body temperature normal: ProjectE's stone stores experience, which Vintage Story doesn't have. The Gem of Eternal Density and Void Ring have a **Filter...** window in their tool modes (eat everything cheap except these, or only these). |
| **Gadgets** | Destruction Catalyst, Hyperkinetic and Catalytic Lenses (explosive charges), Mercurial Eye (ProjectE's creation, extension, classic extension, transmutation and pillar modes, 1x1 up to 9x9), Archangel's Smite (homing arrows; switched on, it keeps firing from your inventory), Divining Rods (16, 32 and 128 blocks deep, the better ones also less deep, with the most valuable kinds of block found; they wear out after as many uses as 10x their EMC value), Everlasting Pitch Glue (repairs ruined clutter for EMC instead of glue, and never runs out), and the creative-only Tome of Knowledge. Lenses, amulets, the Ignition Ring and Swiftwolf's Rending Gale shoot with the **fire-projectile key** (**R** unless you change it in the controls; their tooltip names the key you set). |
| **Armour** | Dark Matter, Red Matter and Gem armour (head, body, legs) that never wears out and makes no clanking noise. The gem helmet keeps your air full under water, heals you and has night vision (**Shift + N**); the gem chestplate makes you immune to explosions and feeds you; the gem leggings (ProjectE's leggings and boots in one) double your speed and jumps, slow your fall (sneak to drop fast), push creatures away and hurt what you land on while sneaking, and have step assist (**N**). A full gem set stops fall and fire damage; a full red matter set stops fire damage. |
| **More tools** | Dark/Red Matter Shears, Red Matter Katar (sword, axe and shears in one), Red Matter Morning Star (pickaxe, shovel and sledgehammer in one). |
| **Matter arrows, the Ever-full Quiver and the Ever-full Pouch** | **Dark and Red Matter Arrows** for any bow add 3.5 and 4.5 damage (steel: 2.5), never break, and come back to you a second after they land for 8 EMC. The **Ever-full Quiver** (the game's quiver in four dark matter) and the **Ever-full Pouch** (that quiver in four red matter) are bags for a bag slot that never run out: the quiver has four slots for arrows, the pouch eight for anything, each in its own colour. A slot is kept at the most it has held (at least two): whatever is used or taken is made again for its EMC value from your EMC, if you've learned it. Take the whole stack out to stop. |
| **Storage and machines** | Alchemical Chest (104 slots; switched-on trinkets work inside it: a Black Hole Band or Void Ring pulls loose items in, a Repair Talisman repairs the contents (and, if the server allows it with `RepairTalismanContainers`, in ordinary chests and other storage too), a Gem of Eternal Density condenses them), Alchemical Bags (32-slot backpack bags; upgrade with dark matter for 48 slots and red matter for 64, keeping what's inside), fuel blocks, Dark/Red Matter Furnaces (hotter, faster firepits that can run on EMC; a Mode button in their window switches to Heating, which keeps them at their top temperature even with nothing to heat), Anti-Matter Relays MK1–3 (with ProjectE's burn slot: right-click with anything worth EMC to burn it into the relay), Dark and Red Matter Pedestals (the item floats above them; red: twice the reach and effect; they take the Archangel's Smite too), Nova Catalyst/Cataclysm (lit with a torch or firestarter, like the game's bombs), Interdiction Torch (pushes hostile creatures away and turns away the projectiles they fire). |

**ProjectE's keys** (change them in the game's controls settings): fire projectile **R**, extra function **B** (ProjectE's C is the game's character window, and G is its sit-down key), charge **V** (Shift + V lowers it), Transmutation Tablet **K** (opens the tablet you carry), gem helmet night vision **Shift + N**, gem leggings step assist **N** (these two only act while the piece is worn).

Hover any item to see its EMC in the tooltip. Tooltips are kept to a line; the full details of each Vintage-E item are on its handbook page under **How it works**. Liquids show EMC **per litre** (1 L of water = 1 EMC), and buckets, bags and pots also show what their contents are worth. Worn tools are worth their remaining durability and clothes their condition (`DurabilityScalesEmc`); anything made from EMC comes out new. EMC numbers show up to two decimals, cut off rather than rounded.

When you join, chat shows a summary in the form `Vintage-E version <version>: calculated <n> EMC values, <n> missing, <n> value loops (/emc loop).` (turn off with `AnnounceInChat`).

## Differences from ProjectE

Vintage-E follows ProjectE (its 1.21.1 source) where Vintage Story allows. These are the places it doesn't, and why:

- **Gem of Eternal Density, giving back what it ate** (ProjectE: sneak + right-click while it's on). Vintage-E's gem keeps EMC, not the items: what it eats is burned into EMC on the gem at once and counts towards the next target it makes, so there are no items to give back. Sneak + right-click opens its filter window instead.
- **Gem of Eternal Density and things that don't stack** (ProjectE: only eaten if they are on the filter). Vintage-E never eats anything with durability (tools, weapons, armour), containers with something in them, trinkets or Klein stars, and otherwise only what is worth 8 EMC or less, so the gem's filter decides the rest.
- **Philosopher's Stone mob randomiser** (ProjectE: a 384 EMC shot that turns a creature into another of its kind). Not in Vintage-E: Vintage Story's creatures carry their growth, generation, taming and herd with them, and a creature that changes kind loses all of it.
- **Philosopher's Stone smelting recipe** (ProjectE: the stone, coal and 7 items make 7 smelted items in the grid). Not in Vintage-E: smelting in Vintage Story is about temperatures, crucibles and alloys, which a grid recipe would skip; the dark and red matter furnaces smelt fast instead.
- **Mercurial Eye's transmutation**: Vintage-E's transmutation turns every block like the clicked one in the square into the target, which is ProjectE's *classic* transmutation. ProjectE's other transmutation, which only follows the surface joined to the clicked block, isn't there.
- **Mercurial Eye's window and Klein star** (ProjectE: the eye holds a Klein star that pays, and the target block, in its own slots). Vintage-E's eye pays from your personal EMC, then the Klein stars you carry, and you choose the target by sneak + right-clicking a block.
- **Mercurial Eye's pillar** grows out of the clicked face. ProjectE's box reaches behind the clicked face, into the block, and only fills the gaps there.
- **Covalence dust repairs** (ProjectE: a tool and covalence dust in the grid repair the tool). Not in Vintage-E: Vintage Story's grid has no repair recipes, and one per tool would be needed; the Repair Talisman mends tools instead.
- **Matter tool charge levels** (ProjectE: charging a tool makes it dig faster and hit harder, and sets its area). Vintage-E's matter tools dig and hit at fixed speeds; the area mode is the charge (the charge key steps it), and it sets the area of every right-click action.
- **Shovel paths over an area** (ProjectE: right-click grass with the shovel). Vintage Story's shovels don't make paths, so there is nothing to do over an area.
- **Axe stripping logs over an area** (ProjectE: right-click a log). Vintage Story's axes don't strip logs; right-clicking a log clears the logs around you instead (ProjectE's other axe action).
- **Hoe tilling over an area** (ProjectE: right-click soil). The matter hoe tills as the game's hoe does, one block at a time, so planting and the game's soil rules still apply.
- **Hammer digging an area in depth** (ProjectE: right-click with the hammer). The matter sledgehammers already break 3×3 (red: 5×5) on every swing; deep tunnels are the Destruction Catalyst's and Catalytic Lens's job.
- **Katar with every axe, hoe and shears action** (ProjectE). The katar's right-click is its area strike; it fells trees and cuts like an axe and shears on left-click, but has no right-click tool actions.
- **Morning Star with every pickaxe, shovel and hammer action** (ProjectE). The Morning Star mines ore veins and gravel and clay patches on right-click; it doesn't dig the shovel's flat square.
- **Alchemical Bags shared per player and colour** (ProjectE: every red bag of a player opens the same storage, like an ender chest). Vintage-E's bags are the game's backpack bags and keep what's inside on the bag itself, as Vintage Story's bags do (they drop with it, move with it and can be traded).
- **Volcanite Amulet filling tanks with lava** (ProjectE). Vintage Story has no lava that a bucket or barrel can hold, so only the Evertide Amulet fills containers.
- **Shearing creatures** (ProjectE: every shearable creature, for twice what shearing gives). Vintage Story's own creatures have nothing to shear. Creatures a mod made shearable (ShearLib's, as Wool & More's woolly goats and sheep) are sheared through that mod's own shearing, so they give what that mod gives, not twice; the server's `ShearableCreatures` list can name others and what they give, which is doubled.
- **The extra-function key** is B, not ProjectE's C (the game's character window). **The Ring of Arcana** has every effect on at once here, so its fire-projectile key takes turns between the shots of the effects that are on, where ProjectE's fires the one for its mode.
- Kept on purpose: the Ignition Ring burns creatures instead of setting fires around you, the Gem of Eternal Density eats only things worth 8 EMC or less, the Mind Stone keeps your body temperature (Vintage Story has no experience), the Watch speeds up the world's time, the Tome of Knowledge is creative-only, armour has three pieces, the matter furnaces are firepits, the divining rods look 16/32/128 deep and wear out, and the bags, condensers, Swiftwolf's speeds and the Ring of Arcana's switches are Vintage-E's own.

## Maybe later

Ideas from the Project Expansion addon for ProjectE that aren't being made yet:

- **Transmutation Interface.** A block that shows everything you've learned to a storage mod's network as one big container, so its terminal can take items paid from your EMC and put items in to burn them. Vanilla Vintage Story has no storage network to connect it to, so it only makes sense with a storage mod such as QP's Storage Controller or Storage Lectern, and whether those would see it as a container is untested.

## Hoppers and chutes

A chute only takes things out of a block through an opening that pulls: the open top of a chute standing under the block, or the side opening of an elbow, T or 3-way chute that turns down. A chute lying flat and a hopper never take anything out of a block; they only carry or catch what is put into them.

| Block | In | Out |
|---|---|---|
| **Alchemical Chest** | From any side, top and bottom included. | Only a chute directly underneath, from the first filled slot, like the game's chests. A hopper underneath gets nothing (the game's hoppers never take from the block above them). |
| **Energy Condenser** | Into its storage from any side, never the target slot. Everything in storage that isn't the target is burned into EMC; Klein Stars never are, nor (with `ProtectContainersWithContents` on) containers that still hold something. With no target, everything is burned and nothing comes out. | Only copies of the target. See below. |
| **Transmutation Table** | From any side: it burns what comes in into its owner's EMC and teaches it to them, up to 16 a second, while the owner is online. It refuses Klein Stars, things with no value or on the no-transmute list, and containers that still hold something; a table with no owner takes nothing. Something that stops being burnable is dropped on top of the table. | Nothing. |
| **EMC Link** | From any side, into as many slots as its tier has (3 a tier, 48 for Final): it burns what comes in into its owner's EMC and teaches it to them, within its items-a-second limit, while the owner is online. It refuses what the table refuses; a link with no owner takes nothing. | What it's set to make, paid from its owner's EMC: the same chutes and hoppers that take a condenser's copies (see below). It only makes it when one of them will take it, and only while the owner is online. |
| **Dark/Red Matter Furnaces** | From above: things that smelt or cook, and crucibles and cooking pots, into the input. From the sides: fuel. Nothing from below. | A chute underneath takes the output. |

Energy Collectors, Anti-Matter Relays, pedestals, the Interdiction Torch and the Nova blocks have no inventory a chute can reach. A Black Hole Band on a pedestal drops what it pulls in into containers next to the pedestal, so a chest beside it can start a chute line.

**How copies leave a condenser.** A chute that pulls takes them: one underneath, or an elbow, T or 3-way on its side that turns down. Since 1.22.1 the condenser also pushes copies, a couple at a time twice a second, into each chute or hopper that can only carry them away:

- a hopper underneath, with a container or chute under the hopper;
- one or two straight chutes lying flat on its side that end in a chest or another container, or in an elbow, T or 3-way chute that turns down into a container or chute below;
- a cross chute next to it with a side opening facing it and something below it.

It never pushes upwards; into a chute that could be bringing things in (a T, a 3-way that splits sideways or a flat cross on its side, or a straight run that ends at an elbow or screw pointing back at it); into a run that ends at another condenser (the two would pass copies back and forth or burn each other's); into a run that ends in air, against a wall or over nothing (the copies would spill); into more than two straight chutes in a row (the game stops items travelling more than 3 blocks sideways); or while the chest at the end is full (the copies wait in the condenser instead). Before 1.22.1, a straight chute lying flat on a condenser's side and a hopper underneath it got nothing.

The doctor shows what a layout does: an admin looks at the condenser and types `/emc diagnose chutes` (or presses **Ctrl+H** and picks "A machine, chute… isn't doing what it should" while looking at it); it lists every chute and hopper touching it and whether it takes the copies, gets handed them, or gets nothing and why.

## How EMC values are calculated

Nothing is hard-coded per item. When the server reaches the "run game" phase (after every mod has loaded its recipes) Vintage-E:

1. **Seeds a short list of base values** for raw materials — rocks, soil, sand, logs, clay, ore nuggets, ingots, coal, gems, food, hides (see [`assets/vintagee/config/vintagee-emc.json`](assets/vintagee/config/vintagee-emc.json)).
2. **Collects every way of making things** the loaded mods define:
   - crafting-grid recipes;
   - every recipe list held by **any loaded mod** whose recipe type implements the game's `IRecipeBase` interface — that covers vanilla smithing, knapping, clay forming and barrel recipes *and* custom recipe types from other mods, found automatically by reflection;
   - alloy recipes (copper + tin → bronze, by ratio);
   - item properties: smelting/firing/cooking, quern grinding, pulverizer crushing, and drying, curing, ripening, hardening, melting and other transitions;
   - clay-oven baking, the fruit press and the still (read from item attributes, so mods using the same attributes are covered);
   - **casting**: pouring metal into a tool mold costs the mold's `requiredUnits` of that metal (100 units = 1 ingot), shared among what it drops; the mold itself only costs something if it breaks when filled;
   - **processes with several outputs**, read from the behaviours' own settings: squeezing (honeycomb → honey + beeswax), ground-storage processing such as sawing logs into boards (`processedStacks` plus any `remainingItem`), and the fruit press (juice + pressed leftovers). The input's value is shared out so the process neither creates nor destroys EMC: outputs that already have a value keep it, the rest is split evenly;
   - **block drops**: a natural block (ore, crop, plant, clay…) is worth what it drops, and a block that drops one kind of item values that item;
   - **placement states**: blocks that only exist placed (facing another way, snow-covered, a fence joined to its neighbours, an open gate) are worth exactly the item they turn back into when picked or broken;
   - **beehive kiln** firing (the colours pottery, bricks and shingles come out in) and **carburizing** (iron to blister steel), read from item attributes;
   - **things built in stages**, like sailboats on rollers: what every stage takes, for the item the construction ends up as (`constructions` in the value files). Other mods' stage-built things without a rule are found too, by matching the construction's name to an item (`mymod:longshipconstruction` → `mymod:longship`);
   - **hand-written recipes** for anything the mapper can't see being made (`/emc recipe`, the `CustomRecipes` setting, or `recipes` in a value file);
   - **other mods' crafting methods**: machines and processes another mod describes to Vintage-E (a file in `config/vintagee-methods/`, or from its code), with what each recipe uses and makes, chances, tools that wear out, and extra costs such as power or heat, which are priced in EMC and added to what's made (see [docs/crafting-methods.md](docs/crafting-methods.md)).
   Smithing and clay forming cost the whole ingots/clay you have to put on the anvil (42 voxels per ingot, 25 per clay), because split-off voxels are lost. Tools used in a recipe (saws, the philosopher's stone…) cost nothing; returned items (buckets…) are subtracted.
3. **Propagates values through that graph**: each item gets the *cheapest* value any recipe produces, so crafting something and burning it can never earn more EMC than its ingredients. When an ingredient accepts several items (wildcards, tags) the cheapest valued one is used. Self-cheapening recipe loops are detected and frozen at their first value.
4. **Adds time**: items that transform on their own over time get a bonus per in-game day it takes (fresh + transition hours). By default drying adds **64 EMC per day** (tall grass that takes a day to dry makes dry grass worth 64 more). Set per transition type with `TransitionEmcPerDay` in the config (`dry`, `cure`, `ripen`, `harden`, `melt`, `convert`).
5. **Works backwards where it can**: if an ore chunk or a raw food has no value but what it smelts/dries/grinds into does, its value is inferred from the output. The same goes for crafting: if a recipe's result has a value and only one ingredient doesn't (loot parts, gold jewellery that breaks down into gold bits…), that ingredient gets what's left over (the highest such value, so nothing that already had a value gets cheaper).
6. **Applies ratio rules** from the value files (`relativeValues`) to anything still unvalued — e.g. a metal bit is worth 1/20 of the matching ingot (5 of its 100 metal units), aged or cracked stone bricks are worth the same as normal ones.
7. **Uses trader prices** for things no recipe makes (clothes, loot armour, decorations…). What one rusty gear is worth is *measured* each start from items traders deal in that already have a value (the median of value ÷ price), and the rusty gear itself is set to that, so selling goods for gears and burning the gears can't create EMC.
8. **Fills remaining gaps from variants**, using the variant groups each block/item type defines. A value is copied freely across groups that only change the look or placement (rock, colour, wood, facing, snow cover…): the same ore in a different rock, the same bricks in another colour. It is **never** copied across groups that change what something is (ore, metal, material, mold type…), so cinnabar ore isn't priced like gold-bearing quartz; those stay unvalued and show in `/emc missing`. Other mods' variants of a base-game family (their own wood types for the game's logs, say) borrow the base game's value the same way.
9. **Estimates from what a thing does**: a fuel nothing else values is worth how hot and how long it burns, at the rate charcoal and coal are valued at; a food is worth how filling it is, at the rate valued food of the same kind (fruit, vegetable, protein, grain, dairy) is.
10. **Guesses across the remaining variant groups** (those in neither list, like a clothes slot's types), taking the *middle* value of the variants so one odd one can't set the rest.
11. **Falls back to `defaultValues`** in the value files: family-level values for natural blocks (coral, seaweed, termite mounds…), ruin decorations and loot that nothing else could value. Recipes always win over these.

After each of steps 6–11 the recipe graph is solved again, so anything made from newly valued things gets its real recipe value before a rougher step guesses at it. `/emc dump` shows which step valued each item.

Soil is worth more the more fertile it is (very low 1 → terra preta 16), and so is farmland.

Self-cheapening recipe loops (where values would creep down every time round) are detected and frozen at their first value.

The finished table is sent to every client.

### Caching

Mapped values are saved per world in `VintagestoryData/ModData/vintagee/cache/` and reused on the next start, so the mapping only runs when something that affects values has changed. That's decided by a fingerprint over every input: the game version, the loaded mods and their versions, this mod's own code, `ModConfig/vintagee.json`, the merged value files, every block/item with its smelting/grinding/crushing/transition/drop/baking/press/still data and `emcValue`, every crafting-grid recipe and every recipe/alloy list any mod holds. Change any of those (add a mod, update one, edit a recipe or the config) and the next start remaps and refreshes the cache. The server log says which happened (`EMC values loaded from cache…` or `EMC mapped…`). `/emc recalc`, `/emc set` and `/emc clear` always remap; set `CacheEmcValues` to `false` to never use the cache.

### Checking that everything has a value

Every time values are mapped, the server log reports coverage in this form:

```
EMC coverage: <valued> of <total> blocks/items in the creative inventory have a value (<percent>%).
EMC: <n> without a value, by family: <domain:family> (<count>), ...
```

The full list is written to `VintagestoryData/ModData/vintagee/emc-missing.csv`, and admins can run `/emc missing` in game to open a **searchable, scrollable list** with item icons, filters by mod and by blocks/items, and a button that copies the codes ready to paste into `BaseValues`. Clicking an icon opens its handbook page. Click names to select several (or **Select shown** for everything the filters show) and give them all one value or blacklist them in one go; with a mod picked in the mod filter, **Blacklist whole mod** blacklists everything from that mod (saved as `modid:*`), while **Blacklist its missing** blacklists only that mod's missing blocks/items, by their own codes, so everything of it that already has a value keeps it. **Gray-list it** puts the selection on the gray list instead: out of this list and never given a guessed value, but valued as soon as a recipe makes it. Picks are kept when you change the filters (the selection line says how many are hidden); **Clear selection** drops them all. Tick **Show blacklisted** to list blacklisted things too (in red) and take them off the blacklist from here; `/emc blacklist` has the mirror, **Hide missing**, which you untick to list everything without a value alongside the blacklist. Give anything on it a value with `BaseValues` in `ModConfig/vintagee.json` (or `/emc set` while holding it), then `/emc recalc`. If you really want *every* listed block and item to have some value, set `FallbackValue` — but anything valued that way can be created for that price, so a small number makes rare loot cheap.

Deliberately left without a value (so they can't be duplicated or burned): creative/debug/technical blocks, work-in-progress items, loot containers, liquid blocks, and story-progression devices (the return-base items, etc.), creatures and NPCs from any mod (live butterflies and fish excepted, since you can catch them), and maps. The list is the `blacklist` in the default value file.

## Troubleshooting: an item shows no EMC value

Work down this list; most cases end at step 2.

1. **Does the tooltip say anything at all?** Hover the item. "No EMC value" (or a value) means Vintage-E is running on your side and the question is only why that item has none: go to step 2. If there's no EMC line at all, your game hasn't got the values: rejoin the server (the table is sent on join and after every remap). If that doesn't help, an admin can run `/emc diagnose` and click anything in the window: the **Your game** section says whether your version matches the server's and whether your table is missing or stale, with a one-click **Resend**.
2. **Ask the mod why.** An admin holds the item and runs `/emc diagnose` (or `/emc diagnose <code>` from the console). The report says which of these it is and offers the fix:
   - **Blacklisted.** Creative, technical and loot blocks, creatures, maps and story items are left without a value on purpose so they can't be duplicated or burned. If this one shouldn't be, the report offers **Allow it**; `/emc blacklist` lists everything on the list.
   - **Nothing makes it** (a raw material, or an item another mod gives you by other means). The report suggests a value (the middle of its variants or relatives) with a one-click **Pin it**; otherwise `/emc set <value>` while holding it, or `BaseValues` in `ModConfig/vintagee.json`. For a whole mod, see step 4.
   - **Waiting on an ingredient.** The item has a recipe but one ingredient has no value yet. Each is a **why?** link: fix the ingredient and everything made from it follows.
   - **In a loop.** It and some other items are only made from each other, so none can start. Pin one of them; `/emc loop` lists every loop.
   - **Gray-listed** (`/emc graylist`): left out on purpose until a recipe makes it. Take it off the list if you want a guessed value.
3. **Values are there but not for this exact one.** The tooltip of a worn, filled or differently made version (a half-used tool, a filled bucket, a gold round shield) can differ from the plain item's: `/emc dump hand` explains the held stack's number. Only some variants missing (one colour, one wood) is `/emc diagnose symptom somevariants`.
4. **A whole mod has no values, or something a machine makes has none.** `/emc diagnose symptom methodnovalue` walks through other mods' crafting methods: whether the mod sends any, whether the recipe was read, switched off, or is waiting for a value. `/emc diagnose mod <modid>` shows its coverage, the raw materials that would fix the most items at once, and can write a compatibility file for it (`/emc diagnose draftcompat <modid>`) that you can adjust and post on the Mod DB page so it ships with Vintage-E. The report also names the `emcValue` attribute the other mod's author could add.
5. **It had a value before.** After a mod update or a settings change the values are mapped again (or loaded from the cache when nothing relevant changed). `/emc diagnose changes` lists what the last mapping lost, changed and gained; `/emc recalc` forces a fresh mapping.
6. **The value looks wrong, or the tooltip says it's an estimate.** Every value has a confidence from 0 to 100 (*1.29.7*): certain when it comes from a file or from recipes built on such values, lower for each kind of guess, and a recipe scores what its least sure ingredient does. Below 50 the tooltip says "An estimate". `/emc diagnose <code>` gives the score and the guess it rests on; `/emc diagnose confidence` lists the guesses the most values rest on, so setting one of them (`/emc set`) fixes everything built on it, with a copy button for the list.
7. **It has a value but the table won't take it.** That's knowledge, not value: you learn an item by burning one (or `/emc learn` while holding it), and each player knows up to `MaxExactKnowledge` exact versions of items that keep their contents or material. `/emc diagnose watch` shows every refusal the table made recently and why.
8. **Still stuck.** `/emc diagnose bugreport` writes a short report (versions, mods, the check-up, changed settings, the server log's Vintage-E lines) to `ModData/vintagee/bug-report.txt` and puts it on the clipboard. Post it on the Mod DB page or as a GitHub issue with the item's code and what you expected.

## Items that hold things or keep their material

Some items carry data on the item itself: buckets, jugs, pots, bowls, crocks, barrels and bags hold things; round shields keep their metal and wood, lanterns their metal, lining and glass, chests and clutter their type, chiseled blocks their design. Each of these uses one of three modes:

| Mode | Burning gives | Learning and creating |
|---|---|---|
| **Item only** | the plain item's value (a container that still holds something won't burn while `ProtectContainersWithContents` is on; with it off, it burns and gives its contents' EMC too) | the plain item |
| **Item + contents** | the item plus what it holds or is made of (a gold round shield is worth more than a tin bronze one; a chiseled block is worth its voxels of each material) | exactly that version |
| **Item price only** | the item and its material, not what it holds | exactly that version, for the item's price: contents are free |

Built-in defaults: containers are **item only**, except liquid containers (buckets, jugs, bowls), which keep their liquid: burning a bucket of water teaches you a full bucket of water and the table can make one (a part-filled one still burns for what it holds). Items whose material or type lives on the item, and chiseled blocks, are **item + contents** (a plain copy of those would be the wrong or default version). Admins change them with **`/emc contents`**, a window listing every such block/item with its mode (search, filter by mod, kind and mode, select several, then pick a mode or *Default*), or `/emc contents <item|full|itemprice|default>` for the held item. Changes are saved to `StackDataModes` in the server config and apply straight away. Copies never include wear, freshness or clothing condition: they come out new. Condensers follow the same modes for their target. Each player can know up to `MaxExactKnowledge` (500) exact versions.

## Looks: New, Middle and Original

Vintage-E's blocks and items come in three looks, and **each player picks their own**: type **`.vintagee`** and choose from the **Look** drop-down (New, Middle, Original, or the server's default). It shows at once while **Switch looks without rejoining** is on (the default; off, it shows the next time you join), and worn rings and projectiles change on your next join either way. That works the same in single player and multiplayer; nothing needs restarting. **New is the default** everywhere unless the server or the player picks another.

| `Look` | What it looks like |
|---|---|
| **`New`** (the default) | **Models made to blend in with Vintage Story.** Instead of flat icons and plain cubes, things get 3D models built mostly from the game's own materials (its planks, metal plates, polished stone, gems, linen, leather, paper and candles), with muted textures in the game's style for the rest. See below. |
| **`Middle`** | Vintage-E's own flat pixel-art textures, the only look before 1.13.0 apart from Original (pictured below). |
| **`Original`** | **ProjectE's original textures** wherever ProjectE has one: rings, stones, amulets, gadgets, matter, fuels, covalence dust, alchemical bags, matter blocks, fuel blocks, collectors, relays, condensers, the alchemical chest, the transmutation table, nova catalysts, the interdiction torch, the projectiles, and the dark/red matter look of tools, armour, the pedestal and the furnaces. Rings and stones light up while switched on, and the Ring of Arcana and Swiftwolf's Rending Gale show their mode, as in ProjectE. Condensers and the alchemical chest use faces cut from ProjectE's chest textures; bags are drawn as ProjectE's flat bags. |

The Middle look:

![The Middle look](docs/preview.png)

The Original look (ProjectE's textures; rings and stones shown switched on):

![The Original look](docs/preview-original.png)

What the **New** look changes:

- **Rings** are metal bands with a set gem (Zero Ring: silver and aquamarine, Ignition Ring: copper and ruby, Ring of Arcana: gold and amethyst...), and the **Iron Band** a plain iron band. **Body, Soul and Life Stones** are polished gemstones on a wire loop; the **Evertide and Volcanite Amulets** gems in a bezel on a leather cord; **Archangel's Smite** the same with white wings; the **Repair Talisman** a bronze charm; the **Gem of Eternal Density** crystals in an iron claw; the **Watch of Flowing Time** a brass pocket watch.
- **Gadgets:** the lenses are rimmed lenses on a handle (the Catalytic Lens gold with a ruby glass), the **Destruction Catalyst** a rod tipped with a crystal, the **Mercurial Eye** a marble eye on a stand, the **Tome of Knowledge** a leather-bound book, the **divining rods** forked branches with copper, silver or gold tips.
- **Klein Stars** are six-pointed crystal stars (quartz, citrine, topaz, emerald, sapphire, amethyst by tier), the **Philosopher's Stone** a cut ruby, **dark and red matter** polished orbs, **covalence dust** a heap of powder, **alchemical fuels** lumps like the game's coal, the **Transmutation Tablet** a slate tablet in a wooden frame. **Alchemical bags** are made of the game's linen in their colour.
- **Blocks:** the **Transmutation Table** is a slate slab with the circle cut in, in a dark wooden frame with a candle at each corner; **pedestals** are stone plinths with a matter column; the **Interdiction Torch** a caged crystal on an iron stand; the **dark/red matter furnaces** stone-ringed fire pits like the game's; the **Alchemical Chest** a brass-bound chest; **collectors** timber boxes with a crystal on top, **relays** stone drums around a matter core, **condensers** stone strongboxes with a crystal in the lid, and **nova catalysts** powder kegs with a fuse. Their crystals (citrine, amethyst, ruby for MK1–MK3) glow; MK4 to MK16 glow in their matter's colour, with platinum, electrum or titanium fittings, and the bigger stars are platinum, electrum or titanium with the Klein stars' gems. Matter blocks and fuel blocks stay full blocks, with new textures.
- **Matter tools and armour** keep the game's tool and armour models, with the new dark and red matter.

In every look, worn rings and Klein Stars keep Vintage-E's look, and projectiles keep their own.

The server's **`Look`** setting is the default for players who haven't picked their own: `/emc configure Look New` (or `Middle`, `Original`), the **Look** drop-down in the `/emc configure` window, or `ModConfig/vintagee.json`. Players see a change the next time they join. A server that had the old `ProjectETextures` switch on gets `Original`. In the New look a block's outline fits its model; collision boxes stay the same in every look, so everyone bumps into the same thing whatever they see.

Which texture or model replaces which is listed in `assets/vintagee/config/vintagee-projecte-look.json` (Original) and `assets/vintagee/config/vintagee-new-look.json` (New, written by `tools/gen_newlook.py`; `tools/render_look.py` draws a preview sheet of it).

## ProjectE's sounds

- **`ProjectESounds`** (off by default): ProjectE's eight sounds (charge, uncharge, heal, power, destruct, transmute, water magic, wind magic) for what ProjectE plays them for: switching rings on and off, shooting with lenses and rings, the Destruction Catalyst and area mining, the Philosopher's Stone, the amulets' water and lava, stones and pedestals healing, putting a ring on a pedestal, and the wind while flying with Swiftwolf's Rending Gale. It takes effect straight away. Turn it on with `/emc configure ProjectESounds true`.

## For modpack makers and mod authors

Values come from these sources, later ones winning:

1. `assets/vintagee/config/vintagee-emc.json` (this mod's defaults).
2. This mod's **compatibility files**, `assets/vintagee/config/vintagee-emc-compat/<modid>.json`: last-resort values for other mods' raw materials that no recipe makes (Primitive Survival's fish, Wildcraft's trees and fruit, Butchering's carcasses and offal, From Golden Combs' full frames, Expanded Matter's crushed ores, Vintage Engineering's crude oil). Each has a `"requiresMod"` key and only loads when that mod is loaded; its `values` and `litreValues` count as `defaultValues`, so a recipe, trader price, ratio rule or variant that values an item always wins over it. When one is in use the server log and the chat summary say so, and `/emc compat` opens a window listing every compatibility file, whether its mod is loaded and how many items it valued, with a switch to disable or enable each one (the `DisabledCompat` setting; a switch remaps). Any value file with a `"requiresMod"` key (one mod id or a list) is treated the same way, wherever it is. Each value in these files has a `"//<code>"` line next to it saying what it was pegged to (string entries are ignored by the mapper), so the reasoning travels with the number.
3. Any other mod's `assets/<modid>/config/vintagee-emc.json` — same format; ship one with your mod, or JSON-patch ours.
4. An `emcValue` attribute on any item or block: `"attributes": { "emcValue": 256 }` (0 = no EMC).
5. **Crafting methods** (recipes rather than values: they never override a base value or a pin, but like any recipe they can make something cheaper than a compatibility file's last-resort value) for machines and processes the mapper can't read: a file in `assets/<modid>/config/vintagee-methods/`, or the same JSON sent from your code over the game's event bus (no reference to Vintage-E needed). Vintage-E ships its own for Butchering's kneading (with A Culinary Artillery), Vintage Engineering's machines (crusher, log splitter, sawmill, metal press, extruder, mixer, kiln, temporal forge, distillation tower, chemical plant, blast furnace, creosote oven), C&N Jewelry's gem cutting and Fields of Salt's evaporation ponds; each loads only with its mod, and steps aside when that mod sends its own. It says what each recipe uses and makes (chances, average amounts, weighted tables, litres, wildcards with `{name}`, alternatives with their own amounts), the tools it wears, and its extra costs (power in your own energy unit, heat, machine time, flat EMC), with numbers that may depend on the variant or be formulas, steps for a process done in turns, and recipes copied from others with `like`; a reader can take the recipes straight from your block attributes or recipe files. A server can change a mod's numbers with its own documents in `ModConfig/vintagee-methods/` (`/emc methods copy <modid>` makes one to edit). [docs/crafting-methods.md](docs/crafting-methods.md) has the format (version 1) and a C# example; `/emc diagnose methodcheck <modid>` checks yours; `/emc methods` lists every method on the server with its costs and switches. The settings `EnergyEmc`, `ChargeMethodEnergy`, `ChargeMethodHeat`, `ChargeMethodWear`, `MethodEmcPerSecond` and `DisabledMethods` control them.
6. `ModConfig/vintagee.json` on the server (or change it in game with `/emc configure`): `BaseValues` and `FixedValues` (code or wildcard → value), `Blacklist`, and settings like `TransitionEmcPerDay`, `InferValuesFromProcessing`, `InferValuesFromCrafting`, `ModRecipesLowerBaseValues` (a cheaper recipe from another mod lowers a value Vintage-E sets itself; on), `LowerBaseMinConfidence` (80: how sure a guessed ingredient must be for that), `UseTraderPrices`, `InferFromVariantSiblings`, `FallbackValue`, `CacheEmcValues`, `DumpValuesOnStart`, `AnnounceInChat`, `DurabilityScalesEmc`, `EstimateFuelAndFood`, `StackDataModes`, `MaxExactKnowledge`, `ProtectContainersWithContents`, `MachineSpeedMultiplier`, `CollectorDarkFactor`, `CollectorsChargePlayers`, `TableUseRange`, `CraftingMethods` (see [Realistic routes](#realistic-routes-the-games-own-crafting-cheaper)), `Expansion` (Project Expansion's tiers; off leaves them out completely, after a restart), `PowerFlowerMultiplier`, `EmcLinkLimitMultiplier`, `CompactSunBonus` (10), `KnowledgeBookConsumed`, `AlchemicalBookCostMultiplier`, `AlchemicalBookInStorms`, `TrinketCostMultiplier`, `DiviningRodListsTop` (how many of the most valuable kinds of block a divining rod lists; 0 = off), `CheckupOnStart` (the doctor's check-up after every mapping), `HostileCreatures` (what the Ignition Ring burns, the Interdiction Torch repels and Archangel's Smite targets), `WatchChangesWorldTime`, `WatchSpeedUp`, `WatchSlowDown`, `StonesQuenchThirst` (with Hydrate or Diedrate installed, whatever feeds you quenches thirst too), `MatterArrowsReturn` and `MatterArrowReturnCost` (matter arrows come back to whoever shot them, for 8 EMC each), and the Repair Talisman's clothing settings (`RepairTalismanRepairsClothing`, `RepairTalismanClothingPercentPerMinute`, `RepairTalismanClothingMinCondition`, `RepairTalismanClothingMaxCondition`, and `RepairTalismanContainers`: the containers it also works in, block codes with wildcards or `*`, empty by default), `Look` / `ProjectESounds` (see below), `FreeIngredients` (no value of their own, free in recipes), `NoTransmute` (keep their value, but can't be burned, learned or created), `GrayList` (no guessed value and not listed as missing, but valued by recipes), `CustomRecipes` (hand-written recipes, `output = ingredients`) and `DisabledCompat` (compatibility files to leave out, by file name).

Keys accept wildcards and an optional type prefix: `"game:rock-*"`, `"item:game:stick"`, `"block:*:log-*"`.

Value files can also hold:

- `litreValues` — liquids in EMC per litre (`"game:waterportion": 1`), converted using each liquid's `itemsPerLitre`;
- `relativeValues` rules (`{ "code": "game:metalbit-*", "of": "game:ingot-*", "ratio": 0.05 }`, the `*` part carried over);
- `defaultValues` — values used only when nothing else could value an item;
- `traderCurrency` — items worth exactly what one unit of trader currency buys;
- `blacklist` and `allow` (exceptions to the blacklist);
- `freeIngredients` — blacklisted (no value of their own) but free when a recipe uses them, like the customized translocator schematic and the illuminal divergence manifold;
- `grayList` — codes or wildcards left out of `/emc missing` and never given a guessed value, valued only by recipes;
- `recipes` — hand-written recipes, one `"output = ingredients"` line each (`"item:mymod:boat = 40 game:plank-* + 8 game:rope"`: a number before a code is how many, wildcards take the cheapest match);
- `variantGuessing` — `copyAcross` and `neverAcross` lists of variant group codes (`"family:group"` limits one to a family, e.g. `"ore:type"`) and `otherGroups` (`"copy"` or `"never"`);
- `fuelReference` — the fuels whose value per degree-second values unvalued fuels;
- `constructions` — things built in stages (`{ "entity": "game:boatconstruction-*", "makes": "item:game:boat-*" }`): the entity's stages are added up for the item;
- `stackData` — code/wildcard → `"item"`, `"full"` or `"itemprice"`, to change the built-in contents mode for a family;
- the philosopher's stone rules (`worldTransmutation`: `swaps` and `variantCycles`).

`/emc dump` (or `DumpValuesOnStart`) writes every value to `emc-values.csv` (with each block/item's name), the blacklist to `emc-blacklisted.csv` and every item that holds things or keeps its material, with its mode and material-specific values, to `emc-contents.csv`, together with **what it was worked out from** (`grid: 1 game:log-placed-oak-ud -> 12 game:plank-oak`, `trader price: …`, `same as its variant …`), which makes it easy to see why something costs what it does.

### Commands

| Command | Who | |
|---|---|---|
| `/emc` | everyone | Your EMC and the held item's value |
| `/emc help` | everyone | Every command with a short description |
| `/emc set <value>` | admin | Pin the held item's value (0 = remove), saved to the config, remaps |
| `/emc clear` | admin | Remove that pin |
| `/emc recalc` | admin | Re-run the mapper |
| `/emc dump` | admin | Write every value, and where it came from, to `VintagestoryData/ModData/vintagee/emc-values.csv` |
| `/emc dump hand` (or `/emc dump <code>`) | admin | Open a window explaining everything that makes up the held item's value (or any block/item's, by code), with the numbers: Klein Star EMC, contents and contents mode, durability, stack size; the value file or setting it comes from, or the recipe with each ingredient's value, the time bonus and what's given back; the other ways of making it; and for something without a value, which ingredients have none and the value loop it's stuck in. Click an item in it to explain that one. Also written to `emc-dump-<item>.txt` |
| **Ctrl+H** | admin | Open the EMC doctor (`/emc diagnose`), or close it; rebindable in Controls. With the mod [Vintage Doctor](https://github.com/Comp-any/Vintage-Doctor) on the server and on your game, the EMC doctor's pages open in its window instead (`/doctor emc`) |
| `/emc diagnose` (or `/emc diagnose hand\|<code>\|<mod id>\|mods\|sporadic\|mapping\|machines\|emccraft`) | admin | Open a window that works out why EMC isn't working and says what to do: a check-up of the whole mapping, then questions (the held item has no value or the wrong one; everything from one mod; values that come and go; nothing at all) whose answers open a report for just that, each problem marked with the fix and the exact code or command to use. Also written to `emc-diagnose.txt` |
| `/emc methods` (or `/emc methods <mod id>\|<method>\|export <mod id>\|copy <mod id>\|reload`) | admin | Other mods' crafting methods in the doctor's window: every method and recipe, what each uses and makes, its extra costs (power, heat, tool wear) and their prices, whether it gives something its value, with switches to turn a method off and fixes for prices. `export` writes what Vintage-E understood to `ModData/vintagee/methods-<modid>.json`; `copy` puts a copy of a mod's methods in `ModConfig/vintagee-methods/`, where it replaces the mod's own and its numbers can be changed; `reload` asks the mods again, reads that folder again and remaps. `/emc diagnose methodcheck <mod id>` is the same for one mod's author, and `/emc diagnose draftmethods <mod id>` drafts a method file from recipe data Vintage-E can't read |
| `/emc loop` | admin | Open a window of the value loops: unvalued items that are each only made from the next, so none can get a value; click an item to see why (also written to `emc-loops.txt`) |
| `/emc notransmute` | admin | Open the list of blocks/items that keep their EMC value but can't be burned, learned or created; `/emc notransmute add\|remove` does the held item |
| `/emc missing` | admin | Open the searchable list of blocks/items without a value, where you can give one or many of them a value, blacklist them, or blacklist a whole mod (also written to `emc-missing.csv`) |
| `/emc blacklist` | admin | Open the same window for everything on the blacklist: give something a value or take it off the blacklist |
| `/emc contents` | admin | Open the list of everything that holds things or keeps its material, and switch how each is transmuted |
| `/emc contents <item\|full\|itemprice\|default>` | admin | Set the held item's contents mode |
| `/emc configure` | admin | Open the settings window (every setting, what it does, an editor for it; long lists and tables are shown 100 lines at a time, with a find box); from chat `/emc configure list` lists them, `/emc configure <setting>` explains one, `/emc configure <setting> <value>` changes it (lists: `add`/`remove`/`clear`; tables: `set <key> <value>`/`remove <key>`/`clear`), `/emc configure <setting> default` resets one, `/emc configure resetall` resets every setting, `/emc configure reload` re-reads the file. Saved and applied straight away |
| `/emc graylist` | admin | Open the gray list: blocks/items left out of `/emc missing` and never given a guessed value, but valued as soon as a recipe makes them (for things nothing makes yet, but a mod might later); `/emc graylist add\|remove` does the held item |
| `/emc compat` | admin | Open the list of compatibility files: whether each one's mod is loaded, whether it's switched off and how many items it valued, with a switch for each (saved as `DisabledCompat`; values are worked out again). `/emc compat disable\|enable <name>` switches one from the console |
| `/emc recipe` | admin | Open the window of hand-written recipes: put the result and its ingredients in the slots (or type the recipe, e.g. `item:mymod:boat = 40 game:plank-* + 8 game:rope`), and edit or remove saved ones. `/emc recipe add\|remove <recipe>` and `/emc recipe list` from chat |
| **Ctrl + K** over a block or item | admin | A small box with its EMC value and switches for the blacklist, the gray list and free ingredients: change any and press **Save**. Works on inventory slots, any window, the handbook's pictures and pages, the block you look at, or the held item. **Unpin** takes a value set by hand off. **Why this value?** opens the `/emc dump` window for it. Change the key in the game's controls |
| `.vintagee` | everyone | This computer's settings: your look (New, Middle, Original or the server's default), whether a new look shows without rejoining, the look hooks, the Watch of Flowing Time's icon (on/off, size, position) and glow (on/off, colour), the EMC display (your EMC on screen with how much it changes a second: on/off, position) and the line on blocks and items saying whether you've learned them |
| `/emc add <amount> [player]` | admin | Add personal EMC to a player (yourself if no name is given) |
| `/emc remove <amount> [player]` | admin | Take personal EMC from a player (never below 0) |
| `/emc setemc <amount> [player]` | admin | Set a player's personal EMC to an exact amount (yourself if no name is given) |
| `/emc learn [hand\|<code>] [player]` | everyone | Learn the held item without burning it: anything the table could burn. Admins: anything, by code too, for any online player |
| `/emc unlearn [hand\|<code>] [player]` | everyone | Forget the held item (or a block or item by code), as the table's Forget does. Admins: for any online player |
| `/emc knows [hand\|<code>] [player]` | everyone | Whether you have learned the held item (or a block or item by code). Admins: any online player |
| `/emc balance [player]` | everyone | Your personal EMC and how many things you have learned. Admins: any online player's |
| `/emc knowledge [player]` | everyone | How many things you have learned and how many are exact versions (against `MaxExactKnowledge`). Admins: any online player |
| `/emc forgetall <player>` | admin | Forget everything a player has learned. Asks you to run it a second time within 30 seconds first; can't be undone |
| `/emc fuels` | everyone | The fuels an Energy Collector's fuel slot upgrades, cheapest first, with their values and what each step costs |
| `/emc setowner <player>` | admin | Give the Power Flower or EMC Link you're looking at to an online player |
| `/emc yes` / `/emc no` | admin | Answer what Vintage-E asked in chat. For now that is one question: with the mod Storage Tweaks installed, whether to put the Alchemical Chest on that mod's list of containers (see below) |

#### Storage Tweaks

The mod [Storage Tweaks](https://mods.vintagestory.at/storagetweaks) has a "store nearby" button that puts what you carry into nearby containers that already hold the same thing. It only uses containers on its own list, and the Alchemical Chest isn't on it. When Vintage-E finds that mod, an admin who joins is asked in chat:

- `/emc yes` puts the chest on that mod's list (the `AdditionalContainerWhitelist` setting in `ModConfig/storagetweaks-server.json`) and has the mod build its list again, so it works at once with no restart. Vintage-E checks again at every start and adds it back if it is missing.
- `/emc no` leaves it alone, and the question isn't asked again. `/emc yes` still works later.

The answer is the setting `StorageTweaksContainers` (`Ask`, `Yes`, `No`) in `ModConfig/vintagee.json`. Only the Alchemical Chest is offered: what goes into a Transmutation Table, a condenser or a matter furnace is used up there. To take the chest off again, remove `vintagee:alchemicalchest*` from that mod's settings file and set `StorageTweaksContainers` to `No`.

## Recipes

| Makes | Pattern (top / middle / bottom) | Key |
|---|---|---|
| 1× Philosopher's Stone | `CGC / GTG / CGC` | C = Copper ingot, G = Gold ingot, T = Temporal gear |
| 1× Transmutation Table | `RSR / SPS / RSR` | R = Any rock block, S = Any stone, P = Philosopher's Stone (kept, as in every recipe that uses it) |
| 1× Transmutation Tablet | `·D· / DTD / ·D·` | D = Dark Matter, T = Transmutation Table |
| 1× Arcane Tablet | `·R· / RTR / ·R·` | R = Red Matter, T = Transmutation Tablet |
| 1× Alchemical Coal | shapeless: 1× Philosopher's Stone + 4× Charcoal | |
| 1× Alchemical Coal | shapeless: 1× Philosopher's Stone + 2× Coke | |
| 1× Mobius Fuel | shapeless: 1× Philosopher's Stone + 4× Alchemical Coal | |
| 1× Aeternalis Fuel | shapeless: 1× Philosopher's Stone + 4× Mobius Fuel | |
| 4× Charcoal | shapeless: 1× Philosopher's Stone + 1× Alchemical Coal | |
| 4× Alchemical Coal | shapeless: 1× Philosopher's Stone + 1× Mobius Fuel | |
| 4× Mobius Fuel | shapeless: 1× Philosopher's Stone + 1× Aeternalis Fuel | |
| 1× Iron ingot | shapeless: 1× Philosopher's Stone + 2× Copper ingot | |
| 1× Silver ingot | shapeless: 1× Philosopher's Stone + 2× Iron ingot | |
| 1× Gold ingot | shapeless: 1× Philosopher's Stone + 4× Silver ingot | |
| 2× Copper ingot | shapeless: 1× Philosopher's Stone + 1× Iron ingot | |
| 2× Iron ingot | shapeless: 1× Philosopher's Stone + 1× Silver ingot | |
| 4× Silver ingot | shapeless: 1× Philosopher's Stone + 1× Gold ingot | |
| 1× Diamond (rough) | shapeless: 1× Philosopher's Stone + 4× Emerald (rough) | |
| 4× Emerald (rough) | shapeless: 1× Philosopher's Stone + 1× Diamond (rough) | |
| 1× Dark Matter | `AAA / ATA / AAA` | A = Aeternalis Fuel, T = Temporal gear |
| 1× Red Matter | `AAA / DDD / AAA` | A = Aeternalis Fuel, D = Dark Matter |
| 1× Dark Matter Block | `DD / DD` | D = Dark Matter |
| 1× Red Matter Block | `RR / RR` | R = Red Matter |
| 4× Dark Matter | `B` | B = Dark Matter Block |
| 4× Red Matter | `B` | B = Red Matter Block |
| 1× Dark Matter Pickaxe | `MMM / ·S· / ·S·` | M = Dark Matter, S = Stick |
| 1× Red Matter Pickaxe | `RRR / ·T· / ·D·` | R = Red Matter, T = Dark Matter Pickaxe, D = Dark Matter |
| 1× Dark Matter Shovel | `·M· / ·S· / ·S·` | M = Dark Matter, S = Stick |
| 1× Red Matter Shovel | `·R· / ·T· / ·D·` | R = Red Matter, T = Dark Matter Shovel, D = Dark Matter |
| 1× Dark Matter Axe | `MM· / MS· / ·S·` | M = Dark Matter, S = Stick |
| 1× Red Matter Axe | `RR· / RT· / ·D·` | R = Red Matter, T = Dark Matter Axe, D = Dark Matter |
| 1× Dark Matter Sword | `·M· / ·M· / ·S·` | M = Dark Matter, S = Stick |
| 1× Red Matter Sword | `·R· / ·T· / ·D·` | R = Red Matter, T = Dark Matter Sword, D = Dark Matter |
| 1× Dark Matter Hoe | `MM· / ·S· / ·S·` | M = Dark Matter, S = Stick |
| 1× Red Matter Hoe | `RR· / ·T· / ·D·` | R = Red Matter, T = Dark Matter Hoe, D = Dark Matter |
| 1× Dark Matter Sledgehammer | `MMM / MSM / ·S·` | M = Dark Matter, S = Stick |
| 1× Red Matter Sledgehammer | `RRR / RTR / ·D·` | R = Red Matter, T = Dark Matter Sledgehammer, D = Dark Matter |
| 1× Dark Matter Knife | `M / S` | M = Dark Matter, S = Stick |
| 1× Dark Matter Saw | `MMS` | |
| 1× Dark Matter Chisel | `M· / ·S` | |
| 1× Dark Matter Scythe | `MMM / ··S / ·S·` | |
| 1× Dark Matter Prospecting Pick | `MM / ·S` | |
| 1× Dark Matter Smithing Hammer | `MM / MS` | |
| 1× Dark Matter Spear | `··M / ·S· / S··` | |
| 1× Dark Matter Bow | `·MT / M·T / ·MT` | T = Flax Twine |
| 1× Red Matter version of each | `·R· / RTR / ·D·` | R = Red Matter, T = the dark matter tool, D = Dark Matter |
| 1× Energy Collector MK1 | `GGG / AOA / III` | G = Any glass block, A = Alchemical Coal, O = Gold ingot, I = Iron ingot |
| 1× Energy Collector MK2 | `GDG / GCG / GGG` | G = Any glass block, D = Dark Matter, C = Energy Collector MK1 |
| 1× Energy Collector MK3 | `GRG / GCG / GGG` | G = Any glass block, R = Red Matter, C = Energy Collector MK2 |
| 1× Energy Collector MK4 to MK16 | `GMG / GCG / GGG` | G = Any glass block, M = that tier's matter (MK16: a Final Star Shard), C = the collector one tier below |
| 1× Anti-Matter Relay MK4 to MK16 | `OMO / MXM / OMO` | O = Obsidian, M = that tier's matter (MK16: a Final Star Shard), X = the relay one tier below |
| 1× Magenta to Fading Matter | `AAA / PPP / AAA` | A = Aeternalis Fuel, P = the matter one tier below (magenta: red matter) |
| 1× Final Star Shard | `SSS / SGS / SSS` | S = Colossal Star Omega, G = 8 Temporal gears |
| 1× Magnum Star Ein | shapeless: 4× Klein Star Omega | (and each star after it: 4× the one before; their EMC is kept) |
| 1× Energy Condenser MK1 | `IGI / GDG / IGI` | I = Iron ingot, G = Gold ingot, D = Dark Matter |
| 1× Energy Condenser MK2 | `RDR / DCD / RDR` | R = Red Matter, D = Dark Matter, C = Energy Condenser MK1 |

The ProjectE items (Klein stars, rings, gadgets, armour, chest, bags, furnaces, relays, pedestal…) are all crafting-grid recipes too; look them up in the in-game handbook (they're listed in [`assets/vintagee/recipes/grid/projecte.json`](assets/vintagee/recipes/grid/projecte.json)).

Players' EMC and knowledge are saved on the player, so they persist across sessions and deaths.

### Realistic routes (the game's own crafting, cheaper)

Next to the grid recipes above, these use the game's own systems and cost less. The server setting `CraftingMethods` in `ModConfig/vintagee.json` picks `Both` (default), `Grid` or `Realistic`; EMC values follow the cheapest route that's on. A restart applies a change.

| Makes | How |
|---|---|
| 1× Mobius Fuel | Heat 4 Alchemical Coal to 900°C (firepit or forge, no crucible; no philosopher's stone needed) |
| 1× Aeternalis Fuel | Heat 4 Mobius Fuel to 1100°C |
| 1× Dark Matter | Heat 6 Aeternalis Fuel to 1250°C |
| 1× Red Matter | Heat 3 Dark Matter to 1450°C (burn an alchemical fuel to get that hot) |
| 1× Philosopher's Stone | Heat a Temporal Gear to 1100°C |
| 48× Medium Covalence Dust | Grind an Iron Ingot in the quern |
| 48× High Covalence Dust | Grind a Rough Diamond in the quern |
| 40× Low Covalence Dust | Charcoal Powder in 1 L of water, sealed in a barrel for a day |
| 1× Iron Band | Smith one Iron Ingot on the anvil |

## Installing

See [CHANGELOG.md](CHANGELOG.md) (also shown on each [release](https://github.com/Comp-any/Vintage-E/releases)) for what changed in each version.

Download `vintagee_<version>.zip` from the [latest release](https://github.com/Comp-any/Vintage-E/releases/latest) and drop it (still zipped) into your `Mods` folder. It's needed on both the server and the clients. Every version's zip is also kept in [`dist/`](dist/).

## Building from source

You need the **.NET 10 SDK** and a Vintage Story 1.22 install.

```bash
export VINTAGE_STORY=/path/to/vintagestory      # folder containing VintagestoryAPI.dll
./build/package.sh                               # or build\package.ps1 on Windows
```

That validates the assets, builds `VintageE.dll` and writes `release/vintagee_<version>.zip`. `tools/gen_textures.py` regenerates all textures (they're original pixel art), `tools/gen_newlook.py` regenerates the New look's models and textures, `tools/gen_mattertools.py` and `tools/gen_sledgehammer.py` regenerate the tool definitions and the sledgehammer model, and `tools/validate_assets.py` cross-checks textures, shapes, recipe codes, class names and lang keys.

### Testing on a real server

The **Test on a real server** workflow (Actions tab → Run workflow) downloads the Vintage Story server (1.22.7 unless you pick another), compiles the mod against the game's own DLLs, starts a fresh world with the mod (and, if you ask, other Mod DB mods or the most-downloaded ones) and runs the mod's self-test: several hundred checks of machines, chutes, trinkets, commands, the doctor and values, built with real blocks on the real server. It pushes the results to a branch (`ci-analysis` unless you name another): `selftest.txt`, `emc-values.csv` (every value and where it came from), `emc-missing.csv`, the doctor's reports, the mod's log lines, and short summaries of the vanilla tool settings used while developing.

### Source layout

| Folder | |
|---|---|
| `src/Emc` | The automatic EMC mapper: `ConversionCollector` (finds recipes), `EmcSolver` (propagates values), `EmcMapper` (ties it together), `EmcRegistry` (runtime lookup + network sync) |
| `src/Transmutation` | Table/tablet GUI and server logic, philosopher's stone world rules |
| `src/Items`, `src/Blocks` | Philosopher's stone, tablet, matter-tool behaviour, collectors, condensers; `TrinketEffects` (rings, stones, amulets), `ParityHelpers` (fire, weather, area tool actions, the extra-function and charge interfaces), `GemArmor` (gem armour, server and client) |
| `src/Commands` | `/emc` |
| `src/Diagnostics` | The EMC doctor (`/emc diagnose`), the self-test and the benchmarks |
| `src/Gui` | The windows: the doctor, settings, missing items, contents modes, recipes, the gem filter, the matter furnace |
| `src/Assets` | The `Look` and `ProjectESounds` settings (`ProjectELook`, `PESounds`) |
| `assets/vintagee` | Item/block types, recipes, shapes, textures, lang, default EMC values; `textures/projecte` and `sounds/projecte` are ProjectE's, copied by `tools/import_projecte_assets.py` |

## Credits

Inspired by ProjectE by sinkillerj and contributors (and Equivalent Exchange 2 by x3n0ph0b3 before it). This is an independent reimplementation for Vintage Story; no code was copied. The Klein Star textures, and the textures and sounds behind the `Look` = `Original` and `ProjectESounds` settings, are ProjectE's own artwork and sounds, used under its MIT licence (see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)); the MK4–MK16 tiers follow Project Expansion by DonovanDMC, whose star, collector, relay, matter, EMC Link, Compact Sun, Matter Upgrader and book textures and Power Flower model are used under its MIT licence too; ProjectE in turn credits x3n0ph0b3 for allowing the use of EE2's assets. The matter tools, and the New look's models, use Vintage Story's own models and textures by reference (nothing from the game is included in this mod).
