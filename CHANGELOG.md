# Changelog

All notable changes to Vintage-E. Each GitHub release uses its section from this file as its release notes.

## 1.29.22 — 2027-01-02

### Fixed
- **Starting a world with many mods took longer than it should, every time.** Vintage-E saves the EMC values it has worked out and uses them again at the next start when nothing that affects them has changed. With some sets of mods it never did, and worked everything out again at every start. The game numbers its item tags ("any log", "any knife") while it loads, and with enough mods the numbers come out differently each time; Vintage-E took that for changed recipes. It now goes by the tags' names.
  - The first start after this update still works everything out once.

### Changed
- When the saved values can't be used, the log says what changed: the mods, the settings, other mods' crafting methods, the items or the recipes.

### Good to know
- EMC values are the same as in 1.29.21.

## 1.29.21 — 2026-12-29

### Fixed
- **The compatibility window's round marks** (○ for a file that is switched off, ● for one in use) are written as `o` and `*` where the game's font on your computer doesn't have them. Until now they were empty boxes there, on some Linux and macOS computers; Vintage-E's other windows have swapped such symbols since 1.26.3.

### Good to know
- Nothing else has changed, and EMC values are the same as in 1.29.20. Not seen in a real game: tests run on a server, which draws no windows.

## 1.29.20 — 2026-12-27

### Fixed
- **`CraftingMethods: Grid` didn't really turn off the anvil and the barrel.** With the server's setting on Grid, the iron band could still be made on an anvil and low covalence dust in a barrel: the two recipes were only marked as off, and the anvil and the barrel don't go by that mark. On Grid they are now taken off the anvil's and the barrel's lists, so the anvil no longer offers the band and the barrel no longer makes the dust. Smelting, the quern and the Realistic setting already worked. With the default, Both, nothing changes.
  - Why it mattered: on Grid the iron band is valued by its grid recipe, which costs far more than the one ingot the anvil takes, so the anvil gave EMC away.

### Good to know
- On a server set to Grid, a half-made iron band left on an anvil can't be finished any more.
- EMC values are the same as in 1.29.19, on every setting.
- Tested on a server by asking the game's own anvil which recipes an iron ingot has, and by going through the barrel's list. Not seen in a real game: on Grid, after a restart, an iron ingot on the anvil shouldn't offer the iron band, and charcoal powder with water shouldn't turn into covalence dust in a sealed barrel.

## 1.29.19 — 2026-12-26

### Changed
- **For Vintage Story 1.22.8.** Nothing in the mod has changed since 1.29.18: this version is there so the Mod DB can list it for 1.22.8. It still works on 1.22.0 and later.

## 1.29.18 — 2026-12-17

A look for bugs through 1.29.17: the Ever-full Quiver, the Ever-full Pouch, the restocking and the bag slots, held against the game's own code (the bow, the slots, the bags). Four things were found and fixed; none had been reported.

### Fixed
- **A single arrow in the quiver was shot and never made again.** The game's bow takes the whole stack out of a slot that holds one arrow, and an empty slot says nothing of what it held. A slot is now never kept at fewer than two: put one thing in and a second is made at once, so there is always one left to copy. Things that don't stack stay one, and can't be kept stocked.
- **A stack swapped for a smaller one of the same kind was filled up to the old amount.** A slot kept at 64 arrows went on being kept at 64 when ten of the same arrows were put in its place with one click, or a whole quiver was swapped for another, and 54 were bought unasked. A slot now goes by the stack itself: another stack starts again at what it holds.
- **Now and then nothing was made although the EMC covered it.** The count of what your EMC covers and the paying round in different ways, so the paying could refuse the sum. One fewer is now tried.
- **The Ever-full Pouch has its eight slots at once.** Its recipe handed the quiver's data to the pouch, which gave a pouch made from a worn quiver four slots for the first second. The recipe no longer does; a pouch made by 1.29.17 gets its slots as before.

### Changed
- **Texts: a bag has to be empty to be crafted with.** The game lets no ordinary slot, the crafting grid's included, take a bag that holds something, so "upgrading keeps what's inside" (the Alchemical Bags, and 1.29.17's pouch) promised something that can't happen. The tooltips and the handbook now say "empty it first".

### Good to know
- Still not seen in a game by the author's assistant: how the two look, the slot colours, and a bow drawing from the quiver. The server test now also checks that the game read each one's own model from the item file; a server keeps no textures or inventory placements, so those are only checked to exist.

## 1.29.17 — 2026-12-17

Two bags that never run out: the Ever-full Quiver for arrows and the Ever-full Pouch for anything.

**About 1.29.16:** it was taken down for a few hours while a crash was looked into (the game closing on a shift-click from the creative inventory). The crash was not Vintage-E's. It comes from a world that was last played with another mod which adds bag slots, opened without that mod, and nothing in Vintage-E had to change for it.

### Added
- **Ever-full Quiver.** The game's quiver in four dark matter. Worn in a bag slot it has four slots, shown in purple, that take arrows. Put arrows in one and the slot is kept at the most it has held: each arrow a bow takes is made again for its EMC value, from your own EMC and the Klein Stars you carry. The bow needs nothing: it takes arrows from bags as it always did, so bows from other mods that do the same work too.
- **Ever-full Pouch.** An Ever-full Quiver in four red matter, with what was inside kept. Its eight slots are red and take anything, so any stack can be kept stocked: whatever is used or taken out of it is made again for its EMC value. The right mouse button takes half a stack and leaves the slot stocked.
- **Stopping it:** take the whole stack out. An empty slot is kept at nothing.
- **What it makes:** only things you have learned, and as many as your EMC covers. You are told once when a slot can't be kept stocked (not learned, no EMC value, not enough EMC). Nothing is gained: a thing is made for exactly what burning it gives.
- **Dark and Red Matter Arrows from a quiver:** an arrow that comes back while its slot is full goes back into EMC, since the quiver has already made the one that replaced it. A shot still costs only what coming back costs.
- **Settings:** `QuiversRestock` (on; off makes both plain bags) and `QuiversNeedLearned` (on; off lets them make anything with an EMC value that may be transmuted, as an Energy Condenser does).

### Fixed
- **An Alchemical Bag upgraded after it had been worn kept its old number of slots.** The upgrade keeps what is inside by handing the old bag's data to the new one, and the game makes a worn bag's slots from that data, not from the bag's size: 32 slots in a Dark Matter Alchemical Bag (48) and in a Red Matter one (64). Only a bag that had never been worn got them all. Bags you wear now get their missing slots within a second, with their contents untouched. Found by the new server test, not reported.

### Good to know
- They are ordinary bags in an ordinary bag slot: nothing about how your bag slots are saved changes.
- What a slot is kept at is remembered while the server runs. After a restart a slot is kept at what it holds then.
- Not seen in a game by the author's assistant: how the two look in the hand and on the back, the slot colours, and a bow drawing from the quiver. The server test wears both in the game's own bag inventory and runs every case of the restocking there.

## 1.29.16 — 2026-12-16

A look for bugs through everything added since 1.29.12: Power Flowers on walls, thirst, the names in Vintage Doctor's lines, the matter arrows. The game's own code for placing blocks, the wrench, the bow and its flying arrow was read at 1.22.7 for it, and held up what those features rely on. Five things were found and fixed; none had been reported.

### Fixed
- **Matter arrows: only an arrow that can be picked up comes back.** The game's bow marks the arrow it shoots as one to pick up. A bow from another mod that shoots extra arrows it never took from your inventory marks them otherwise, and those would have come back as real arrows.
- **Thirst: the stones' amounts follow the size of a full thirst bar.** They were written for Hydrate or Diedrate's usual 1,500: start 100 below full, 200 at a time. On a server that sets a much smaller bar a stone would never have started. They are now a fifteenth and two fifteenths of whatever the bar is.
- **Thirst in a single-player game:** the server side and your own game are two threads of one program, and both asked what the thirst mod looks like through one shared note that could be read half-written. It is written in one go now.
- **A value's confidence could differ from one start to the next.** Where several recipes make the same thing for the same cost, the score followed whichever of them the mapper happened to meet first. A forge has a recipe for each kind of cobblestone, all at 42 EMC, and scored 80 or 100 depending on that, with the matter furnaces following it; with other mods an item could gain or lose its "An estimate" line that way. The surest of such recipes now counts, as with the choices inside one slot since 1.29.15. No EMC value changes.
- **Vintage Doctor's window:** links listed with commas between them (a row of names) came out with the first as a button and the rest as words. A link after a comma is a button again, like the rest of its row.

### For the test server
- New checks for the comma rows, a small thirst bar, an arrow that isn't one to pick up, and the forge's score.

## 1.29.15 — 2026-12-16

A player asked what goes with the matter bows.

### Added
- **Dark Matter Arrows and Red Matter Arrows.** They are the game's own kind of arrow, so they work in the matter bows and in every bow that shoots the game's arrows.
  - **Stronger:** they add 3.5 (dark) and 4.5 (red) to the bow's damage. A steel arrow, the best in the game, adds 2.5. A Red Matter Bow with a Red Matter Arrow does 11.5.
  - **They never break.** A steel arrow breaks on 7 hits in 100.
  - **They come back.** A second after an arrow comes to rest it goes back into the inventory of whoever shot it, for 8 EMC. If it never comes to rest it comes back 8 seconds after the shot. Without the EMC, without room for it, or if you have left, it stays where it landed and can be picked up like any arrow.
  - **Recipes:** one dark matter over a stick over a feather makes eight Dark Matter Arrows; one red matter over eight Dark Matter Arrows makes eight Red Matter Arrows. Their EMC values come from that.
  - They are in Vintage-E's creative tab and the handbook, and are stored like the game's arrows (quivers take them).
  - Settings: `MatterArrowsReturn` (on) and `MatterArrowReturnCost` (8; 0 is free).

### Changed
- **Confidence:** where one ingredient slot of a recipe takes any of several things that cost the same, the surest of them now counts for the score (the first in the list did). No EMC value changes.

### For the test server
- New checks: the arrows as the game's bow reads them, the flying arrow found the way the bow finds it, their recipes and values, the coming back with a stand-in wallet and inventory in every case, and a real flying arrow with nobody behind it.
- The test run now also saves the game's own arrow files (`path:arrow` in `tools/ci_grep.txt`).

## 1.29.14 — 2026-12-15

### Fixed
- **In Vintage Doctor's window, lines of the EMC doctor had lost the name they were about.** The check-up's "Mod coverage" listed its mods as ": 6 of 54 valued (11.1%)", with no mod named, and other lines that name a mod or an item the same way lost it too. Vintage-E writes such a name as a link inside the sentence; Vintage Doctor's window takes every button out of its line, shows it under the line, and its **Buttons** switch can hide them all, so the name went with the button. A link that is part of a sentence now leaves its words in the line, and its button comes after the line as before. Vintage-E's own doctor window was never affected.

### For the test server
- New checks: how a link inside a sentence, after a sentence, after a colon and in a row of links is handed to Vintage Doctor; and every page of the doctor as Vintage Doctor shows it with its buttons hidden, where no line may be left starting with the mark that came after a name.

## 1.29.13 — 2026-12-15

Two things players asked for.

### Added
- **Power Flowers go on walls and ceilings.** A flower's base plate goes against the side you place it on: the ground as before, a wall, or a ceiling. A wrench (left-click) moves the plate of a flower that is already placed to another side, keeping its owner and what it holds.
  - It is still the same block, so flowers already placed stay as they are, and nothing changes in recipes, the Matter Upgrader, values or what you have learned.
  - A **Compact Sun** now counts when it is against the flower's base plate: under a flower on the ground, as before, above one on a ceiling, behind one on a wall. The flower's tooltip says which block its plate is against.
  - The doctor's machines page says when a Compact Sun is beside a flower but not against its plate, and how to turn the flower.
- **Thirst, with the mod Hydrate or Diedrate.** Whatever of Vintage-E's feeds you now quenches your thirst too, when that mod is on the server:
  - the **Body Stone** and **Life Stone**: up to 200 points every 2 seconds once you are 100 below full, for 0.5 EMC a point, the same as food;
  - a **pedestal** holding one: 25 points a second for players within 6 blocks, free;
  - the **gem chestplate**: a tenth of a full bar at a time, free.
  - The new setting `StonesQuenchThirst` (on) turns it off. Without a thirst mod nothing changes.
  - The check-up says whether it works: that the stones quench thirst, that the setting is off, that thirst is switched off in that mod, or that the mod has changed and Vintage-E can't find its thirst any more (with what to report).
  - Vintage-E doesn't use that mod's files: it finds the thirst on the player by name. Written against Hydrate or Diedrate 2.5.12.

### For the test server
- New checks: where a flower's plate goes for each side clicked, the model's turn for all six sides (through the game's own mesh maths), the wrench, saving and reading back, and the Compact Sun on every side; thirst on a stand-in, and on Hydrate or Diedrate's own thirst when the test runs with that mod.

## 1.29.12 — 2026-12-05

A look through everything that changed since 1.26.10 (decimal EMC, the EMC display and the learned line, Project Expansion's tiers, Power Flowers, EMC Links, the books, "Burn what I mine", the Storm Collector and the fuels, other mods' crafting methods, how sure a value is). This is what it found.

### Fixed
- **A setting's own entries no longer come back, and one list no longer grows.** Three settings come with entries: `HostileCreatures` (ten creatures), `CollectorFuels` (the fuels a collector upgrades) and `TransitionEmcPerDay` (the drying bonus). The game's settings loader adds what the file says to those entries instead of putting it in their place, so:
  - `HostileCreatures` got its ten entries again at every start of the server, and the file grew by ten lines each time. A file that already grew is tidied the next time the server starts.
  - An entry you took out was back after a restart: a creature the Ignition Ring, the Interdiction Torch and the Archangel's Smite should leave alone, a fuel a collector shouldn't make, the drying bonus. The drying bonus was also back in every recalculation of the values that runs in the background, even before a restart.
  - All three are now read as the file has them. **If you took an entry out before and it came back, take it out once more**: it stays out now. A settings file that doesn't mention them still gets the entries they come with.
  - 1.29.4 noticed the growing in `CollectorFuels` and stopped it there by dropping doubles; the cause was still in.
- **A lens charge's blast starts in the block it hit** (Destruction Catalyst, Hyperkinetic Lens). It started where the charge was at that moment, which is the air next to the block when the hit comes from above, the east or the south. The game's blast loses strength on its way out of the block it starts in, so the blast reached about a block less far than from the other three sides, and the smallest charge (radius 4) shot at the ground broke nothing at all when the ground was gravel, though the EMC was paid. Blasts are the same from every side now; from above they dig about a block deeper than before.
- **An Alchemical Book's place named with `<` or `>`** ("<base>") made the game log its error about formatting tags each time chat was drawn after teleporting there: the line "Teleported to ..." went to chat with the name as typed. The name is written out safely there now. The book's window always showed it right.
- The Gem of Eternal Density (carried or in an Alchemical Chest) makes nothing when its target's value is too small to count, instead of making it for nothing. No value in the game or in a known mod is that small; a guard, not something that happened.

### For the test server
- The check that the 1.28.0 texts are there no longer writes 24 format errors into the test server's log (it asked for texts with places without filling them).
- The lens check lands on gravel that the test puts there, so it proves the fix above in every run. Until now it failed whenever the test site happened to be gravel.
- New checks save and read the settings again, through the game's own loader too: no list or table grows, an entry taken out stays out, a grown file is tidied, a file without them gets the entries they come with, and the copy the background mapping works on is the same. They also cover every list a later version gives entries of its own.

## 1.29.11 — 2026-12-05

### Fixed
- **Vintage-E's texts no longer make the game log errors about formatting tags** (reported through Vintage Doctor 1.12.1: "vintagee:diag-compat-disabled-fix: <name> is opened and never closed"). The game reads chat, tooltips, the handbook and its own command help as formatted text, where anything between `<` and `>` is a tag. Vintage-E wrote the part of a command you fill in that way (`/emc compat enable <name>`, `/emc set <value>`), so the game took it for a tag that is never closed and wrote "Found closing tag ... but <name> should be closed first" to the log each time it drew such a text. The text was usually still shown.
  - Such a part is now written `‹name›` (single angle quotes) everywhere: in 28 texts of the doctor, the settings and the commands, in the list `/emc help` prints, and in the descriptions of `/emc compat` and `/emc methods`. Those two descriptions are the likeliest source of the errors in the report: the game shows them itself, in `/help emc` and in its command handbook, without making them safe first.
  - What stands in for an address, a user folder or a player id in a log line the doctor quotes is written the same way (`‹address›`, `‹user›`, `‹id›`).
  - In Vintage-E's own windows a font that lacks `‹ ›` shows `<` and `>` instead. Those windows draw text as it is, so nothing reads them as tags there.
  - A chat message that quotes an error ("that failed (...)") is made safe for chat first.
- Nothing else changes: no values, no blocks, no settings. The commands are typed as before, without the marks around the part you fill in.

### For anyone changing texts
- A placeholder in a text is `‹name›`, never `<name>`. `tools/validate_assets.py` now reads every text the way the game does and refuses a tag the game doesn't know, a tag left open, and a `<` or `>` in a command's description or usage line. The self-test checks the same with the game's own reader, on every text and on the help the game builds for `/emc`.

## 1.29.10 — 2026-12-04

### Fixed
- **The Alchemical Chest turns a lock toward you when you place it** (a player reported it "always facing north"). In the New look the chest has a lock and a gem on two opposite sides and a lid that is longer one way, and it always stood the same way round. Placed from its east or west it now stands a quarter turned.
  - **A chest that is already standing can be turned with a wrench**: left-click it with the game's wrench (a right-click opens the chest). It turns where it stands, with everything in it.
  - Chests placed before this version stand as they did. A turned chest is still the same block (`vintagee:alchemicalchest`), so nothing changes in saved worlds, recipes or lists of codes.
  - In the Middle and Original looks the chest is a cube with four sides alike, so there is nothing to see there.
- **Every other block was gone through for a front**, since the same could have been true of them: none has one. The collectors, relay, condenser, compact sun, interdiction torch, nova explosive, pedestals, transmutation table and power flower look the same from all four sides; the matter furnace is a ring of stones. Nothing else needed turning.
- **Two models had small parts in the wrong place**, found on the way (New look):
  - The Energy Collector and the Storm Collector showed one of the four prongs that hold the crystal. The other three sat inside the crystal. There is one outside each corner now.
  - Two of the Dark Matter Pedestal's four corner studs hung over the edge of the dish. All four sit the same way in from the rim now.

## 1.29.9 — 2026-12-04

### Added
- **The mod Storage Tweaks can fill the Alchemical Chest with its "store nearby" button** (a player found it worked with every storage but the chest). That mod only uses containers on its own list, and the chest isn't on it. Vintage-E doesn't change another mod's settings by itself, so it asks:
  - When Vintage-E finds Storage Tweaks and the chest isn't on its list, **an admin who joins is asked in chat** (in single player: you). The server's log has the question too, and the console can answer.
  - **`/emc yes`** puts the chest on that mod's list and has the mod build its list again. **It works at once: no restart.** (Storage Tweaks has no command for reading its settings again; Vintage-E calls the part of it that builds the list.) The reply says so, or says to restart if a later version of that mod can't be asked to rebuild.
  - **`/emc no`** leaves it alone and **the question is never asked again**. `/emc yes` still works if you change your mind.
  - The answer is the new setting `StorageTweaksContainers` (`Ask`, `Yes`, `No`; also in `/emc configure`). With `Yes`, Vintage-E checks at every start and adds the chest back if it is missing.
  - Only the Alchemical Chest is offered. The Transmutation Table, condensers, EMC Link and matter furnaces are never put on that list: what goes into them is used up.
  - If that mod's own `ContainerBlacklist` excludes the chest, the reply says so. If a future version of it is built differently, Vintage-E touches nothing and tells the admin the line to add by hand.

## 1.29.8 — 2026-12-04

### Added
- **The learned line on items is in colour** (asked for by a player): "Learned for transmutation" is green, "Not learned for transmutation yet" is red. The words are the same as before, so the colour is never the only sign.
  - To have the line without colour, switch off **In colour: green when learned, red when not** in Vintage-E's settings for this computer (type `.vintagee` in chat), under the switch for the line itself.

## 1.29.7 — 2026-11-29

How sure each value is.

### Added
- **Every value has a confidence from 0 to 100.**
  - A value from a file, or one worked out from recipes and such values, is certain.
  - A guess scores by how it was guessed: a ratio rule 85, a value or compatibility file's default 80, the same thing in another look 80, a trader's price 75, another mod's version of a base-game thing 60, a value worked out backwards from what something makes 50, the middle value of other variants 40, a fuel or food estimate 30, the server's fallback value 10.
  - Something made by a recipe scores what its least sure ingredient scores, so a guess deep down a chain shows in everything built on it, and Vintage-E remembers which guess that is.
- **Tooltips say when a value is an estimate** (confidence below 50): "An estimate: this value rests on a guess".
- **The doctor:**
  - an item's report gives its confidence and, when it isn't certain, the least sure thing it rests on;
  - a new page, `/emc diagnose confidence`, lists the guesses the most estimates rest on, with a trace and a set-value button for each and a copy button for the whole list (for a mod's author, or a compatibility file), and the check-up points to it when one guess holds up many values;
  - the free-EMC check says, for each recipe, whether it rests on a guess (probably that guess is too low) or on values worth trusting (a real way to make EMC).
- `emc-values.csv` has a `confidence` column.

### Changed
- **`ModRecipesLowerBaseValues` goes by confidence instead of refusing every guess.** A guessed ingredient counts when it's at least as sure as the new setting `LowerBaseMinConfidence` (80): hand-written ratio rules and value or compatibility files' defaults count; trader prices, copies from other variants, estimates, values worked out backwards and recipe loops still don't. 101 counts no guess at all, as in 1.29.6.

## 1.29.6 — 2026-11-29

Other mods' recipes count first.

### Changed
- **A cheaper recipe from another mod now lowers a value Vintage-E sets itself.** With Vintage Engineering, its temporal forge makes a temporal gear from a steel gear for about 625, so the gear is worth that instead of 4,096, and burning gears made that way no longer makes EMC. The same goes for any of Vintage-E's own base values that another mod's recipe or crafting method makes for less.
  - The base game's own recipes never do it (Vintage-E's values are pegged against them), so a world without other mods keeps every value.
  - Only recipes whose ingredients are valued forwards from real recipes and base values count. One that rests anywhere down its chain on a guessed value, on a value worked out backwards (from what something makes: that's a floor, not a price), on a value the solver settled to break a recipe loop, or on the item itself doesn't, and no value falls below a thousandth of its base value. Without these, Wildcraft priced vinegar at a hundredth of its value, Butchering the bone at a third and Coinage the copper ingot at nothing. In the 50-mod test no value moves; with Vintage Engineering the temporal gear (4,096 → 578), charcoal (32 → 16, and Vintage-E's fuels and matter made from it with it) and, with Fields of Salt, salt (4 → 2) do.
  - Values the server sets (`BaseValues`, `FixedValues`), an item's own `emcValue` and another mod's value file never change.
  - The new setting `ModRecipesLowerBaseValues` (on) switches it off. The item's report says which recipe lowered it and what its base value was.
- **A mod's own crafting methods come before Vintage-E's file for it.** When a mod Vintage-E ships a method file for (Vintage Engineering, C&N Jewelry, Fields of Salt, Butchering) sends its own, from a file or from its code, Vintage-E's steps aside, whatever the methods are called, and the doctor says so. Before, the two could clash and the mod's own could be the one left out.

## 1.29.5 — 2026-11-29

Values for other mods' own crafting methods.

### Added
- **Vintage Engineering:** its machines' recipes are read, so its gears, rods, wires, screws, plates, concrete, industrial glass, temporal steel, creosote, oil products and plastics get values.
  - Covers the crusher, log splitter, sawmill, metal press, extruder, mixer, electric kiln, temporal forge, distillation tower, chemical plant, blast furnace and creosote oven.
  - The sawmill's blades, the press's molds and the extruder's dies wear by 1 a craft, and that share of the tool is counted.
  - Its power is priced very low (0.00005 EMC a unit): its solar panels and kinetic converter make power for free, so a priced power would let its big machines turn free power into EMC. A server can set its own price with `EnergyEmc`.
  - Crude oil, which is pumped from wells, gets 32 EMC a litre (like the game's tar), so the oil chain has something to start from.
  - A machine with several outputs shares its cost by amount (litres or count), with heavy oil and lubricant counting double, so the chemical plant's cracking (heavy oil and water into more litres of lighter oils) doesn't make EMC.
  - With it, items reach 97% valued (from 65%). Its temporal forge makes temporal gears (worth 4,096) from a steel gear for about 625, and its creosote oven makes 2 charcoal from one log: the doctor's free-EMC check lists both.
- **C&N Jewelry:** gem cutting is read, so cut gems are valued from the rough gem they're cut from. Its recipes for gems another mod adds (Geology, Salt and Sands) wait for that mod.
- **Fields of Salt:** the evaporation pond is listed as a way to make salt. Salt keeps its base value.
- The server test can pick mods by Mod DB tag, leave some out and skip a first batch, retries a failed mod download, and uses a mod's newest 1.22 release when it has none marked for the exact game version.

### Changed
- **Crafting method files: two inputs with the same name are linked**, as in the game's own recipes. They take the same variant (the sand and the gravel of one rock), so a copy is made only for the variants both have. Before, such a recipe was left out.
- **A recipe whose allowed variants nothing loaded has** (another mod's gems or metals) counts as a recipe for a mod that isn't loaded, as the game quietly skips it, instead of a warning in the check-up.

## 1.29.4 — 2026-11-28

Project Expansion's fuel tiers, a Storm Collector, and "Burn what I mine" for the matter tools' area actions.

### Added
- **Magenta to White Fuel, and their blocks** (Project Expansion's 11 fuel tiers after aeternalis).
  - Each is 4 of the fuel before it with the philosopher's stone, which you keep; magenta is made from aeternalis.
  - Each burns at 1,600 °C (the hottest the game's fuels go) for 4 times as long as the one before. In a forge it lasts 4 times longer again each tier.
  - 9 make a block, and a block breaks back into 9.
  - An Energy Collector's fuel slot upgrades fuel through them, paying the difference in value from its EMC. A server's saved fuel list gets them added after aeternalis automatically, once.
  - They come with the `Expansion` setting, as the other Project Expansion tiers do.
- **The Storm Collector MK1 to MK3**: EMC from the weather instead of the sun.
  - Up to 8 / 24 / 80 EMC a second in full rain or snow, if it can see the sky, and three times that in a thunderstorm.
  - 40 / 120 / 400 a second more during a temporal storm, wherever it stands.
  - 4,000 / 12,000 / 40,000 EMC at once when lightning strikes it. It carries the game's own lightning-rod behaviour, so it draws the strikes around it; lightning still hurts anyone standing close.
  - It stores what it makes, feeds condensers, relays, furnaces and EMC Links next to it, and gives its EMC with sneak + right-click (empty hand or a Klein star), as a collector does.
  - Recipe: an Energy Collector MK1 with the game's lightning rod above it, a temporal gear below and glass around it. MK2 and MK3 are made with dark and red matter as collectors are, and the Matter Upgrader works on it.
  - The doctor's machines page shows what it's getting from the weather and says when something above it stops the rain.

### Changed
- **"Burn what I mine" now also burns what Vintage-E's own area actions break**: the matter pickaxe's and shovel's ore and gravel veins, clearing logs and leaves, the shovel's and hammer's flat digging, and the Destruction Catalyst. These break blocks without the game's break events, so before this their drops landed as usual.
- **The server test's furnace checks** don't fail on a busy server any more. The furnaces tick on real time, so a few seconds the server spends on other checks come as one long tick that burns a whole piece of fuel, and their 4 charcoal could run out. They now get a full stack, and the heating check judges the hottest the furnace got during the wait. (Earlier notes blamed rain; the game's firepits don't react to rain at all.)

### Fixed
- **`CollectorFuels` in the server's config no longer grows each restart.** The game's config loader adds a saved list to the default one rather than replacing it, so every fuel was listed once more each time the server loaded and saved the file. Each fuel is now kept once, and the repeats already in a config are removed when it loads.

## 1.29.3 — 2026-11-28

Project Expansion's books, and its Alchemical Collection as a switch on the tablet.

### Added
- **The Knowledge Sharing Book.**
  - Sneak + right-click to write everything you've learned into it, then give it to another player. When they right-click it, they learn what's written in it.
  - **It isn't used up**, so it can go from one player to the next. The server setting `KnowledgeBookConsumed` makes reading it use it up, as in Project Expansion.
  - What's written travels in the book itself (compressed), so it works whether or not its writer is in the game. Project Expansion's book only works while its writer is online. Write it again to bring it up to date.
  - **Its tooltip** says who wrote it and how many things are in it, and how many of them you'd learn (or that you know them all already).
  - Exact versions (a filled bucket, a gold shield) count against the reader's limit of exact things learned, as usual. Past it, they're left out, and the reader and the tooltip say how many.
  - Recipe (Project Expansion's): violet matter, a book, and 8 temporal gears in place of each nether star. While Project Expansion's tiers are off, red matter takes the violet matter's place, so the book is always there.
- **The Basic, Advanced, Master and Arcane Alchemical Books.**
  - Right-click to open a window of places:
    - Type a name and press **Save here** to save where you stand.
    - **Go** to a saved place, paid from your EMC (and Klein stars): Project Expansion's 1,000 EMC a block of distance for the Basic book, 500 for the Advanced, 100 for the Master, nothing for the Arcane.
    - **Back** takes you to where you last went from.
  - The places are listed nearest first, with how far each is and what going costs.
  - The Advanced, Master and Arcane books can be bound to you with sneak + right-click. Your places are then kept with you, not in the book, so all your bound books share them, and only you can use them. Sneak + right-click again to unbind it.
  - They don't work during a temporal storm (the server can allow it), nor between dimensions. Creative players go for free.
  - Recipes (Project Expansion's):
    - **Basic:** high covalence dust, red matter, a book, the philosopher's stone (which you keep) and a temporal gear in place of the ender pearl.
    - **Advanced:** the Basic book between Magnum Star Eins and Omegas.
    - **Master:** the Advanced book between Colossal stars.
    - **Arcane:** the Master book between Final Stars and Final Star Shards.
  - A better book keeps the places of the one it was made from.
  - The Basic book is always there; the others come with the `Expansion` setting, as the stars they're made from do.
- **"Burn what I mine" on the Transmutation Tablet.** A switch under the magnet. While you carry a tablet with it on:
  - What drops from the blocks you break is burned into your EMC and learned. That includes what your matter tools break around the block, and the logs from trees your axe fells.
  - It goes through the magnet's filter (only these, or all except these; with nothing in the filter, everything that has a value). The filter shows when the switch is on, even with no magnet in the tablet.
  - What spills out of a container you break is never burned.
- **Settings:** `KnowledgeBookConsumed` (off), `AlchemicalBookCostMultiplier` (1) and `AlchemicalBookInStorms` (off).
- **The doctor's machines page** says who has "Burn what I mine" on. If the hook that keeps containers' contents safe couldn't be put in place, it says so, with a copy button: the switch then does nothing.
- All three looks:
  - **Middle:** books in Project Expansion's colours.
  - **New:** the Tome of Knowledge's book in the game's purple, green, red, blue and black leather with metal fittings and gems.
  - **Original:** Project Expansion's own sprites.

## 1.29.2 — 2026-11-28

More from Project Expansion: the machines that work for one player.

### Added
- **Power Flowers MK1 to MK16.** A machine named for its shape (a flower of collector cubes on a relay base, Project Expansion's own model), not a plant.
  - It makes EMC every second, day and night, with no sunlight: as much as 18 collectors and 30 relay bonuses of its tier. That's 102 EMC a second at MK1, 1,020 at MK3, and 3.06 billion at MK16.
  - It pays straight into the personal EMC of whoever placed it. While they're away it keeps what it makes and pays it all when they're back. Broken, the block takes what it was keeping with it (and is worth that much more), and pays it to whoever places it next.
  - Recipe (Project Expansion's): two "compressed collectors" (9 collectors of the tier each; Vintage-E has no compressed collector), the tier's EMC Link and 6 relays of the tier. Or the flower before it with 5 relays.
- **EMC Links MK1 to MK16.** They tie their owner's personal EMC to automation:
  - **Making:** right-click one with something you've learned to set what it makes (with a bucket or other liquid container, its liquid). Sneak + right-click with an item changes it; with an empty hand, clears it. It then makes that from your EMC: into the chutes and hoppers that take a condenser's copies, into your hand when you right-click it, or for a liquid into the barrels and other liquid containers next to it.
  - **Burning:** what hoppers and chutes put into it is burned into your EMC and learned, as the transmutation table does.
  - **EMC:** what collectors and relays next to it push in goes to you.
  - **Limits a second (Project Expansion's):** 16^MK EMC taken in, 2^(MK−1) items made and burned, 2^(MK−1) buckets of liquid, 3 input slots a tier. The Final link has no limits.
  - It only works while its owner is in the game. Only its owner (or an admin) can use it.
  - Recipe (Project Expansion's): low, medium and high covalence dust around a transmutation tablet and a condenser MK1 for MK1; then the link before it and the tier's matter (dark, red, magenta… and the Final Star Shard).
- **The Matter Upgrader.** Right-click a collector, relay, Power Flower or EMC Link with it to turn it into the next tier where it stands. What's in it stays: its EMC, its Klein star, its owner. You must have learned the next tier, and you pay the difference in their EMC values. Only a flower's or link's owner can upgrade it. It isn't used up. Recipe: Project Expansion's, with medium covalence dust for Minecraft's lime dye.
- **The Final Star:** 8 Final Power Flowers around 16 temporal gears (Project Expansion uses a dragon egg). It holds no EMC: it's for showing off, and for making Compact Suns.
- **The Compact Sun:** 4 Final Stars and 4 Final Star Shards around yellow matter. Under a Power Flower it makes ×10; on top of an Energy Collector the collector works in full sun all the time, ×10. It warms like a fire and sets alight whatever stands on it.
- **Settings:** `PowerFlowerMultiplier` (1), `EmcLinkLimitMultiplier` (1) and `CompactSunBonus` (10).
- **`/emc setowner <player>`** (admin): gives the flower or link you're looking at to another player.
- **The doctor's machines page** covers flowers and links:
  - who owns it, whether they're in the game, its rate or limits, and the EMC and items waiting;
  - for a link, what it makes and why it can't: nothing set, not learned, too little EMC, or nothing to take it;
  - a collector with a Compact Sun on it.
- MK1–3 and the Matter Upgrader are always there. MK4 and up, the Final Star and the Compact Sun come with the `Expansion` setting, as the other Project Expansion tiers do.
- All three looks:
  - **Middle:** the flower's cubes in the tier's colour; links are dark plates with a chain on the sides and a core on top.
  - **New:** the flower in the game's metals and gems; links have the condenser's model in white marble; the sun is a gold cage round a glowing citrine core; the Final Star has the Gargantuan star's three rings in gold.
  - **Original:** Project Expansion's own textures and model.

### Changed
- The condenser's way of handing copies to chutes is now shared with the EMC Link; it works as before.

## 1.29.1 — 2026-11-28

### Changed
- **The New look's new tiers now look like Vintage Story.** In 1.29.0 the MK4 to MK16 collectors and relays in the New look glowed with brightly coloured matter textures. Now:
  - They glow with the game's own gems, as MK1–3 do with citrine, amethyst and ruby: amethyst (Purple), onyx (Violet), sapphire (Blue), aquamarine (Cyan), emerald (Green), olivine (Lime), citrine (Yellow), topaz (Orange), quartz (White) and diamond (Final).
  - Magenta, Pink and Fading, which have no gem of their colour in the game, glow with their matter.
  - Their matter, matter blocks and relay cores are drawn in the same dark, muted, veined style as the New look's dark and red matter.
  - The Final tier's fittings are gold.
  - **The bigger stars can be told apart.** They had the Klein stars' model with only a few pixels of different metal. Now, as in Project Expansion's own sprites, they have rings around them: one silver ring for Magnum, two gold rings for Colossal, and a three-ring electrum setting for Gargantuan. The tier still shows in the gem, as with the Klein stars.
  - Nothing changes in the Middle or Original looks.

## 1.29.0 — 2026-11-28

Project Expansion's tiers (a ProjectE add-on for Minecraft), with Vintage-E's own numbers and recipes.

### Added
- **Energy Collectors and Anti-Matter Relays MK4 to MK16**: Magenta, Pink, Purple, Violet, Blue, Cyan, Green, Lime, Yellow, Orange, White, Fading and Final.
  - They continue MK1–3's numbers, so every two tiers is ×10. Collectors make 120 EMC a second at MK4, up to 120 million at MK16, and keep 1,500 seconds of it as MK3 does.
  - Relays add 30 EMC a second at MK4 (up to 30 million) and pass on 1,920 a second (up to 1.92 billion), and hold as much as MK3's do for their rate.
  - Everything else works as for MK1–3: the Klein star slot, the fuel slot, the burn slot, sneak + right-click to take the EMC.
  - A collector is the one before it in glass with one of its tier's matter; a relay is the one before it with 4 of that matter and 4 obsidian. These are MK2's and MK3's own recipes.
- **Magenta to Fading Matter, and their blocks.** Each matter is 3 of the one before between 6 aeternalis fuel, as red matter is, and 4 make a block.
- **The Final Star Shard**, the Final tier's matter: 8 Colossal Star Omegas around 8 temporal gears. Project Expansion uses a nether star, which Vintage Story doesn't have.
- **Magnum, Colossal and Gargantuan stars, Ein to Omega**: 18 stars from 204.8 million to 3.5 quintillion EMC. A Magnum Star Ein is 4 Klein Star Omegas, and each star after it is 4 of the one before. They keep their EMC when crafted, work everywhere Klein stars do, and can be worn in the emblem slot.
- All of them have names, handbook pages, Vintage-E's creative tab, and all three looks:
  - **Middle:** Vintage-E's own textures in each tier's colour.
  - **New:** the MK1–3 models with the game's metals and each tier's matter.
  - **Original:** Project Expansion's own textures.
  - **Stars** use Project Expansion's star art in every look, as the Klein stars use ProjectE's (MIT; see THIRD-PARTY-NOTICES.md).
- **The server setting `Expansion`** (on by default). Off, none of these blocks, items, recipes or handbook pages exist on the server at all: they're taken out before the game reads them.
  - It takes effect after a restart.
  - It's meant to be decided before any are made. Switching it off in a world that already has them loses those blocks and items.
  - The doctor's machines page (`/emc diagnose machines`) says whether the tiers are on, and warns if the setting was changed since the server started.

Not yet: the Final Star (Project Expansion's star that never runs out). Its recipe needs Final Power Flowers, which are a later step.

## 1.28.0 — 2026-11-28

Three quality-of-life features from Project Expansion (a ProjectE add-on for Minecraft).

### Added
- **The EMC display: your EMC on screen**, with how much it changed a second over the last ten seconds (+12.5 EMC/s after burning, a falling number while you spend). It stays hidden while you have no EMC, so it doesn't get in the way of players who don't use it. Switch it off, or move it to another corner or edge (with an offset), in the new EMC column of the `.vintagee` window. It's on by default, in the top left. It shows the balance the server already sends your game, so it costs the server nothing.
- **"Learned for transmutation" / "Not learned for transmutation yet" on items.** Every block and item with an EMC value now says, under its value, whether you have learned it. For things learned as an exact version (a filled container, a lantern of a particular metal, a clutter type) it asks about that version, the same entry burning it would add. It can be switched off in `.vintagee`.
- **New commands:**
  - `/emc balance [player]`: your EMC and how many things you have learned.
  - `/emc knows [hand|<code>] [player]`: whether you have learned the held item, or a block or item by code.
  - `/emc knowledge [player]`: how many things you have learned, and how many of those are exact versions (the ones `MaxExactKnowledge` limits).
  - `/emc unlearn [hand|<code>] [player]`: forget one thing, as the table's Forget does.
  - `/emc fuels`: the fuels an Energy Collector's fuel slot upgrades, cheapest first, with their values and what each step costs.
  - `/emc forgetall <player>` (admins): forget everything a player has learned. It can't be undone, so it asks you to type it again within 30 seconds first, and tells the player.
  - Everyone can use these on themselves. Another player, or `/emc learn` with a code, needs admin rights, as `/emc add` does. A player whose knowledge an admin changes is told so in chat.

### Changed
- `/emc learn` takes a block or item code and a player for admins, `/emc learn [hand|<code>] [player]`, so an admin can teach something without holding it, and from the console. Players still learn what they hold, with the same checks as the table's Learn slot.

## 1.27.1 — 2026-11-28

### Fixed
- **No EMC total can overflow.** Since 1.27.0 totals stop at the largest number they can hold (about 79 octillion EMC) instead of overflowing, but two sums divided a total by an item's value, and a total divided by a value as small as 0.0001 overflows long before the total does. Making things at the table counted how many you could afford that way, so with a balance past about 7.9 septillion it would have failed instead of working. A condenser counted how many items fit in its store the same way. Both now stop at the largest count instead. Nobody can reach these amounts with today's tiers; it is fixed before the planned higher tiers.

## 1.27.0 — 2026-11-28

### Changed
- **EMC totals are kept exactly, however large they get.** A player's balance, what a Klein star holds, the Gem of Eternal Density's store and the stores of Energy Collectors, Antimatter Relays and Energy Condensers were kept as a `double` (a floating-point number), which keeps only about 15 to 16 digits. Item values have up to four decimals, so once a total passed about a hundred billion its fractions began to round away, and past a quadrillion burning something worth 0.05 added nothing and something worth 0.09 added 0.125. They are now kept as a `decimal`: exact to 0.0001 up to about 7.9 × 10²⁴ (7.9 septillion), with whole EMC up to 7.9 × 10²⁸. The largest planned Klein star, 3.5 quintillion, fits a million times over.
  - **Nothing changes for small totals**, and nothing is shown differently: totals still show two decimals (three below 1), cut off rather than rounded.
  - **A total past the largest number stops there** instead of wrapping round or breaking the save.
  - A player's game is sent the exact balance as well.
  - Item values themselves (the table of what things are worth) are unchanged.

### Worlds from before
- **Nothing to do.** A world from an older version loads with every balance, star and machine store as it was. Each total is saved twice: as before, and as the exact number beside it, added the first time it changes.
- **Going back to an older version still works.** It reads the totals as before (rounded to what a double holds). If it changes one, coming back to 1.27.0 or newer takes the older version's number, so nothing it did is lost.
- A setting that worked out to NaN (not a number) or an infinity can no longer get into a machine's store: it now adds nothing. Since 1.21.1 such a store was put right when it was loaded; now it can't happen at all.

## 1.26.10 — 2026-11-26

### Fixed
- **Things you burned and learned that never showed up in the table or a tablet** (reported by a player who burned 100 to 150 clutter blocks and found none of them in any tablet). Since 1.17.24 Vintage-E hid a learned version of a "typed" block or item unless it matched one in the game's creative inventory exactly, taking anything else for a type the game no longer has. The creative inventory only shows a selection, so this hid real things. The burn gave its EMC and the thing was learned; it just was never offered and couldn't be made.
  - **Clutter picked up in survival, all of it.** The game marks a clutter block that was picked up, and the clutter in the creative inventory has no such mark.
  - **Craftable versions the creative inventory doesn't list:** 195 in the base game. 182 lantern versions (a large copper lantern with a silver lining, for one), wood-and-metal shields of very aged wood (8), the five figureheads.
  - **Nothing was lost.** What was learned that way is offered again as soon as the server runs this version. It doesn't have to be burned again.
  - The check is now only made where a missing type really leaves a broken block (clutter, bookshelves, tapestries, typed chests, fruit tree cuttings), and only about the type. A clutter type or tapestry pattern from a removed mod is still not offered.
  - Picked-up clutter and the same clutter from the creative inventory (or learned with the Tome of Knowledge) are one entry now, not two.
  - Clutter made from EMC carries the game's picked-up mark: it stacks with clutter you picked up, and once placed it can be broken and picked up again without glue.
- **The doctor's page about a player: "has learned what you hold"** asked for the plain block or item only, so for clutter, filled containers and other things learned as an exact version it always said "hasn't learned". It now asks the way the table learns. Its "teach it to them" button is no longer offered for a block that is nothing without its type: it taught the typeless block, which the table can never offer.

### Added
- **The doctor's page about a player says when things they learned aren't offered by the table**: how many, why (a version the game no longer has, a block learned without its type, gone with a removed mod, no value any more), and which, with the copy button. Before, the page only gave the number learned, so a fault like this one couldn't be seen from it.

## 1.26.9 — 2026-11-26

### Changed
- **One copy button per finding inside Vintage Doctor, not two.** Vintage Doctor 1.7.0 and newer puts its own **Copy this for a report** on every finding, so the EMC doctor's pages shown in its window no longer carry Vintage-E's **Copy this warning** / **Copy this problem** / **Copy this** as well. Nothing changes in Vintage-E's own doctor window (without Vintage Doctor, or with it on one side only), or with a Vintage Doctor older than 1.7.0: those still get Vintage-E's buttons.
  - It goes by the Vintage Doctor on the player's own game, since that is the window the page is shown in.
  - A player without Vintage Doctor who types `/doctor emc` on a server that has 1.7.0 or newer gets the page in chat, and it no longer says each finding twice.

## 1.26.8 — 2026-11-26

### Added
- **Shift-click an item to burn it.** While the Transmutation Table's or a tablet's window is open, a shift-click on an item in your hotbar or backpack burns the whole stack, the same as dropping it on Burn: you get its EMC and learn it.
  - Only what can burn. Anything without a value, anything the server doesn't allow to be transmuted, and anything in the list below moves the way a shift-click always moves it.
  - Not burned by a shift-click, because one is too easily made: a **Klein star** (drop it on Burn to burn it with what it holds), a **Transmutation or Arcane Tablet**, a **bag in one of the four bag slots**, and a **bag or crate with things in it**. A bowl of honey or a bucket of water does burn, since those are valued together with what is in them.
  - With **Ctrl or Alt** held as well, a shift-click is the game's own, so a stack can still be moved without closing the window.
  - Needs 1.26.8 on the server too. On a server with an older Vintage-E a shift-click stays the game's.
  - To switch it off, set `"ShiftClickBurns": false` in `vintagee-client.json` in the game's ModConfig folder (the game then isn't touched for it at all).
- The Help text of the table says so, and the doctor's "Your game" check now also lists another mod hooked into the game's slot click, since that mod and Vintage-E then decide together what a shift-click does.

### For modders
- How it works: the Burn slot isn't a real slot, so the game's shift-click (which looks for a slot to put the stack in) never came its way. The player's game catches the click before the game acts on it (a Harmony prefix on `GuiElementItemSlotGridBase.SlotClick`) and asks the server to burn what is in that slot. Nothing moves on the player's side, and the server checks the slot and the stack by its own rules, so a refusal changes nothing anywhere.

## 1.26.7 — 2026-11-25

### Added
- **A copy button under each of the doctor's findings.** Open a warning or a problem in the EMC doctor (or a note with something behind it) and there is now **Copy this warning**, **Copy this problem** or **Copy this**. It puts that one finding on the clipboard, ready to paste into a bug report or a message to a mod's author: the Vintage-E and game versions, the page it is from, and the finding with its details and advice, items by name and code. It works in Vintage-E's own doctor window and, handed over through Vintage Doctor's API, in Vintage Doctor's. *Copy this report* still copies the whole page.

### Fixed
- **Vintage Doctor listed one of Vintage-E's texts as having a formatting tag out of place** (`loop-header`: "A -> B", where the game reads the `>` as the end of a tag). Nothing showed that text any more, so it is gone, and the mod's own asset check now refuses a text with a `>` or `<` that isn't part of a tag.

## 1.26.6 — 2026-11-23

### Fixed
- **Emc Craft filled the grid for some recipes and nothing came out, or something else did.** It now asks the game's own recipe matching, before filling and before taking any EMC, whether the grid would make what you clicked:
  - **The same things can be another recipe depending on where they lie.** A knife above a bear pelt is the game's fur boots; dividing the pelt (for its head) may lie any way round, so Emc Craft now lays it out another way that the game reads as the pelt recipe.
  - **Recipes that need a filled bucket or bowl** (dough, an oil lamp from olive oil): Emc Craft can't fill containers and put an empty one in. It now says so and fills nothing. For the oil lamp it used to pick the olive oil recipe over the rendered fat one, because an empty bowl costs less than the fat; it now takes the recipe it can actually fill.
  - **Tools too weak for the recipe.** Breaking an anvil into ingots takes a lot of durability off the chisel (600 for a copper anvil, 1,000 for a tin bronze one, more for the better ones), and the game refuses a chisel that hasn't got that much left. Emc Craft now only makes a tool tough enough, passes over a carried tool too worn for the recipe (and makes one from EMC instead), and says so when nothing you've learned will do.
  - Anything else the game wouldn't make from the fill is refused with a message naming what the grid would make instead. The handbook's Emc Craft button says "(by hand only)" for these.

### Looked into: "making the long bow stave (saw + 2 logs) makes boards instead"
- This is the game, with or without Vintage-E (checked on 1.22.7). The raw long bow stave needs the saw on top and two logs under it **in one column**, and only **oak, maple or walnut** logs. The game's "saw + log = boards" recipe adds up equal stacks, so it also takes a saw with two logs: laid out any other way, or with any other wood, the three make 12 boards. A matter saw behaves exactly like the game's saw here, and Emc Craft's fill for the bow stave makes the bow stave.

## 1.26.5 — 2026-11-22

### Fixed
- **A Transmutation Tablet opened the Arcane Tablet's window when an Arcane Tablet was anywhere in the inventory.** The window looked at everything you carry, so a plain tablet got the "Arcane Tablet" title and the Emc Craft button. It now goes by the tablet you right-clicked. The Emc Craft key and sneak + right-click with the Arcane Tablet work as before.
- **The tablet window stays with the tablet it was opened from.** The hotbar's selection can move while the window is open, and the window then showed and changed the magnet and filter of whichever tablet the selection was on (or the first one in the inventory). It now remembers the slot it was opened from, on your side and on the server, until it closes. If that slot no longer holds a tablet, it goes by the tablet in your hand, then the first one you carry, as before. Opened with the key, the window is for the tablet in your hand, or the first one you carry.

## 1.26.4 — 2026-11-22

### Changed
- **The table and tablet window always opens without the long explanations.** Click **Help** to read them; they stay until you close the window, and the next time it opens they are folded away again. 1.26.3 showed them by itself whenever the window fitted on the screen with them and remembered the button's choice, which is gone: the `TabletHelp` setting in `ModConfig/vintagee-client.json` is no longer used.

### Fixed
- **Putting a Black Hole Band or Void Ring in the tablet hid the explanations.** The magnet adds the filter's row, the window no longer fitted with the explanations, and 1.26.3 folded them away by itself. They now only change when you click Help.

## 1.26.3 — 2026-11-22

### Changed
- **The Transmutation Table and Tablet window fits the screen.** With everything in it the tablet's window was taller than many screens (a 1440-pixel one at a GUI scale of 1.4, a 1080-pixel one at anything above 1.0), and its bottom rows ended up under the hotbar or off the screen. Now:
  - The long explanations (burning, learning and charging; the clicks; the magnet) are only shown when the whole window fits with them. Otherwise they fold away behind a new **Help** button under the EMC: hover over it to read them, click it to put them back.
  - The Help button's choice is remembered for your computer (`TabletHelp` in `ModConfig/vintagee-client.json`: Auto, On or Off).
  - If the window still doesn't fit, the grid of known items shows fewer rows (down to three); the pages make up for it.
- **The tablet's magnet filter is only shown with a magnet in the tablet.** Without one, the "Pull: only these" button and the row of filter slots had nothing to act on; now there is just the magnet's slot. Put a Black Hole Band or Void Ring in and the filter appears, as you left it.

### Fixed
- **The Arcane Tablet's window was titled "Transmutation Tablet".** It says Arcane Tablet now.
- **White boxes left of the doctor's cards**, and in other places where a window used a symbol (arrows, ✓ ⚠, the small triangles on things that open). On Linux and macOS the game draws a character its font doesn't have as an empty box; Windows fills it in from another font, which is why it went unnoticed. The triangle on a doctor card is drawn now, and in the doctor and report windows every symbol the font on your computer can't draw is swapped for a plain one that says the same ("->", "OK", "!"). Where the font has them, nothing changes. The Philosopher's Stone's description says "sand to gravel and back" instead of using a two-way arrow.

## 1.26.2 — 2026-11-22

### Fixed
- **Matter tools didn't work in many recipes** (a Dark Matter Smithing Hammer with an iron plate: no output, though the game's own hammer worked). After a recipe's tool is found to fit, the game asks a second question: has it as much durability left as the recipe takes from it? A matter tool has the game's default durability of 1, which it never loses, so every recipe that takes more than 1 from its tool refused it (the pulverizer's toggle takes 10 from the hammer, the Archimedes screw 20). A tool that never wears now always has enough. This goes for every matter tool, in the inventory's grid and in the Arcane Tablet's.
- **Emc Craft in a paused handbook showed an empty grid.** In single player the handbook pauses the game while it is open (its Pause game button), and a paused game does nothing with the request: the grid stayed empty until the handbook was closed. A crafting window can't work in a paused game, so the Arcane Tablet's crafting window now keeps the game running while it is open, and the game is paused again when the window closes with the handbook still open. Only the handbook's pause is undone, never the Esc menu's.
- **The arrow in the Arcane Tablet's crafting window was an empty box** on computers whose game font has no "→". It is drawn now.
- **Emc Craft priced each use of a matter tool at the whole tool**, as if the craft broke it, when comparing the recipes for an item. A matter tool's use costs nothing.

## 1.26.1 — 2026-11-22

### Fixed
- **The doctor counted other mods' log lines as Vintage-E's.** Any warning or error that named Vintage-E was listed as a "Vintage-E error or warning line", whoever wrote it. With Vintage WoW installed, its two warnings about failing to patch Vintage-E's trinket class showed up that way, as a warning on Vintage-E's check-up. The doctor now reads who wrote each line: another mod's lines are listed apart, as that mod's own and not a warning, and only Vintage-E's own lines count. That particular line also gets its meaning: the other mod asked to patch a method through a class that only inherits it (the Evertide Amulet from the trinket class), which is refused; nothing in Vintage-E is changed or broken by it. The same goes for the server log.

## 1.26.0 — 2026-11-21

### Added
- **With the mod Vintage Doctor installed, the EMC doctor lives in its window.** [Vintage Doctor](https://github.com/Comp-any/Vintage-Doctor) (1.2.0 or newer) is a doctor for the whole game and every mod: crashes, the log, mods that didn't start, lag, the Mods folder. Two windows that look alike and check half the same things are one too many, so when the server and your own game both have it, **Ctrl+H** and `/emc diagnose` open Vintage Doctor at its page for EMC ("Something is wrong with EMC values (Vintage-E)", or `/doctor emc`). Every page of the EMC doctor is there, with the same fix buttons: why an item has no value, the trace, the checks, machines, Emc Craft, crafting methods, what changed. From a server console, `/doctor emc mods`, `/doctor emc item game:ingot-copper` and so on work like their `/emc diagnose` forms.
- **What Vintage Doctor already checks for every mod is left to it** in that case: Vintage-E's lines in the logs, what other mods did at start-up, keys that clash, and who else patches the game's code. The EMC pages link to its pages for those.
- **A card on Vintage Doctor's check-up** says how the EMC values are doing (how many were worked out, how many things are worth fixing) and leads to the EMC pages, and **its page about any item or block** says what the thing is worth in EMC, with a link to where the value comes from or why it has none.

### Unchanged
- **Without Vintage Doctor nothing changes.** The EMC doctor's own window, its key and `/emc diagnose` work as before. The same goes when only one side has Vintage Doctor: a player without it on a server with it still gets Vintage-E's own window.
- No EMC value changes.

## 1.25.4 — 2026-11-21

### Added
- **The Ancient Armory notice, for a player's own computer.** 1.25.3 covers a server where Ancient Armory's items didn't load. The same broken zip on a Linux or macOS player's computer, on a server where Ancient Armory did load, leaves that player's game without the mod's looks, names and claymore swing. The game makes a swing's hit on the player's own computer at a frame of that animation, so there a claymore may not hit: Ancient Armory's and the matter claymores alike. The player's game now checks its own copy a few seconds after joining and says so in that player's chat, with the mod, its file, the reason and the fix. Nothing is said where the copy loaded, and nothing twice: if the server has none of the mod's items either, only the server's line is shown.

## 1.25.3 — 2026-11-21

### Added
- **A chat line when Ancient Armory is installed but none of its items loaded.** The Ancient Armory Fork's download is a zip whose paths are written with backslashes, which only Windows reads as folders. On a Linux or macOS server the game still lists the mod as loaded and shows no error, but none of its items exist. The matter claymores are there all the same and can't be made, which looks like a Vintage-E fault. Vintage-E now checks for this when the server starts and says so: in the server log, and in chat to each player who joins. Admins are told the mod, its file, the reason and how to fix it (unzip it on Windows and zip it again with 7-Zip, or ask the mod's author for a corrected file); other players get a short line naming the mod, unless the server has switched Vintage-E's chat lines off. Where Ancient Armory loads properly, or isn't installed, nothing is said.

## 1.25.2 — 2026-11-21

A check of the whole mod for bugs and for things that could clash with other mods or with the game. Nothing here changes an EMC value.

### Fixed
- **The Mind Stone charged EMC to cool you down.** In the game a body warmer than normal does no harm: it is what keeps the cold off for a while after a fire or the sun. The stone pulled that warmth back to 37 °C and charged 1 EMC a second for it, for as long as you stayed warm. It now only warms you when you are colder than normal, and reads "normal" from the game instead of assuming 37 °C.
- **Swiftwolf's speed undid other changes to your move speed.** The ring wrote its own number back every half second and put the old one back when switched off, so a speed set by an admin, by the game when your game mode changes, or by another mod was undone. It now notices a number that isn't its own: a speed set anew becomes the one it multiplies, a speed another mod adds on top is left alone, and at switch-off it only undoes its own change.
- **The tablet key (K) was taken from every other mod.** Without a tablet it still used up the key press and answered "You don't carry a Transmutation Tablet." It now does nothing without a tablet, so another mod's K works. The admin keys (Ctrl + K, Ctrl + H) do the same for players who aren't admins.
- **The gem helmet's night vision turned a stronger one down.** It set the strength to 0.8 every frame; it now only raises it.
- **Nine of Vintage-E's item and block classes had plain names** ("ItemKleinStar", "ItemPhilosophersStone", "BlockEmcMachine"...). The game keeps one list of class names for all mods, and a second mod using the same name takes it over without a warning, which would have broken either mod's items. They all carry Vintage-E's name now. Worlds and items are unaffected.
- **The realistic routes could write over another mod's.** The patches that let the temporal gear smelt and iron ingots and rough diamonds grind used "add", which replaces a smelting or grinding table that is already there: with a mod that adds its own entries to the same files, one mod's were lost. They use "addmerge" now, which adds to the table.
- **Flight, speed and the gem leggings' stats stayed on a player who left.** They are saved with the player, so on a server that later ran without Vintage-E the player kept flying, fast and jumping high. They are taken off when a player leaves and put back half a second after they join.
- **An error in one of Vintage-E's ticks went straight to the game.** The game runs a mod's own tick listeners without catching their errors (it does catch a block's), so one could stop the server or a player's game. The tablet's magnet, the watch's time speed and the windows' updates are now wrapped, and so are the delayed calls and every packet handler: an error is written to the log (the first three in full, then one in 200) and the game carries on.

## 1.25.1 — 2026-11-21

### Fixed
- **Matter claymores without Ancient Armory's animations** swing like the game's falx instead of doing nothing. A claymore's swing deals its damage at a frame of its animation; if Ancient Armory's animations aren't there (its files didn't load, which happens with the Ancient Armory Fork's zip on Linux servers), the swing never reached that frame and left-click did no damage. Where Ancient Armory loads properly, nothing changes.

## 1.25.0 — 2026-11-21

### Added
- **Dark and Red Matter Claymores, with Ancient Armory.** Only when Ancient Armory or its fork (Ancient Armory Fork) is installed; without either they don't exist. They use the game's own claymore model in dark or red matter, and swing two-handed with Ancient Armory's claymore animations. They hit as much harder than Ancient Armory's steel claymore (7.5) as the matter swords hit harder than a steel sword: **11.4** (dark) and **15.7** (red), reach 2.9. They never wear out, and right-click strikes hostile creatures around you like the matter swords. Crafting: Ancient Armory's claymore with 2 dark matter makes the dark one; the dark one with 2 red matter makes the red one. With Quivers and Sheaths they go in its sword sheaths.

## 1.24.6 — 2026-11-21

### Added
- **Quivers and Sheaths:** the dark and red matter spears now go in its javelin quivers too. Without Quivers and Sheaths this changes nothing.

## 1.24.5 — 2026-11-21

### Added
- **Quivers and Sheaths support.** With that mod installed, the dark and red matter swords go in its sword sheaths, the matter knives in its knife sheaths and the matter bows in its bow holders; the matter axes and pickaxes, the Katar and the Morning Star already fitted its tool sheath. A sheathed weapon shows Quivers and Sheaths' own hilt, in black bronze for dark matter and copper for red matter, and the bows use its recurve bow look. Without Quivers and Sheaths this changes nothing. (The matter spears don't go in its javelin quivers, as the game's own spears don't.)

## 1.24.4 — 2026-11-21

### Fixed
- **Arcane Tablet: recipes that need a tool (chisel, hammer, saw, knife…) didn't work with Emc Craft.** The game marks a tool a recipe keeps in a way Emc Craft didn't read (1.22's "not consumed"; the old "is a tool" flag isn't even sent to your game). So the handbook's Emc Craft button and the window treated the tool as an ingredient to use up: it had to be learned, the one you carry wasn't used, and the whole tool was priced instead of its wear, with the tool shown in red as unlearned. Tools are now recognised however the recipe marks them: the one you carry is used, a missing one is made from EMC and burned back when you close the window, and only its wear counts. Catalysts a recipe keeps are handled the same way.

## 1.24.3 — 2026-11-16

### Fixed
- **XSkills' Steeplechaser (and any other mod's step height) stopped working with 1.24.0.** The gem leggings' step assist set your step height fifty times a second, gem leggings worn or not, back to what it was when you joined. It now only raises the step height while the step assist is on, and when it goes off only puts back its own change.

## 1.24.2 — 2026-11-15

### Added
- **The Repair Talisman can work in ordinary containers**: chests, storage vessels, crates and other mods' storage blocks. In a container the server allows, it repairs everything stored with it, the way it does in the Alchemical Chest (1 durability a second on tools, weapons and armour; clothing at the Repair Talisman's clothing settings). **Off by default:** until the server names containers, the talisman works as before (carried, in an Alchemical Chest, on a pedestal). The new setting `RepairTalismanContainers` takes block codes with wildcards, or `*` for every container, e.g. `/emc configure RepairTalismanContainers add game:chest-*` and `... add game:storagevessel-*` (also in the `/emc configure` window). It finds the containers holding a talisman by looking through the loaded chunks every 10 seconds, so a talisman just put in starts within 10 seconds; with the setting empty nothing is looked at. A container's contents are only repaired while its chunk is loaded.

## 1.24.1 — 2026-11-13

Fixes from a bug hunt through 1.23.1 and 1.24.0. EMC values are the same as in 1.24.0.

### Changed
- **Default keys.** The extra function is now **B** (was G, the game's "sit down"), gem leggings step assist **N** (was X, the game's "swap hands") and gem helmet night vision **Shift + N** (was Shift + X). Keys you set yourself in the controls settings are kept. The two gem armour keys now do nothing unless the piece is worn: before, they took the key from everyone and answered "you aren't wearing..." on every press.
- **Philosopher's Stone:** turning a block into one worth more EMC costs the difference from your EMC (rock → halite is 19 EMC a block, sand → gravel 1). The other way round stays free, as does any change between blocks of the same value.

### Fixed
- **Free EMC from the Philosopher's Stone:** rock (1 EMC) could be turned into halite (20 EMC) and sand into gravel for nothing, up to a 9-wide cube a click, and then burned.
- **Free EMC from the Mercurial Eye** on servers with `TrinketCostMultiplier` below 1: the eye charged the discounted price for the more valuable block but refunded the full difference when swapping back. The multiplier no longer discounts the block's own EMC (it never goes below 1 for the eye).
- **Clothes from an Energy Condenser came out worn:** warm clothing copied by a condenser had no condition, so the game gave it a random one of 0 to 40% the first time it was put on, though it was paid for as new. They now come out at 100%, as from the table.
- **Explosions reaching into land claims:** a Hyperkinetic or Catalytic Lens charge (radius up to 16) and the Nova Catalyst and Cataclysm (radius 6 and 11) only checked the claim of the block they went off at, so one next to someone's claim broke into it. Like the game's bombs, they now need building rights in every claim the blast would reach; otherwise the charge fizzles (its EMC comes back) and the Nova block goes out and stays where it is.
- **Shots nobody fired** (a pedestal's arrows, or a shot whose shooter has logged off) could change blocks inside any land claim. They now only change unclaimed land.
- **Pedestals did nothing inside any claim:** a Harvest Goddess Band or Zero Ring on a pedestal skipped every claimed block, its owner's too. A pedestal now works on unclaimed land and inside the claim it stands in (and others of the same owner), and still leaves other people's claims alone.
- **Fire handling after switching worlds:** the game's fire block was remembered from the first world opened; in another world opened without restarting the game, a switched-off Ignition Ring could remove (and lighting could place) whatever block had that number there.
- **Collector fuels a server added** (`CollectorFuels`) couldn't be put into a collector by hand: the client only knew the default list. The list is now sent to clients.
- **Transmutation Table window:** it closed at 10 blocks whatever the server's `TableUseRange` was, and walking past the server's range dropped the session, leaving the window open with every click refused. The window now closes just past the server's range and the session is kept while the table stands.
- **`TrinketCostMultiplier` 0** (free trinkets) showed as 1 on clients, so tooltips and the "not enough EMC" checks were wrong there.
- **`CollectorsChargePlayers` off** only stopped collectors: an Anti-Matter Relay still handed its EMC to players. It now covers relays too.
- **Shots lost to a server hang:** a lens charge, amulet shot, fireball or arrow in the air when the server hung for more than 8 seconds ran out of time at once and did nothing. A long tick now counts as a quarter of a second for a shot. (This is also why the self-test's lens and fireball checks had failed on every test run since 1.23.0: its own first tick had grown past 8 seconds.)
- **Self-test:** the water shot's rain check is not judged in a test world too dry for rain to be brought (each run is a new world).
- **Rain that didn't stop (or start):** a lava or water shot into the sky picked its weather by half-hour looks, and could land between two of them in a passing shower (or a gap in the rain). The time it lands on is now checked every two minutes, to twenty minutes on.
- **`build/package.sh` failed** on a clean checkout: `tools/validate_assets.py` took seven made-up codes in the self-test and two event names for missing lang keys.

## 1.24.0 — 2026-11-13

### Added
More of ProjectE, read from its source (1.21.1 branch). What is still different, and why, is listed in the README under [Differences from ProjectE](README.md#differences-from-projecte).
- **Ignition Ring:** switched off, it puts out fire right around you; right-click a block lights it like a firestarter (firepits, torches, anything that burns). The Ring of Arcana does the same with Ignition on.
- **Ring of Arcana:** the new **extra-function key** (G) lays a wall of fire across where you face (30 blocks to each side, 5 up and down, 3 deep) with Ignition on; the fire-projectile key takes turns between the shots of the effects that are on: a **snowball** (Zero: knocks back, puts out fire), a fireball (Ignition), lightning (Swiftwolf).
- **Swiftwolf's Rending Gale:** on a pedestal it calls **lightning** on every creature within 10 blocks but players and pets, every 3.5 seconds (was 4 damage a second to hostile ones). Its lightning shot brings **3 more bolts in a thunderstorm**, and aimed at the sky while it rains it **starts a thunderstorm**.
- **Archangel's Smite:** switched on in its tool modes, it **keeps firing** from anywhere in your inventory (five arrows a second, an arrow's EMC each, off again when you run out). On a pedestal it fires **3 homing arrows** every 2 seconds while a hostile creature is near.
- **Evertide Amulet:** right-click a barrel, bucket, jug or other container to pour in 10 litres of water (Ctrl: 1); a barrel's liquid slot takes it too. It's an **endless water source** for anything that drains it.
- **Water and lava shots:** a water shot turns lava it passes (3 blocks around) into obsidian (a source) or basalt cobblestone, a lava shot dries up water; shot into the sky, water **brings rain** and lava **stops it**. The rain is the game's own, moved along in time (as `/weather stoprain` does).
- **Philosopher's Stone:** ProjectE's **cube, panel and line** shapes, **1 to 9 wide** (was a 1×1 to 5×5 panel). The tool-mode key picks the shape and size; a stone from before keeps working on a panel.
- **Mercurial Eye:** ProjectE's **creation**, **extension**, **classic extension** and **pillar** modes besides transmutation (what it did before, and still the mode of an eye made before). Extension with no block chosen builds out of the clicked block.
- **Hyperkinetic Lens:** radius **4/8/12/16** (was 4/6/8/10), as ProjectE.
- **Divining rods:** the medium and high rods can **look less deep** (16 or 32 blocks), picked in their tool modes.
- **Matter tools, right-click:** the **pickaxe** and **Morning Star** mine a whole **ore vein** (up to 250 blocks); the **shovel** and Morning Star a whole patch of **gravel or clay**; the shovel **digs a flat square** around the clicked block (3×3 and up, with the tool-mode key); the **axe** clears every **log** and the **shears** every **leaf block** within 5 blocks across and 10 up and down for each area step (nothing at 1×1, as ProjectE at charge 0); the **shears** right-clicked in the air **shear the creatures** around you: those a mod made shearable (ShearLib's, as Wool & More's woolly goats and sheep) through that mod's own shearing, and any the new `ShearableCreatures` setting names (empty: Vintage Story's own creatures have nothing to shear) for what it lists, doubled as in ProjectE, once per `ShearRegrowHours` (24). Matter shears now have area modes (3×3, and 5×5 for red), which their left-click uses too.
- **Gem armour:** the **helmet** heals a tenth of your health a second and has **night vision** (Shift + X switches it); the **chestplate** feeds you a tenth of your saturation a second while you're hungry; the **leggings** (ProjectE's gem leggings and boots in one) give **twice the walking speed** and **twice as high jumps**, **slow falling** and no fall damage, **fast falling** while sneaking in the air, push creatures and their arrows away while sneaking, hurt the creatures you come down on, and have **step assist** (walk up a full block; X switches it). All free, as in ProjectE.
- **Energy Collector fuel slot:** right-click a collector with coal or an alchemical fuel to put it in: the collector spends its EMC lifting it to better fuel (by EMC value: charcoal and lignite, bituminous coal and coke, anthracite, alchemical coal, mobius, aeternalis), paying the difference, up to the fuel you sneak + right-click it with (its **lock**) or the best there is. An empty hand takes the finished fuel out. The fuels are the new `CollectorFuels` setting.
- **Anti-Matter Relay burn slot:** right-click a relay with anything that has an EMC value: it burns it into its store, 20 a second while there's room. An empty hand takes back what's left.
- **ProjectE's keys** (all in the game's controls settings): **Transmutation Tablet** (K: opens the tablet you carry), **extra function** (G; ProjectE uses C, which is the game's character window: the Ring of Arcana's fire wall, the Void Ring's teleport, the swords' and katar's strike, the Philosopher's Stone's crafting grid), **charge** (V, Shift + V lowers it: lenses, catalysts, Philosopher's Stone, Mercurial Eye and matter tools step their charge, which is their area mode), and the gem armour's **night vision** (Shift + X) and **step assist** (X).
- The self-test checks all of it that can run without a player: the amulet filling a barrel, lighting and putting out fire, the fire wall, the stone's shapes, vein mining, digging, clearing logs, collector fuel, relay burning, the pedestals' lightning and arrows, and water and lava shots quenching, drying and changing the weather.

### Changed
- `HostileCreatures` is no longer what Swiftwolf's pedestal strikes: like ProjectE, it strikes every creature but players and pets.

EMC values are the same as in 1.23.1.

## 1.23.1 — 2026-11-13

### Added
More that other mods' crafting methods can say (format 1 gains keys; documents written for 1.23.0 work as before; [docs/crafting-methods.md](docs/crafting-methods.md)):
- **Numbers that depend on the variant:** any amount, chance, weight, wear or cost may be a table by what an input's `*` matched (`{ "by": "metal", "values": { "iron": 600, "copper": 400 }, "default": 400 }`), so an iron plate can take more power than a copper one in one recipe.
- **Formulas:** any number may be `"=..."` (+ - * / %, brackets, min, max, round, floor, ceil, abs). In a reader's template a formula works from the data's own fields (`"=$Load * $Seconds"`, `"=$Ticks / 20"`), the entry around (`$^Field`), a map's key (`$@key`), `count()` (how often a grid key comes up in its pattern) and `default($field, 1)` for a field the data may not have.
- **Alternatives with their own amounts:** an ingredient or tool slot may be `"anyOf"` a list ("1 rendered fat or 10 lard"); one copy per choice, the cheapest counts, and a choice whose mod isn't loaded is left out.
- **`like`:** a recipe may copy an earlier one and change a few keys (an upgraded machine: the same recipe with the upgrade as a tool and a shorter time).
- **`steps`:** a process done in turns (sequenced assembly) is written step by step, each with its ingredients, tools, costs and a `repeat`, and counts as one recipe.
- **Shared-out outputs by weight** (`"share"`), and **byproducts the recipe doesn't wait for** (`"waitForValue": false`: with no value yet they count as nothing).
- **Tools worn in twos** (`quantity` on a tool), names with capitals and dashes, heat in several parts, `requiresMod` entries met by either of two mods (`"a|b"`), a `"domain"` for codes without one.
- **Energy only made from fuel** (`"onlyFromFuel": true`) is left out of the free-power check.
- **The server's own documents** in `ModConfig/vintagee-methods/`, read again on every `/emc methods reload` (no restart): a method or energy unit there replaces a mod's with the same code, and may supersede any recipe list. **`/emc methods copy <modid>`** puts a copy of a mod's methods there to change its numbers. Mod authors can draft a document there the same way.
- **One variant switched off:** `DisabledMethods` takes `method/recipe?metal=iron`.
- **A JSON schema** for editors: [docs/crafting-methods.schema.json](docs/crafting-methods.schema.json).
- The Butchering method file reads each kneading ingredient's alternatives, not just the first.
- `/emc diagnose draftmethods` counts a grid map's ingredients from its pattern.

## 1.23.0 — 2026-11-13

### Added
- **Other mods can tell Vintage-E about their crafting methods**: machines and processes whose recipes Vintage-E can't find by itself (in a block's attributes, a folder of the mod's own recipe files, its code). A mod sends a **method document**: a file in `assets/<modid>/config/vintagee-methods/`, or the same JSON from its code over the game's event bus (`vintagee:collectmethods`), with no reference to Vintage-E needed. [docs/crafting-methods.md](docs/crafting-methods.md) has the format (version 1) and a C# example.
  - **What each recipe uses and makes:** ingredients (wildcards, litres, `{name}` for what an ingredient's `*` matched, allowed and skipped variants, things handed back), tools, outputs and byproducts.
  - **Outputs that only come some of the time:** a chance (`0.25` or `"25%"`), an average amount (the game's `{ "avg", "var" }`) or a weighted `oneOf` table. Everything counts as its average, so an output that comes 25% of the time costs four runs, and burning what comes out never earns more than went in.
  - **Extra costs, priced in EMC and added to what's made:** power in the mod's own energy unit, heat (at what fuel for that fire would cost), machine time, a flat EMC amount, and tools that wear out or break (their share of the tool). An energy unit's price comes from the server's `EnergyEmc` setting, else from what the mod's own engines burn to make it, else from the mod's suggested price.
  - **Readers:** a method can point at the mod's own recipe data (a block attribute, a folder of recipe files) and Vintage-E reads the recipes from it at every start.
  - **`supersedes`:** a method can replace a recipe list Vintage-E already reads by itself, so the copy with the power cost is the one that counts.
  - The cheapest way of making something still sets its value: a machine's costs only show where it is the cheapest way.
- **New settings:** `EnergyEmc`, `ChargeMethodEnergy`, `ChargeMethodHeat`, `ChargeMethodWear` (all on), `MethodEmcPerSecond` (0) and `DisabledMethods` (a mod, a method or one recipe), in `/emc configure`.
- **`/emc dump`** explains a method's recipe line by line: the machine, every ingredient, tool wear, chances, byproducts taken off, and each cost with its price and where the price came from.
- **`/emc methods`** (in the doctor's window): every method and recipe on the server, what each uses and makes, its costs and their prices, whether it gives something its value, is beaten by a cheaper way or waits for a value, with switches to turn methods off. `export <modid>` writes what Vintage-E understood; `reload` asks the mods again.
- **The doctor** (`/emc diagnose`) has a section for other mods' crafting methods:
  - nine cards in the check-up: the documents and what's wrong with them (with where, and a "did you mean"), recipes read and left out, power prices, **free power** (a warning when a recipe in use earns more than 1 EMC a second from power alone, since windmills make power for nothing), whether costs count, recipes stuck on a byproduct or ingredient with no value, free copies of a method's recipes, recipe data Vintage-E can't read, and what's switched off;
  - "Made by" and "Used in" lines in item reports, a section in mod reports, power costs and weak power prices in traces;
  - four new questions: something a machine makes has no value, the power cost looks wrong, players farm EMC from free power, something from a chance roll is worth a lot;
  - fixes: set an energy unit's price, lower it to the most that stays under the free-power limit, switch a method off or on, switch a kind of cost off, ask the mods again;
  - **`/emc diagnose methodcheck <modid>`** for a mod's author: every problem with its JSON path, which recipes are used, beaten, making something whose value is set, or waiting (and why), whether each `supersedes` entry matched, a worked example, and the export. A recipe for a mod that isn't loaded is counted, not flagged;
  - **`/emc diagnose draftmethods <modid>`**: a starting method file drafted from recipe data Vintage-E can't read, guessed from the field names, with notes on what to check;
  - "what changed" names mods whose methods changed, the clean and baseline mappings count method recipes as the sending mod's, the bug report and start-up check include them.
- The solver can share out recipes with several ingredients and several results (none of them the main one), and never works a tool's value out backwards from its wear.
- A method file for **Butchering**'s kneading recipes (for A Culinary Artillery's mixing bowl), used when both mods are loaded. It reads each recipe's own on/off switch, as the game does.

### Changed
- A guessed value that a recipe lowers ("cheaper than its default value") now shows that recipe in `/emc dump` and in traces, line by line, instead of only naming it.

With no mod sending crafting methods, every value is the same as in 1.22.1.

## 1.22.1 — 2026-11-12

### Fixed
- **A straight chute on a condenser's side, or a hopper under it, took nothing** ("the items don't even make it into the chute"). The game's chutes only take from a container through an opening that pulls, which a straight chute lying flat and a hopper don't have; only a chute underneath worked (or an elbow on the side turning down). The condenser now hands its copies to:
  - one or two straight chutes on its side that run into a chest or other container, or into a chute piece that drops things down;
  - a hopper underneath that has a container (or chute) below it.

  It gives nothing to a chute that may be bringing things in (a line fed by a hopper, a T, another condenser at the far end), nothing upwards, and nothing where the copies would spill on the ground, so existing set-ups that feed a condenser through its side keep working.
- The doctor (`/emc diagnose`, Machines, while looking at a condenser) now lists every chute and hopper touching it and says whether it takes the copies out, brings things in, or does nothing and why. The condenser's handbook page says where chutes go.

## 1.22.0 — 2026-11-12

### Added
- **A Mode button on the matter furnaces' window** (bottom right), switching between **Normal** and **Heating**. Normal is how the furnaces worked until now. Heating keeps the furnace at its top temperature: it relights from its fuel or its EMC whenever the fire would go out, even with nothing in it to heat, and lights cold fuel without a firestarter. The mode is saved with each furnace and shown when you look at it. Only Vintage-E's furnaces get the button; the game's firepits are unchanged.

## 1.21.1 — 2026-11-11

Fixes from a bug check of 1.21.0:
- **Fixed: creating a stack with shift-click could lose items you had paid for.** When your inventory only had room for part of the stack, the rest vanished, though all of it was paid for in EMC. What doesn't fit now drops at your feet.
- **Fixed: a Klein star inside a collector or relay was destroyed with it in an explosion** (a Nova Catalyst or Cataclysm, a lens charge, the game's bombs). The star now drops, with the EMC it holds, as it does when you break the block by hand.
- **Fixed: `/emc configure` changes to `TrinketCostMultiplier`, `MachineSpeedMultiplier`, `WatchSpeedUp` and `WatchSlowDown` didn't reach players' games** until the next mapping or restart, so tooltips kept quoting the old costs and speeds (the server itself used the new numbers at once).
- **`/emc configure CraftingMethods`** takes only `Both`, `Grid` or `Realistic` (a mistyped word used to be saved as `Both` without a word), is a drop-down in the settings window, and answers that it takes effect the next time the server starts instead of "Saved and applied".
- **Settings broken by a hand edit:** a `NaN` or infinite `CollectorDarkFactor`, `FallbackValue`, `TableUseRange` or Repair Talisman clothing setting goes back to a usable value. A NaN `CollectorDarkFactor` turned every collector's stored EMC into NaN, which spread to the relays, condensers and furnaces it fed and was saved with them; those machines now read such a store back as 0 and refuse EMC that isn't a number.
- The Arcane Tablet's on-screen hint for its crafting window follows your sneak key, like the mod's other hints.
- Building: `tools/validate_assets.py` (run by `build/package.sh`) no longer fails on three self-test lines that looked like missing language keys.

Faster, and lighter on servers. What the mod does and every EMC value stay the same: all 16,867 base-game values, and all 45,125 with fifty other mods loaded, are identical to 1.21.0's. The figures are from GitHub's build machines, with the base game unless it says otherwise; "before → after" is the same thing timed both ways in one run.
- **The server no longer stops while EMC values are worked out again for a player.** A click in the missing, blacklist or gray-list window, the value box, a recipe or compatibility-file change, `/emc set`, `/emc recalc` and `/emc configure` of a setting that changes values all held the whole server until the mapping was done. For a player it now runs in the background and the answer follows in chat or in the window; changes made while one mapping runs share the next one. **Pause per change: 1.5 s → 0.15 s; with fifty mods 19.4 s → 0.6 s.** From the server console it still runs on the spot.
- **The mapping itself: 1,340 → 583 ms (2.3 times faster); with fifty mods 18.7 → 6.9 s (2.7 times).** Its solver, which runs 8 to 12 times a mapping, no longer works out recipes whose ingredients haven't changed since the last round, and reads values from arrays instead of looking each ingredient up in several tables (solver alone: 744 → 113 ms, 6.6 times; fifty mods 17.4 → 5.3 s).
- **Your EMC and knowledge go to your own game only.** They were kept where the game sends them to every player near you: each item you learned sent your whole knowledge list to everyone in view, and every change of your balance (twice a second with a trinket running) sent an update to everyone in view. **Learning one item while knowing 300: 8,058 bytes to every player in view → 39 bytes to you alone; after a Tome of Knowledge (8,270 known): 286,578 bytes → 39; with fifty mods (23,607 known): 1 MB → 35 bytes. A change of balance: 11 bytes to you, at most once a tick.** Other players' games can no longer read your EMC or what you know. Saves from older versions are moved over the first time each player joins, with nothing lost. *Don't go back to 1.21.0 or older afterwards:* an older version looks in the old place and shows no EMC and no knowledge until you update again (nothing is deleted; what was earned meanwhile is added to it).
- **Emc Craft with a lot learned: 35 times faster** (planning 25 recipes against 8,270 learned items: 233 → 6.7 ms; with fifty mods and 23,607 learned: 1,985 → 54 ms). Which learned items fit an ingredient is worked out once per ingredient, not every time a recipe is looked at.
- **Handbook with an Arcane Tablet carried: 13 times less work per ingredient per frame** (180 → 14 ns, and 1 KB of garbage per ingredient per frame → none).
- **The EMC table for a joining player is kept ready** instead of being put together each time: 0.55 ms and 1.5 MB of garbage per join or resend → nothing (fifty mods: 2.1 ms and 4.5 MB → nothing).
- **Projectiles in flight send nothing extra:** each shot sent every player near an update on every tick (a smite volley is ten shots); now none.
- **Hostile-creature checks: about 2 times faster** (115 → 54 ns per creature, no garbage); Swiftwolf's shield asks ten times a second for every creature around. The Interdiction Torch searches its area once per tick instead of twice (2.1 times faster).
- **Looking the mod up: 189 times faster** (1.03 µs → 5 ns; fifty mods 1.98 µs → 4 ns), done on every machine tick, sound, hit taken and tooltip.
- **Burn checks: 2.6 times faster** (432 → 168 ns per stack) for the tablet's magnet, hoppers into a table and the condenser.
- **Area effects make no garbage:** a Harvest Goddess Band's scan 19 KB → 33 bytes a second, a red pedestal's 174 KB → 37 bytes; a Zero Ring's freeze scan 2.9 KB → 32 bytes twice a second. The freeze and growth scans are 1.2 times faster; the harvest scan is no faster (the game's own block lookup is what takes the time). A Zero Ring on a pedestal freezes water once a second instead of twice.
- **Smaller ones:** a trinket's or gadget's kind 2.7 times faster (13 → 5 ns); a pedestal's range and power 5.9 times (24 → 4 ns each, read several times a tick); a condenser's copy of its target is kept until the target or the values change (was 101 ns and 232 bytes of garbage per condenser twice a second); a matter furnace on screen finds its renderer's fields once (was 31 ns four times a second each); the trinket tick goes through your inventory once instead of twice and makes no lists, and paying from your own EMC no longer searches your inventory for Klein stars (neither could be timed: the test server has no players).
- **Tried, with no gain worth the name:** the start-up cache check (93 → 92 ms), the magnet's filter check (74 → 69 ns, though without its 224 bytes of garbage), reading recipe ingredients in the mapping (26 → 23 ns each), and a trinket's list of effects (no faster; only its garbage is gone).
- The self-test now times all of this (lines starting `BENCH` in `selftest.txt`) and checks each shortcut against the slow way it replaces.

## 1.21.0 — 2026-11-10

- **Realistic crafting: make the progression items with the game's own systems, for less.** Next to the crafting-grid recipes:
  - **Heating** (firepit or forge, no crucible): 4 alchemical coal → 1 mobius fuel (900°C) and 4 mobius fuel → 1 aeternalis fuel (1100°C), without the philosopher's stone (the same 4 as the grid: fewer would let you gain fuel by turning it back down), 6 aeternalis fuel → 1 dark matter (1250°C), 3 dark matter → 1 red matter (1450°C, so burn an alchemical fuel), and a temporal gear → the philosopher's stone (1100°C, no gold or copper needed).
  - **Quern:** an iron ingot → 48 medium covalence dust, a rough diamond → 48 high covalence dust.
  - **Barrel:** charcoal powder in 1 L of water for a day → 40 low covalence dust.
  - **Anvil:** the iron band is smithed from one iron ingot (the grid takes eight and alchemical coal).
- **New server setting `CraftingMethods`:** `Both` (default), `Grid` (only the crafting grid, as in ProjectE) or `Realistic` (only the game's own ways). EMC values follow the cheapest route that's switched on, so in Both and Realistic the items above are worth less than before. Takes effect after a restart.

## 1.20.1 — 2026-11-10

- **Red matter tools are an upgrade on dark matter, not just a stronger copy.** Where the game's own code fixes how far or fast a tool works:
  - **Scythe:** dark matter cuts every plant in the 3×3×3 around the one you cut (the game's scythe takes 5); red matter sweeps 5×5, three blocks high.
  - **Prospecting pick:** red matter's node search reaches twice as far as the server's setting.
  - **Smithing hammer:** red matter strikes the anvil twice per swing.
  - As before, red matter is a tier higher, digs and cuts faster (the knife butchers and harvests about three times as fast as steel, dark about twice), and hits harder (spear, bow, knife).

## 1.20.0 — 2026-11-10

- **New matter tools: knife, saw, chisel, scythe, prospecting pick, smithing hammer, spear and bow**, in dark and red matter. Each is the game's own tool (same model, class and handling: the knife butchers and harvests, the smithing hammer works the anvil, the chisel chisels, the scythe sweeps, the prospecting pick finds ore, the spear can be thrown and picked up, the bow shoots like a recurve bow but harder) with matter textures, and like every matter tool it **never wears out**. Recipes: dark matter and sticks (the bow uses flax twine); red matter versions from the dark one, red matter and dark matter. The Sledgehammer stays a mining tool; the new Smithing Hammer is the one for the anvil.
- **Matter tools count as the game's tools in recipes.** Recipes that name a tool by its code ("saw-*", "knife-*", "hammer-*", "axe-*" …) now take the matter tool of that kind too (the katar counts as an axe and shears, the morning star as a pickaxe and shovel), and the matter axe, pickaxe, shovel, hoe, shears, katar and morning star now carry the game's tool tags, so recipes that ask for a tool by tag take them as well.

## 1.19.7 — 2026-11-09

Fixes from a bug and problem review of 1.19.1–1.19.6:
- **Doctor:** the Emc Craft and machine reports run on the server's main thread (they read blocks and inventories, which could fail now and then with "the diagnosis failed" when read alongside the game).
- **Doctor: "the block you're looking at"** uses where you look on your screen; the server only knew the last block you clicked.
- **`/emc diagnose` in chat** falls back to running on the server if your game doesn't answer within 4 seconds (another Vintage-E version, say), instead of showing nothing.
- **Emc Craft:** the window starts empty on your screen too (a grid saved while open could show its old stacks after rejoining, though the server had already given them back); only Emc Craft's own refusals go to its window and chat (not a table's or the magnet's); fill log lines are kept short.
- **Doctor:** problem lines (✖) are red in the text report window; a look error containing "|" no longer muddles the look-settings check.

## 1.19.6 — 2026-11-09

- **Fixed: the Emc Craft grid stayed empty until the handbook was closed.** In single player the handbook pauses the game, and the game only sends a grid's slots to your screen on its game tick, so the filled grid didn't show until you closed the handbook. The window now shows the server's grid as soon as the fill is done (found by the user: "the guidebook pauses the game").

## 1.19.5 — 2026-11-09

- **Emc Craft: the window shows what the server put in the grid** even when the game doesn't bring the grid's slots to your computer. After a fill the server sends its grid; a moment later the window checks it shows the same and, if not, takes the server's copy (client-main.log then says "the game didn't bring … slot(s)"). Clicking the output and closing the window already worked, which is how the items reached you.
- **Logging:** the Emc Craft window logs which grid it shows and the first slot changes it sees; each fill in server-main.log says whether the game holds that grid.
- **`/emc diagnose` typed in chat** now goes through your game, so the report has your side too (the look, the handbook hook, the Emc Craft window), as when it's opened from the doctor's buttons. It says "Opening the EMC doctor…" in chat.

## 1.19.4 — 2026-11-09

- **Fixed: Emc Craft took the EMC but the grid stayed empty.** The game keeps its own copy of the grid (it comes with your player data when you join, if a grid was saved while open), and the server's changes went to that copy while the window showed another. The window now uses the game's grid, so what Emc Craft fills shows. If the EMC was taken and nothing appeared, closing the window gives back whatever was in the server's grid.
- **Doctor:** with the Emc Craft window open, the Emc Craft check compares what the server has in the grid with what your window shows.

## 1.19.3 — 2026-11-09

- **Doctor: clearer levels.** Passed is good; Info is something to know; Warning is something that may affect play (a missing value, an empty machine, the variants spread); Problem is part of the mod not running properly or a crash risk (the mapping or config failed, a failed patch or hook, a version mismatch between your game and the server, a missing Arcane Tablet recipe). Problems are marked ✖ in copied reports, warnings ⚠. Before, any warning with a suggested fix showed as a problem.

## 1.19.2 — 2026-11-09

- **`/emc setemc <amount> [player]`** (admin): sets a player's personal EMC to an exact amount (yours if no name is given); 0 empties it. `/emc set` still pins the held item's value.
- **Emc Craft in the handbook is a button now**, not an underlined link.
- **The button no longer disappears without the Arcane Tablet.** It shows in red as "Emc Craft (missing Tablet)"; clicking it says you need the tablet (or works, if you've picked one up since the page opened).
- **The Emc Craft window opens on top of the handbook** instead of underneath it.
- **Why Emc Craft didn't fill the grid is shown in its window** (in red, under the grid) and in chat, as well as at the top of the screen, where the handbook covered it. Every fill is logged to server-main.log ("Vintage-E: Emc Craft: …"), and the doctor's Emc Craft check shows the last one.
- **Doctor:** not carrying the Arcane Tablet is a warning, not just information; "Variants: … copied from a look-alike variant in a family that doesn't agree" is a warning, not a problem (and no longer counts in the join message's problem count).

## 1.19.1 — 2026-11-09

### Added
- **Doctor: Emc Craft.** A check in "Your game" says whether the handbook's Emc Craft link works on your computer and, if not, the likely reason (no Arcane Tablet with you, no page with a crafting recipe opened yet, the hook missing, an older Vintage-E still running). The full report, `/emc diagnose emccraft` (or the new question in the doctor), also checks the server side: the item and its recipe, the saved-grid class, whether the server sees the tablet on you, your grid, and what the handbook hook has seen since the game started. client-main.log gets a line for the first few handbook pages with crafting recipes.
- **Doctor: machines, chutes, magnet, stars and trinkets.** `/emc diagnose machines` (or the new question) covers chutes and hoppers with Vintage-E's blocks (including a check that the matter furnaces' hopper rules are in place), the block you're looking at (a collector's light and output, a relay or condenser's EMC, a condenser's target and storage, a table's owner and hopper slot, a pedestal's trinket, a chest's trinkets, a furnace's slots) and what you carry (the tablet's magnet and filter, Klein stars, switched-on trinkets and the EMC left to run them). The check-up shows the chute line.
- **Doctor: your look settings** ("Hook the game's shape loading", "Switch looks without rejoining") in "Your game", with a warning when the hooks are off but a look other than Middle is picked.
- **The doctor's windows show the Vintage-E version** in their title.

### Fixed
- **The doctor said the look's hook was missing** ("only 2 of 3 game methods patched"): it still expected the three hooks from before 1.18.5. There are two now (blocks and items), and its texts say so.

## 1.19.0 — 2026-11-09

### Added
- **Arcane Tablet**: a Transmutation Tablet upgraded with four red matter (it keeps the tablet's magnet and filter). It does everything the tablet does, plus a **crafting window**: sneak + right-click it, or press **Emc Craft window** in the tablet.
- **Emc Craft in the handbook**: while you carry an Arcane Tablet, every crafting recipe in the handbook has an **Emc Craft** link. It opens the crafting window with the recipe's ingredients put in from your EMC, using the cheapest thing you've learned for each (any planks, any log...). Ingredients you haven't learned anything for are marked red in the recipe.
- **Emc Craft picks the cheapest way**: of all the recipes for the item (that you may use), the one that really costs the least EMC per item made, counting a tool's wear rather than its price (a tool made from EMC is burned back when you close the window, so only the wear is lost). Tools are picked the same way: the one cheapest per use. If that needs more EMC up front than you have, it falls back to the cheapest you can afford. The link shows what a craft would cost now, e.g. "Emc Craft (24 EMC)".
- **The link is on every crafting recipe's page**, including items whose class or another mod adds its own handbook content (the game's fruit tree branches; Rustbound Magic's items among the 100 most downloaded mods): it's added after the game builds the page.
- **Tools in Emc Craft**: a tool the recipe uses comes from your inventory when you carry one; otherwise one is made from EMC, and closing the window burns it back into EMC for what it's still worth. Anything else left in the grid when you close the window goes to your inventory, or at your feet if it's full.
- The grid is the game's own crafting grid, so crafting works exactly as in your inventory (tool wear, things a recipe gives back, shift-click). Closing the window or leaving the game gives back what's in it; if the server saved or stopped while it was open, it's given back the next time you join.
- Fixed: a doctor hint (the one telling another mod's author how to give items a value) threw a translation error in the server log, because of the braces in its example.
- Only tools Emc Craft made are burned on closing: a tool it made that you took out of the grid is yours, and is never burned later.

## 1.18.11 — 2026-11-08

### Changed
- **A Charge slot on the Transmutation Table and Tablet** for Klein stars: drop a star on it to fill it from your EMC (right-click: empty it into your EMC); it stays on the cursor. Until now Burn did this, so a Klein star could never be burned.
- **Burn now burns a Klein star** like anything else, for the star's own value plus the EMC it holds, so nothing is lost, and learns it. Hoppers into the table and the tablet's magnet still never burn a star.

## 1.18.10 — 2026-11-08

### Fixed
- **Chutes and hoppers did nothing with Energy Condensers and Alchemical Chests** (a Mod DB report: "the chutes don't work, transport nothing"). The game's chutes only look for blocks built on its `BlockEntityContainer` class, and these two only had its interface, so to a chute they weren't there. They're built on the class now, with the same rules as ProjectE's: a chute or hopper on any side fills an Alchemical Chest and one underneath empties it, like the game's chests; a condenser takes anything into its storage (never the target slot) and lets one underneath take only finished copies of the target. Saved chests and condensers load as before (same save format). Items kept in them now perish at the room's rate, like in the game's own chests.
- **Dark and Red Matter Furnaces now follow ProjectE's hopper rules:** from above, things to smelt or cook go into the input; from the sides, fuel goes into the fuel slot; a chute or hopper underneath takes from the output. Before, the game's firepit rules applied: in only, and nothing ever came out.

## 1.18.9 — 2026-11-07

### Changed
- **Switching looks without rejoining is on by default again** (`HotLooksReload`). It was turned off by default in 1.18.6 while a join crash was tracked down; that crash had another cause (fixed in 1.18.8). Settings files saved by 1.18.6–1.18.8 are switched back on once; if you turn it off now, it stays off.

## 1.18.8 — 2026-11-07

### Fixed
- **Crash while joining a server (and in 1.18.7, also single player): the player's own model had no texture** (`EntityBehaviorTexturedClothing.GetTextureSource`, with the entity texture atlas "composed from 1 textures"). Found with 1.18.7's client check lines: the game held 0 entity types all the way through the join. The cause is in how the game's client exposes its entity types: `World.EntityTypes` builds a list from the entity dictionary on the first read and never rebuilds it. Vintage-E read it at AssetsLoaded (since 1.17.7), which over a network join comes before the server's entity types have arrived, so the list was frozen empty (or, when timing was kinder, at a handful), no entity textures were collected, and the character screen crashed. Single player mostly escaped because the local server had already filled the dictionary. 1.18.7's new checks read it even earlier, at Start, which broke single player too. The client no longer reads `World.EntityTypes` at all; the check lines read the game's dictionary directly.

## 1.18.7 — 2026-11-07

### Added
- **Client check lines in client-main.log** at each stage of joining (Start, AssetsLoaded, StartClientSide, BlockTexturesLoaded, LevelFinalize, PlayerJoin): how many blocks, items and entity types the game holds, how many entity types have textures and baked textures, the entity atlas size and position count, the player entity type's textures, renderer, shape and behaviors, the player's own entity's texture state, and the look hooks' state. For reading a crash while joining (a player model with no texture) without the doctor.
- **`LookHooks` client setting** (on by default; `.vintagee` window or `vintagee-client.json`). Off: Vintage-E installs no hooks on the game's shape loading at all, and keeps the Middle look. For isolating load problems.

### Fixed
- The "shape-loader hooks in place" log line printed a stray "2".

## 1.18.6 — 2026-11-07

### Changed
- **Switching looks while you play is now an option, off by default** (`HotLooksReload` in `ModConfig/vintagee-client.json`, or the switch in `.vintagee`). Off: a look picked in `.vintagee` shows the next time you join a world, and nothing reloads the game's shapes or reaches into its internals while you play; if the look didn't apply while loading, the log says so (with the advice to rejoin) instead of reloading after the world is in. On: the old behaviour (the pick shows at once; the game reloads its shapes). Added because a PC kept crashing on join and the reload paths race the game's loading threads; whether they were involved isn't known.

## 1.18.5 — 2026-11-07

### Fixed
- **A join that crashed on a player's own character** (`EntityBehaviorTexturedClothing.GetTextureSource`, a null reference while the character screen opens, with the entity texture atlas built from a single texture). A second player's PC crashed this way with only Vintage-E installed. The game collects entity textures on another thread while it loads entity shapes, and Vintage-E had a hook on the game's entity shape loader that did nothing at all (the looks never change entity types). A hook on that method can still cost it time at the wrong moment, so it is gone: Vintage-E now hooks only the block and item loaders, which the look needs. Not yet confirmed to be the cause on that PC.
- `/emc diagnose` counts two look hooks (blocks, items) instead of three.

## 1.18.4 — 2026-11-07

### Fixed
- **More things that made separate entries for the same item**, found by a new self-test scan of the data every learned-as-exact item carries: a crate with its lid open and shut, a populated skep before and after it's ready to harvest, and a locust nest's import flag. These are left out of what's learned now, and players' existing entries are merged when they join (as for freshness in 1.18.3).

## 1.18.3 — 2026-11-06

### Fixed
- **Duplicate entries for liquids with freshness** (milk, juice, cider...): the learned version kept the liquid's age, so every bucket of milk you burned became a new entry in the table. Freshness (and the other volatile data) inside a container is ignored now; a made container's liquid is fresh. Existing knowledge is tidied when a player joins: entries that differ only by age or fill level are merged.

## 1.18.2 — 2026-11-05

### Fixed
- **A container of an unvalued liquid (or any unvalued contents) is unvalued as a whole** in item + contents mode. Before, a bucket of a liquid nothing values was worth just the bucket, so you could learn it and make the liquid for free. Give the liquid a value (`/emc set`, a compat file) and the container follows.

## 1.18.1 — 2026-11-05

### Changed
- **Liquids can be learned and made.** Buckets, jugs, bowls and other liquid containers now keep their liquid by default ("item + contents" mode instead of "item only"), so burning a bucket of water teaches the bucket of water and the table can make one. Whatever was in the one you burned, you learn the full container (a 3 L bucket teaches the 10 L bucket of water) and making one costs bucket + full litres; the part-filled one still burns for what it actually held. Servers that prefer the old way set them back with `/emc contents game:woodbucket item` (or `stackData` in the config).

## 1.18.0 — 2026-11-05

More of ProjectE, and the condensers at ProjectE's speed.

### Added
- **Mind Stone** (new): while on, keeps your body temperature at normal whatever you wear and whatever the weather, 1 EMC a second while it has to. Vintage Story has no experience points, so ProjectE's XP stone became this. Recipe: emeralds around red matter and the Philosopher's Stone.
- **Swiftwolf's Rending Gale lightning**: the fire-projectile key calls a lightning strike where you look, up to 64 blocks away, 832 EMC (free on the Ring of Arcana when its Ignition effect is off).
- **Zero Ring snow and burst**: it lays snow around you while on; sneak + right-click freezes water and lays snow within 8 blocks for 32 EMC (free on the Ring of Arcana).
- **Harvest Goddess Band burst**: sneak + right-click harvests every ripe crop within 8 blocks and grows the rest a stage, 4 EMC a stage (free on the Ring of Arcana).
- **Gem of Eternal Density filter**: "Filter..." in its tool modes opens a window with nine slots and a mode button: eat every cheap thing except these, or only these. The Void Ring has it too.
- **Alchemical Chest trinkets**: a Black Hole Band or Void Ring inside pulls loose items nearby into the chest, a Repair Talisman repairs everything in it, and a Gem of Eternal Density condenses the cheap things in it (following its filter).
- **Philosopher's Stone**: right-click in the air opens the crafting grid.
- **Gem armour**: the helmet keeps your air full under water, the chestplate makes you immune to explosions. **Red matter armour**: a full set makes you immune to fire.
- **Red matter tools**: 3 tall, 3 wide and 3 long modes after 3x3 and 5x5 (ProjectE's shot modes).
- **Dark Matter Sword, Red Matter Sword and Katar**: right-click strikes every hostile creature within 6 blocks, sneak + right-click every creature but players and pets, 8 EMC each.
- **Klein stars in collectors and relays**: right-click with a star to put it in; it is charged before anything else; right-click with an empty hand to take it out. It drops when the block is broken.
- **Interdiction Torch** turns away arrows and other projectiles creatures fire (players' own fly on).
- **Divining rods** also list the most valuable kinds of block they found; the server setting `DiviningRodListsTop` (3) says how many, 0 turns it off.

- **Tooltips say when this server scales the numbers**: a trinket or gadget whose costs are multiplied (TrinketCostMultiplier), a machine running faster or slower (MachineSpeedMultiplier) and the watch's speeds (WatchSpeedUp, WatchSlowDown) get a line saying so; the client now receives those settings with the EMC table.

### Changed
- **Energy Condenser speeds match ProjectE**: MK1 burns 20 items a second and makes 20 copies a second (was 4 and 1) and stores 10,000,000 EMC (was 1,000,000); MK2 burns 64 and makes 64 a second (was 16 and 4).

- **Klein stars charge in the Energy Condenser**: a star in the target slot is filled from the condenser's stored EMC instead of being copied (as in ProjectE). The tooltip shows how full it is. Stars in the storage slots are never burned any more (what they held was lost).
- **Klein stars charge on the Transmutation Table**: drop one on Burn to fill it from your EMC; right-click to empty it into your EMC. It stays on the cursor instead of being burned.

## 1.17.29 — 2026-11-05

### Fixed
- **Tablet magnet took only about half of what it pulled in; the rest landed in the inventory as the item.** A pulled item could fly from outside the magnet's 2.5-block take range to within the game's own pickup range (1.5 blocks) between two magnet ticks, and the hand got it first. The take range is 4 blocks and the pull is slower near the end, so the magnet always sees an item before the hand can reach it. (Reported with a Black Hole Band.)

## 1.17.28 — 2026-11-04

### Fixed
- **Tablet magnet with two tablets**: the magnet ran from the first carried tablet that held a magnet, while the table's magnet buttons edited the tablet in hand. Both now use the same one: the tablet in hand, else the first carried one with a magnet.
- **Tablet magnet ate other players' fresh drops**: an item another player dropped within range was burned at once. Any player's drop is now left alone for 8 seconds (your own for 3, as before), so a handed-over item reaches the other person.

## 1.17.27 — 2026-11-04

The last of the review findings.

### Fixed
- **Doctor: "Forget the N learned items that no longer exist"**, a one-click prune for every online player (a mod that comes back has to be learned again). The dead entries were harmless but grew the player's list and its sync forever.
- **Windows rebuilt from inside their own buttons** (the doctor's Back, the report's expand/collapse and Back, the recipe window's Clear/Edit/messages, the table's magnet switch) now rebuild a frame later; the Back trails are capped at 40 reports.
- **Settings editor: editing a filtered list no longer moves lines** (the edited lines were taken out and put back as one block, reordering what was around them).
- **Doctor card: clicking an item icon in a card's title opened the item *and* toggled the card**; now only the item.
- **Swiftwolf's in shield-only mode gave fall immunity** although it never pays for flight; now only a mode with flight does.
- **Archangel's Smite**: ten arrows each searched 24 blocks of entities every tick; they look five times a second and steer towards what they found.
- **Mercurial Eye** charges follow `TrinketCostMultiplier` like every other gadget.
- Sprite meshes of the Original look are freed only by the world that made them (the game can dispose an old world's mod instance after the next world started); two mappings finishing together no longer collide on the cache's temporary file; per-player timers are dropped at disconnect; the bug report's anonymiser no longer turns four-part version numbers into "<address>" or user folders into "<id>"; the container-mode fix names its item with the block:/item: prefix like every other key.

## 1.17.26 — 2026-11-04

### Changed
- **Doctor: a "World time" line in the health checks** says when the world's time runs faster or slower than normal and why (a Watch of Flowing Time switched on, or something else), and what that means: days, crops and temporal storms come round that much faster in real time, warping of the world included.

## 1.17.25 — 2026-11-04

A deep review pass: threading, the windows, gameplay effects, commands and settings.

### Fixed — crashes and races
- **Original look: swapping projectile textures from the game's entity shape loader raced the game's entity texture collection on another thread and could crash the client thread at join.** Entity types are left alone on a player's game now; projectiles keep Vintage-E's own look on every look.
- **A background mapping (a doctor fix, `/emc recalc` from a window) read the live settings while an admin changed them**, which failed the mapping with "collection was modified". The mapper works on a copy of the settings taken when it starts.
- **A malformed value file from another mod** (a string where an object is expected in `relativeValues`, `blacklist`, …) stopped the server at start-up. It is logged and skipped.
- The doctor's reads of a player's inventories and of the mapping history are guarded against the game thread changing them; the look hook keeps its own reference to the mod instance.

### Fixed — windows
- **The set-value box swallowed the first character typed** ("1000" became "000").
- **Every refill of a list window leaked GL textures** (two per link, per keystroke in the search box). They are released now.
- **A condenser window could go dead** when the game refused to open it twice; the client-settings slider wrote the settings file for every pixel dragged (saves are coalesced now); the missing-items window's value box rejected "1,000"; two more unguarded item names.

### Fixed — gameplay
- **Pedestals respected no land claims**: a Harvest Goddess Band one block outside a claim harvested the crops inside it, a Zero Ring froze its ponds, a Black Hole Band pulled the drops out. A pedestal now leaves anything inside a claim alone.
- **Swiftwolf's Rending Gale charged for flight whenever you were in the air** — every jump, fall and ladder. Only real flight is paid now.
- **Ring of Arcana + Swiftwolf's**: flying free on the Arcana still gave the Swiftwolf's speed for nothing; speed now comes only with paid flight (or running, which it pays for).
- **Two Gems of Eternal Density** shared one timer, so only one ever condensed.
- **A shot that flew into unloaded land** resumed with its full flight time when the chunk loaded; its age is kept now.
- **After a crash, the Watch's time speed and a pedestal's rain override stayed in the world** until someone toggled them again; they are cleared at server start.
- "Pin all" no longer pins items that a recipe would value once their ingredients are valued; `/emc configure resetall` applies the Look reset to joining players; `/emc dump` no longer remaps the live table (and announces it to everyone) just to explain a value; a broken `@regex` in `/emc dump` or a settings list is caught (including one that times out); NaN is refused in pins and custom recipes; `/emc learn` refuses non-admins when the transmutation service failed to start; the self-test puts the admin's settings back instead of the defaults.
- A world's caches (typed-block answers, the table window's entries) are dropped when the world ends.

## 1.17.24 — 2026-11-04

A second review pass, this one for what happens when mods are added, removed or updated.

### Fixed
- **Exact versions learned from a removed mod no longer count toward `MaxExactKnowledge`.** They were invisible in the table (so they couldn't be forgotten) yet still counted, until the player was told "too many exact versions" with far fewer on screen.
- **An exact version whose contents are gone with their mod** (a bucket of a modded liquid, a chiseled block of a modded rock) is no longer offered: it would have been created as a container of nothing, worth the empty container.
- **A clutter, tapestry or typed-container version whose type the game no longer lists** (its mod removed, or the type renamed) is no longer offered or created: it would have been a nameless block with no shape, at a guessed value.
- **"What changed" and the value-swing check compared across worlds**: the snapshots were one file per server, so loading a second world reported every item of the first world's mods as lost. They are per world now, like the cache.
- **A condenser with fewer slots than before** (an update or a patch) dropped what was in the lost slots. It is dropped on the ground now.
- **A pedestal whose item vanished with its mod** kept its "active" look; it reads as empty now and looks it.
- **Refusals shown by the watch** from a previous world in the same game session are cleared at server start.
- **Clicking the burn slot with a worthless item** made the server resend the whole EMC table every time; now at most once a minute per player.
- The "learned …" chat line no longer trusts a modded item's name to not throw; EMC table packets are bounds-checked against this game's own item and block lists.
- The doctor's "remove entries that match nothing" fix says that the settings file is shared by every world on the server.

## 1.17.23 — 2026-11-04

### Changed
- **`/emc diagnose trace hand`** (and `trace held`) traces the held item, like `trace` on its own; the console hint lists the trace forms.

## 1.17.22 — 2026-11-04

A review pass over the whole mod for crashes and wrong values.

### Fixed — crashes
- **Table and tablet window: a known item that no longer resolves (a removed mod's item, a typeless clutter block learned by the Tome) crashed the window the second time it was listed** (the failed lookup was cached as "nothing", then read as an entry). 
- **Switching the look to Middle after joining with another look left every Vintage-E texture unbaked**, which crashed the game the moment a worn ring, star or armour piece was drawn. A switch now applies the look on the main thread (the atlas work has to be there) before the game reloads shapes, and the hook leaves what is already applied alone.
- **A bad `@regex` in `HostileCreatures`** threw inside the shield, the interdiction torch and the pedestal ticks, which took the server down. Patterns are checked and dropped with a log line; those ticks catch their own errors now.
- **A pedestal holding an item from a removed mod** crashed anyone looking at it or clicking it. The item is dropped instead.
- **The set-value box** threw on an entry that was only commas or spaces; a trinket's mode icon threw on an empty translation; a Divining Rod valued above 214 million got a negative durability.

### Fixed — behaviour
- **The tablet magnet re-sent the whole EMC table four times a second** (and wrote a log line each time) for every valueless item lying within its reach. It now leaves those where they are.
- **Black Hole Band on a pedestal pushed items into any slot of the container next to it** — a condenser's target slot (so it started duplicating whatever fell nearby) or a furnace's fuel slot. It now uses the slot a hopper would.
- **Void Ring on a pedestal** pulls items now (12 blocks), as the handbook said it did.
- **A stale background mapping could overwrite a newer one** (a pin or blacklist change made while a doctor fix was remapping went missing until the next remap). The newer result wins; a mapping started while the server shuts down no longer leaves the "mapping in progress" flag stuck.
- `/emc set` refuses NaN and Infinity (an infinite pin gave the player infinite EMC); a hand-edited NaN or Infinity in the settings goes back to the default instead of emptying Klein Stars; a tiny value no longer rounds to a 0 that counts as valued.
- Exact-version keys now strip this mod's own stored-EMC and Arcana attributes (the names had drifted).

### Fixed — values
- **Items in a self-cheapening recipe loop kept whichever value they were given first, which could be their dearest recipe** (a mod's reversible process rather than clay, for a crucible). They now take their cheapest recipe outside the loop.
- **The final guessed-value pass no longer lowers a guess through a recipe whose ingredients were priced from that guess** (it halved the value every round), and never lowers something it raised.
- **A mod recipe with a quantity of 0** (crushing, transitions) made its output worth hundreds of times its input; such recipes are skipped. The drying/curing time bonus is capped at ten days' worth.
- **The trader currency keeps a mod recipe's cheaper price** instead of being fixed at the trader rate (crafting gears, then burning them, made EMC).

## 1.17.21 — 2026-11-04

### Fixed
- **Every texture a look puts on a block or item is baked the moment it is applied**, so a worn ring, Klein Star or matter armour piece can never hand the game an unbaked texture when it draws a player (the game reads the baked name without a check there). Belt and braces for the join crash fixed in 1.17.20.

## 1.17.20 — 2026-11-04

### Fixed
- **Crash at join or when opening the character window on some games (NullReferenceException in EntityBehaviorTexturedClothing.GetTextureSource), reported on 1.17.19.** The game loads entity shapes and collects entity textures on two threads at once; a type whose shape isn't loaded when the texture collector reaches it loses the shape's textures, and for the player that ends in this crash. Vintage-E's hook on the entity shape loader ran first and did its work (reading the look's map, walking every entity type) before the loader started, which widened that window. The hook now does nothing at all unless the look changes an entity type (the New look changes none), and the look's map is read once instead of on every loader.

## 1.17.19 — 2026-11-04

### Fixed
- **Free EMC: every base-game recipe on the doctor's list is closed.** Steel now follows blister steel (336; its fixed 512 gave 128 per smithing), blister steel follows iron plus the coffin's fuel; bony remains are worth the bones they drop (a ribcage 96); crystallized ores are worth their nuggets; halite is worth the salt it grinds into, lime the stone it's ground from (chalk or limestone, so lime is 1 now), rot a quarter of the compost it makes (1); cooking a cattail root adds nothing; the bear, fox and raccoon hides of 1.22 are valued by their size (polar and brown 80, black and panda 48, sun 32, small 16), which stops the hide clothing coming out free; a bear pelt's head and body share the pelt's value instead of each being worth the whole pelt.
- **Mapper: a recipe that hands something back (a pelt's body, a hide a size down) waits until that thing has a value** instead of counting it as nothing: that is what gave the head pelt the whole pelt's value.
- **Mapper: working backwards from processing, an item is now worth the most its processing yields**, not the least: a fish that fillets into two fillets (48) is worth 48 even though cooking it whole gives 24, so filleting no longer makes EMC.
- **Mapper: a guessed value is raised to what the item yields** when a single-input process or recipe turns it into more than it's worth (the mirror of 1.17.17's lowering), once per item so a chain that feeds back on itself can't run away. Where both would apply, the raise wins.

### Known (with compatibility mods only, not the base game)
- Butchering's strong bone comes out at 8 from a carcass and makes a 24 bone; Wildcraft's fruit juices are worth more than the fruit that is pressed (the juice's per-litre value against the compat file's fruit value). Both are compat-file numbers to revisit.
- **Blocks that are nothing without their data no longer count toward `MaxExactKnowledge`.** Clutter, tapestry patterns, fruit tree cuttings and the like are only ever known as an exact version, so they are the plain items of their kind; the Tome of Knowledge teaches thousands of them, which put every reader "over the limit of 500" in the doctor's players check and would have had the table refuse new exact versions. The limit now counts only filled containers, material versions and chiseled blocks, as it was meant to.
- **Doctor window: with big counts the filter chips grew into the "Deeper checks" and "Run checks again" buttons.** When they would, the two buttons move to a row of their own under the chips.
- **A player trying to burn something worth nothing** (the Tome, say) was logged as a warning, which the doctor then reported under the server log. It's a notification now; the watch still records the refusal.

## 1.17.18 — 2026-11-04

### Changed
- **Doctor window: a "Deeper checks" button** between the filter chips and "Run checks again" opens the deeper checks page (free EMC, blocked recipes, containers, metal tiers, table size, skipped recipes, compatibility drift, duplicates).

### Fixed
- **Doctor window: fix buttons no longer draw over each other and the line under them.** A card reserved one row for a detail's buttons; when they wrapped onto a second row (the blacklist check's "Allow it" and "Give it a value"), the second row sat on the next line. The reserved height now follows the real rows.
- **Doctor window: a button whose label is wider than the card is cut with "…"** instead of running out of the window (the "Health checks: …" link under Next). That label is shorter too.
- **Doctor window: the "Checked at … / N checks" text at the bottom** had its second line cut off.

## 1.17.17 — 2026-11-04

### Fixed
- **A recipe that makes an item for less than its guessed value now wins.** Trader prices, default values, copies from variants and estimates were seeded as fixed values, so a recipe whose ingredients only got values in a later stage could never lower them: blasting powder stayed at its trader price (53.66) although saltpeter, sulfur and coal make six for 25.8 each, so crafting and burning it made EMC. Once every value is known, the mapper checks each guessed value against every recipe that makes the item and takes the cheaper one (pinned values and the trader currency are left alone). The item's value explanation says "recipe (…), cheaper than its trader price of 53.66".

## 1.17.16 — 2026-11-04

### Changed
- **Doctor: the client-log check no longer warns about the look's own progress lines.** It warns only when there are real errors or warnings; otherwise it's an info line with the look's lines underneath.

## 1.17.15 — 2026-11-04

### Fixed
- **Crash at join in 1.17.14 (InvalidCast in EntityTextureAtlasManager.ResolveTextureCodes, NullReference in BlockTextureAtlasManager.ResolveTextureCodes).** With the look now applied during the normal load, the game's texture collection ran over the look's texture tables for the first time, and it casts them to its own types: blocks need a TextureDictionary with a non-null inventory table, entity types a FastSmallDictionary. The look gave both a plain Dictionary (and a null inventory table). It now builds the type each kind expects.

## 1.17.14 — 2026-11-04

### Fixed
- **Looks: the New look is applied during the normal load again, with no reload after join.** The hook on the game's shape loaders was put in place in StartClientSide, which the game runs in its last mod phase, after the world's shapes and textures are already loaded (the doctor showed the client side starting with every block already held). It is now put in place in Start, which runs before the shapes load. The after-load reload stays as a fallback.
- **Looks: baking a look's textures into the atlases no longer looks for `textures/textures/…`** (the game adds the folder and `.png` itself).

## 1.17.13 — 2026-11-04

### Fixed
- **Crash at join in 1.17.12 (NullReferenceException in TextureSource, TesselateBlocksForInventory_ASync).** The after-load reload ran at BlockTexturesLoaded, while the game's own start-up tesselation was still running on its thread pool; the reload swapped textures under it. The reload now waits until the game reports that tesselation finished.

## 1.17.12 — 2026-11-04

### Fixed
- **Looks: the after-load reload works again.** It used the `.reload shapes` chat command, which threw before the player was in the world (so a game whose first shape load misses the hook kept the Middle look). The reload now goes through the game's own reload event.

### Changed
- **Doctor: the look trail also shows when the client side started, when the game's assets were in, and which thread each step ran on**, to pin down why some games load their shapes without going through the hook.

## 1.17.11 — 2026-11-03

### Fixed
- **Looks: no more needless shape reload after join, and the textures it adds really reach the atlases.** The after-join check ran at LevelFinalize, which can fire while the game's shape loaders are still running on their own threads: it saw nothing applied yet and ordered a reload that the hook was about to make unnecessary (that reload is what left the torch and a few blocks invisible). The check now runs once the game has finished loading shapes and textures. Baking into the atlases now goes the way the game does it (with the textures/ folder and .png), where `RuntimeBake` failed for every texture with "could not be found".

## 1.17.10 — 2026-11-03

### Fixed
- **Looks: a shape reload after join no longer makes the New-look blocks invisible.** 1.17.9 baked the look's textures into the atlases before the reload, but the reload runs the look hook again, which builds fresh texture entries, and those were the ones the atlas had never seen. The hook now bakes its own textures whenever the world is already in, so a look switch, the after-join safety reload and `.reload shapes` all leave every block drawn.

### Changed
- **Doctor: "Your look" lists what happened to the look on this computer, in order** (the early pass, each hook call with what it applied and baked, any switch and why). The client-log check also keeps the mod's own "Look:" progress lines, not just errors and warnings.

## 1.17.9 — 2026-11-03

### Fixed
- **Looks: the hook is now put on the game's own copy of its shape loader.** It was looked up by name across every loaded assembly, and when a second copy of the game's library is loaded (for a mod), the hook landed on that copy: present, verified, never called. It is now taken from the assembly of the game's running API, and the client log names the assembly hooked.
- **Looks: switching after join no longer leaves blocks invisible.** The after-join reload (and a look picked in `.vintagee`) now puts every texture the look uses into the game's texture atlases before reloading shapes; before, blocks using Vintage-E's own New-look textures (furnaces, collectors, condensers, the pedestal, the torch, the table) pointed at textures the atlas had never seen and went invisible, with an error per block in the client log.

## 1.17.8 — 2026-11-03

### Fixed
- **Looks: the hook that applies them could be gone while the doctor said it was in place.** Vintage-E removed its shape-loader patches when a client instance was disposed; when the game disposed the previous world's instance after the next one had started, the patches vanished and the look stayed Middle, while the "all applied" count never went down. The patches now stay for the life of the game (they do nothing without a live instance), they are verified as really present every time a client starts (and re-applied if not), and if a picked look still hasn't been applied by the time the world is in, the shapes are reloaded once through the hook. The client log says "Look: N of 3 shape-loader hooks in place".

## 1.17.7 — 2026-11-03

### Fixed
- **Looks: a second route.** The doctor on a real client showed the shape-loader hook was in place but never ran during loading. The look is now also applied in the game's AssetsLoaded step, right before shapes load, to every block, item and entity type the game already holds; the hook covers whatever arrives later. The doctor's "Your look" line now distinguishes "the hook never fired", "the hook fired but turned the call down (and why)", and how much the early pass covered.

## 1.17.6 — 2026-11-03

### Fixed
- **Looks:** picking a look in `.vintagee` now applies at once. Every block and item is remembered as the server sent it, put back, and the game's shapes are reloaded through the same hook that applies the look at join; before, a change only showed after leaving and rejoining, which read as "the look isn't changing". The doctor's "Your game" check now reports the look in use, where it came from (your setting or the server's default), whether the game's shape loading went through the hook, and how many models and textures were applied, so a look that stays Middle says why.
- **Matter armour tooltips** say what the durability bar means: 10,000 that never drops (hits don't wear it; the game only lets armour protect while its durability is above 0, so it has to have some).
- **Fruit tree cuttings and every other block that is nothing without its data** (111 of them with the test mods: cuttings, shields, cabinets, clutter, baskets...) are learned and created as their exact version, never as a blank block.
- **Clutter (aged chairs, barrels, paintings...):** the plain clutter block was priced from a trader's typed stack (998 EMC for every kind of clutter) and typeless clutter could be learned and created, showing as "game:clutter-" and placing a nameless block. Traders' typed stacks now price that version only (a material-specific value), the plain block falls back to the clutter default (32), a typeless clutter or tapestry is never offered or created, the Tome of Knowledge learns each creative version instead of the plain block, and the "learned" message names the version learned.

### Added
- **Everlasting Pitch Glue in the New look:** a 3D model, a wooden bucket full of dark pitch glue with iron bands and a stirring stick, built from the game's bucket, glue and plate textures.

## 1.17.5 — 2026-11-03

### Added
- **Everlasting Pitch Glue:** a gadget that repairs clutter (ruined furniture, banners, chest rubble) by the same step one portion of pitch glue would, paying what a litre of pitch glue is worth in EMC (32 by default) instead of glue. Never runs out. Made from 4 resin, 4 medium covalence dust and an alchemical coal.

### Fixed
- **Tapestries (and other blocks whose type lives on the stack):** they were learned as the blank block and created without their pattern. On the server the game hadn't resolved those blocks' creative stacks yet, so Vintage-E didn't see that they carry data; it now resolves them itself, and tapestries are recognised outright. Each pattern is learned and created as itself.

## 1.17.4 — 2026-11-03

### Fixed
- **Table and tablet window:** learning and burning show up at once. The server's answer now carries what was learned and the new balance, and the window applies it straight away instead of waiting for the player's data to sync back (which could take seconds).
- **Ring tool modes:** labels wider than the icon ("F+S", "1.5x") are shrunk to fit instead of being cut off.

### Changed
- **Void Ring reaches further than the Black Hole Band:** it pulls items from 12 blocks (the band from 7), worn and as the tablet's magnet.
- **Tooltips give the numbers:** every ring, stone, amulet, gadget, tool, Klein star, machine and furnace now says its ranges, costs, speeds and capacities in its tooltip (what the handbook already said), instead of "nearby" and "for EMC".

## 1.17.3 — 2026-11-03

### Fixed
- **Table and tablet window:** the EMC balance has its own line, with the known count under it, so a long number no longer runs into the learn and burn slots. Past what fits (billions), it shows a short form (1.23 billion).

## 1.17.2 — 2026-11-03

### Fixed
- **Doctor window:** lines that show an item icon are given the icon's height, so they no longer run into the buttons under them (seen under the blacklisted-ingredients check).

### Changed
- **The doctor no longer pauses the game.** Reports are built on a worker thread and the remapping a fix triggers runs there too; the world keeps ticking and the window shows "Scanning…" until the answer arrives.
- **Free-EMC check:** one line per item instead of one per recipe (18 kinds of fish all filleting into the same raw fillet were 18 lines); the line shows the recipe with the biggest gain and says how many more there are.
- **Meteorite stones are worth half a meteoric iron ingot (192):** two smelt into one ingot (384), and at the generic stone value of 1 that made 382 EMC out of nothing per ingot.
- **Carburising charges its fuel:** the stone coffin packs 40 pieces of fuel around 16 iron ingots, so blister steel now costs an iron ingot plus 2.5 of the cheapest coffin fuel (charcoal, coal or coke), not an iron ingot alone.

### Added
- **Doctor:** "Remove all N entries that match nothing and remap" under the settings-file check, next to the per-entry links.
- **Doctor window:** a Check-up button left of Back that returns to the doctor's first page; the Copy button says what it copies ("Copy this report").
- **Wording:** 269 of the doctor's texts rewritten in plainer words: one idea per sentence, "priced from a recipe that uses it" instead of "worked backwards", "fallback value" instead of "last-resort value", "copied from a look-alike variant" instead of "copied from variants", and every check header as "Topic: result".

## 1.17.1 — 2026-11-03

### Fixed
- **Doctor:** the check-up crashed with a player online (the players check walked the creative inventory, which has no slots on the server). Every health check now runs on its own: one failing is reported as a line, not as a failed diagnosis.

## 1.17.0 — 2026-11-03

### Added
- **Doctor: health checks** (`/emc diagnose health`, and one line each in the check-up): the game version against the one this build was tested on; whether the mod can write its data, cache and settings folders; what a join costs (table size and send time); the online players' data (EMC a real number, learned items that still exist, the exact-knowledge cap, tablet filters naming missing items); values that moved tenfold since the last mapping with the same mods; recipes whose ingredients all have values but whose output got none (the solver's loop guard or floor); items priced from a trader although a recipe exists; look-only variant groups whose members came out worth different amounts.
- **Doctor, your game:** hotkeys of other mods or the game bound to the same keys as Vintage-E's; other mods' Harmony patches on the game methods Vintage-E relies on (shape loaders, tooltips, inventories, damage), with their owners; and when client and server versions differ, what that difference breaks.

## 1.16.7 — 2026-11-03

### Fixed
- **Doctor window:** Run checks again, Back and Copy are now the same width (the game's button grows past a narrower fixed width, so they differed), and the question and next-step buttons under one heading are all the width of the widest, so they line up.

## 1.16.6 — 2026-11-03

### Changed
- **Doctor:** the "N things worth fixing, marked ⚠ above" line is gone; the chips at the top count the checks and each card says what to do.

## 1.16.5 — 2026-11-03

### Fixed
- **Doctor, start-up check:** mods the game skipped for a missing dependency were missed, because the game reports them before the line the check started reading from. Seen in the 50-mod test: 14 skipped mods went unreported.

## 1.16.4 — 2026-11-03

### Added
- **Doctor window:** an Info chip next to Passed, Warnings and Failed; click it to hide or show the informational checks. A chip whose checks are shown has a tint of its colour behind the words; a hidden one is plain. The Back and Copy buttons are the same width.

### Changed
- **Bug report:** the same facts in about half the lines: values out of line are one short line each (code, value, family middle, source), counts and families sit on one line, settings are `Name=value` on one line, and the double blank lines are gone.

## 1.16.3 — 2026-11-03

### Added
- **Doctor: what other mods did at start-up.** A new check reads the game's own start-up messages and reports, in plain words: mods the game skipped because something they need isn't installed (and what that is), other mods' errors while starting (which can stop the game from reaching Vintage-E's start-up step, so no values get mapped), failed JSON patches and recipes naming items that don't exist, each with what it means for the values and what to do. It is the first thing shown when there are no values at all.
- **Doctor:** reports when Vintage-E's own start-up steps crashed, when the mapping had to start late, and when another mod has taken the /emc command.
- **Doctor:** if the server doesn't answer in 12 seconds, the window says so (Vintage-E probably isn't running on the server) instead of waiting forever.

### Fixed
- **Start-up is harder to break from outside.** Each of Vintage-E's start-up steps runs on its own, so one failing no longer takes the rest down. If another mod crashes in the game's start-up step before the game reaches Vintage-E, the mapping now runs on the first game tick or when the first player joins instead of never, and the log and the doctor say why. The whole mapping is caught (not just the solver), so a crash in the value files, the cache, the stack data or the snapshot is reported as a mapping error rather than escaping into the game's start-up.

## 1.16.2 — 2026-11-03

### Fixed
- **Doctor window:** cards really open and close now, and the Passed/Warnings/Failed chips really filter. The drawn card background was marking every click on it as handled, so the click never reached the card header underneath.

## 1.16.1 — 2026-11-03

### Fixed
- **Doctor window:** cards open and close again (the window now rebuilds itself a frame after the click, not during it); the check's text no longer runs into its status dot; the header is plain text that opens the card when clicked anywhere on it.

### Added
- **Doctor window:** click the Passed, Warnings or Failed chip at the top to hide or show the checks of that kind.

### Changed
- **Doctor window:** no Close button at the bottom; the title bar's X (or Ctrl+H) closes it.

## 1.16.0 — 2026-11-03

### Changed
- **The EMC doctor has its own window.** A checklist instead of a wall of text: how many checks passed, need a look or failed, "Run checks again" and a progress bar at the top; one card per check with a coloured bar and dot, the check in words and an OK / Look / Problem badge; a card opens to show what was found, what to do, and buttons for the fixes and the reports it links to (green ⚒ for things that change the server). Sections and the questions sit between the cards; clicking an item opens its value breakdown in the text window. Back, Copy and Close as before. Ctrl+H opens and closes it.

## 1.15.9 — 2026-11-03

### Fixed
- **The doctor's check lines showed orange whatever they said.** Lines that can be expanded are links, and the game paints every link in its own orange; the meant colour is now kept, so a passed check (✓) is green, a problem (⚠) red-orange, item links and the questions at the bottom blue, and fixes green.

## 1.15.8 — 2026-11-03

### Added
- **Ctrl+H opens the EMC doctor** (`/emc diagnose`; admins), and closes it again when its window is on top. The key can be changed in the game's Controls under "Vintage-E: open the EMC doctor". Ctrl is part of the binding, so H on its own still opens the handbook. (Written for 1.15.5, but that release went out from another branch without it.)

## 1.15.7 — 2026-11-03

### Changed
- `modinfo.json` gives the mod's current GitHub address (github.com/Comp-any/Vintage-E) as its website instead of the old demonic69 one, so tools that read it (such as Vintage Auto Update) go straight to its releases. Nothing else changes.

## 1.15.6 — 2026-11-03

### Added
- **`/emc diagnose troubleshoot`** (also `novalue`, `help`, and the first question in the window): the seven-step walkthrough for "an item shows no EMC value", using what's known already (your game's table, the item you hold) and linking each step to the report or fix that does it. The README has the same list.

## 1.15.5 — 2026-11-03

### Changed
- **The check-up is a list of checks.** Each test is one line in the window (✓ passed, ⚠ found something, • a fact), and clicking it shows what it found and the fix; **Expand all** opens them all. The headers say the result in a few words ("Mod coverage: 4 mods have a value for less than three quarters of their content") and the explanations sit behind them. The file and the console still show everything.
- **A shorter bug report.** Results and facts only: no advice lines, no explanations, the mod list wrapped instead of one per line, one line per patching mod and per value out of line, the log without its plain-words meanings, and only the settings that differ from the defaults (a fresh install's report is a third of the length).

## 1.15.4 — 2026-11-03

### Fixed
- **Values driven to nothing by a loop that makes more than it takes.** With a mod that lets a copper shingle block be taken apart into 15 plates (the base game makes 4 blocks from 3 plates), every round of the mapping found copper plates cheaper, past the point where the loop guard looks, until they settled at a millionth - shown as 0 - and copper bits, sheets and blocks followed. A recipe that would push a value below the floor now counts as a loop, as does a value falling a thousandfold from its first derivation, so plates keep the value their ingot gives them. Found by the 50-mod server test.

### Changed
- The server test can run with the Mod DB's most-downloaded content mods (`topMods` input; `tools/ci_top_mods.py` leaves out libraries and APIs and adds the libraries those mods may need).

## 1.15.3 — 2026-11-02

### Added
- **`/emc diagnose trace <code>` (or hold it):** a value's whole chain, each item with where its value came from and, under it, the ingredients of the recipe that made it, down to the raw materials it rests on; the weak links (values worked out backwards from a recipe with several ingredients) are marked, with a suggested pin for each.
- **`/emc diagnose short`:** only the ⚠ lines and their fixes, for the console.
- **Apply all safe fixes** in one click: dead settings entries removed, disabled compatibility files switched on, the EMC table resent.
- **The check-up runs after every mapping** (`CheckupOnStart`, on by default): the server log says how many things are worth fixing, and admins who join are told too, when there are any.
- **Your game's log** travels with each click in the window: Vintage-E errors and warnings from `client-main.log` show in the "Your game" section.
- **What changed** now also says which mods were added, removed or updated between the two mappings (the mod list is kept with each snapshot).
- **Deeper checks** (`/emc diagnose checks`, summarised in the check-up): recipes that give more EMC than they cost (craft-and-burn for free; `profit` lists them all with the ingredient whose value is a guess or trader price), blacklisted ingredients that are the only thing a missing recipe waits for, containers in item-price mode that give their contents away (one click switches them), tool and armour families whose metal tiers are out of order, mapping time and frequency (a slow or repeated remap), the EMC table's size on the wire, tooltips that threw in your game (counted by item family), every skipped recipe with its reason (`skipped`), compatibility files that drifted from their mods (dead entries, new raw materials, with a draft to update), and values defined twice (two files, pin and base value, blacklist and allow). `/emc diagnose baseline` maps twice more to tell what your settings change from what your mods change against a fresh install.
- **Pins teach:** when a pin replaces a value that had been worked out backwards from a recipe, copied from a variant or taken from a compatibility file, the outcome says so, how many other items are valued the same way, and where the general fix belongs (the mapper, `neverAcross`, or the compatibility file), so the same problem isn't pinned item by item.

## 1.15.2 — 2026-11-02

### Added
- **`/emc diagnose watch`:** every refusal the transmutation table or tablet makes is kept (the last 300, always on), and this lists the recent ones grouped by reason - no value, no-transmute, contents, not learned, not enough EMC, too many exact versions... - each with what it means, which items and players, and the fix (pin, allow, learn, change the setting). Linked from the "won't burn or create" symptoms.
- **Suggested pins:** where the diagnosis says "give it a value", it now suggests one - the middle value of the item's valued variants, or of related items of the same mod - as a one-click pin, saying where the number comes from. A mod's report can pin every missing item that has a suggestion at once.
- **`/emc diagnose draftcompat <mod id>`:** writes a compatibility file for a mod whose raw materials have no value, `ModData/vintagee/vintagee-emc-compat-<modid>.json`: `requiresMod`, every raw material (a wildcard where a whole family is missing) with a suggested value and a `//` line saying where it came from, ready to adjust and post on the Mod DB page so it can ship with Vintage-E. The same values can be pinned on the server right away.

## 1.15.1 — 2026-11-02

### Added
- **`/emc diagnose` sees much more, and can fix what it finds.**
  - **Your game:** every click in the window carries your game's Vintage-E version, its copy of the EMC table (count and fingerprint), whether the look patches applied and whether the held item has the value tooltip. A version mismatch, a missing or stale table (with a one-click **Resend**) and a missing tooltip are each reported with their fix.
  - **Server log:** the Vintage-E errors and warnings in `server-main.log`, each with what it means in plain words.
  - **Other mods' patches:** which mods patch recipes, item processing (ground storage, squeezing, burning, drying), `emcValue` or Vintage-E's own files, and which ship their own value files.
  - **Values out of line:** items worked out backwards or guessed that sit more than 8× from the middle of their family, with the recipe that pulled them there.
  - **A mapping without other mods** (`/emc diagnose clean`): maps once more with only the base game's and Vintage-E's recipes and lists every base-game value that differs, grouped by the mod it comes through.
  - **Players** (`/emc diagnose players`, `player <name>`): EMC, items learned against the exact-knowledge limit, game mode, privilege, and whether they've learned what you hold.
  - **One-click fixes** (green ⚒ links): allow, unpin, remove a dead settings entry, take off the gray or no-transmute list, switch a compatibility file on, change a setting, map afresh, resend the table, learn the held item, or open the value editor. Each does its work and shows the report you were on again, with what happened at the top.
  - **Bug report** (`/emc diagnose bugreport`): versions, the mod list, the check-up, other mods' patches, outliers, the log lines and your settings in one text, saved to `ModData/vintagee/bug-report.txt` and ready to copy, with addresses, player ids and user folders taken out.
  - **Symptoms** (`/emc diagnose symptom`): ten sentences ("the tooltip shows a value but the table won't burn it", "it worked, then after a restart it didn't", "it works for another player but not me"...), each running just the checks for that situation.
  - **What changed** (`/emc diagnose changes`): the previous mapping's values are kept (`emc-snapshot.json`, also across restarts) and compared with the current ones: what gained, lost or changed a value, by family, with each value's origin.
  - **Next steps:** when a mod's items are missing because nothing the mapper reads makes them, the report says to post a comment on Vintage-E's Mod DB page asking for them to be covered, with the text and item codes to paste, how the other mod's author can help (`emcValue` attributes), and what to do meanwhile.

## 1.15.0 — 2026-11-02

### Added
- **`/emc diagnose`: finds out why EMC isn't working and says what to do.** It opens a window with a check-up of the whole mapping (is it mapped at all, did the last mapping fail and why, is the settings file readable, settings that switch most of the mapping off, settings entries that match no block or item - with the code they probably meant - unreadable custom recipes, compatibility files switched off, mods with poor coverage, value loops, the missing items by family and by reason) and then asks what you're seeing. Each answer is a link that opens a report for just that: **the block or item you hold** (blacklisted and by what, pinned to 0, gray-listed, nothing makes it, waiting on which ingredients - each with its own 'why?' - in a loop, other variants that do have values, settings entries that nearly match its code, and for an item that does have a value, why the exact stack you hold is worth something else: wear, contents without a value, a material without a value, Klein star contents, no-transmute, not yet learned), **everything from one mod** (its coverage, the compatibility file for it and its state, how many items nothing makes, how many wait on an ingredient and which ingredients hold back the most items, the loops, and every missing item with a 'why?' link), **values that come and go** (every reason a value can differ between stacks or players, how this server is set for each, and a comparison of the stack you hold with the plain item), or **every mapping check**. Every problem is marked ⚠ and followed by a → line saying how to fix it, with the exact code or command to use. Back returns to the previous report, Refresh asks again, Copy puts the text on the clipboard; the server also writes it to `ModData/vintagee/emc-diagnose.txt`. From the console: `/emc diagnose [hand|<code>|<mod id>|mods|sporadic|mapping]`, with the answers written as the commands that open them. Admins only. `/emc diag`, `/emc doctor` and `/emc selftest` are the same command.

## 1.14.1 — 2026-11-02

### Fixed
- **The New look's blocks and items were invisible** (only their outline showed). A player's game loads block and item shapes as soon as it receives them from the server, before mods get their usual chance to change things, so the New models were never loaded. The look is now applied right as the game loads those shapes. Middle and Original (textures only) weren't affected.

## 1.14.0 — 2026-11-02

### Changed
- **Each player picks their own look.** Looks are now applied on each player's own computer: open **`.vintagee`** and pick **New**, **Middle**, **Original** or **the server's default** from the Look drop-down, then leave the world and come back (single player and multiplayer alike; no server restart). The server's `Look` setting is the default for players who haven't picked one, and changing it reaches players the next time they join.
- **New is the default look everywhere**, including worlds that already had Vintage-E, unless the server's `Look` setting or a player's own choice says otherwise. (1.13.0's per-world `Auto` is gone; a config that says `Auto` means New.)
- **Outlines fit the models**: in the New look, a block's selection outline is sized to its model (the torch, chest, pedestals, table and fire pits no longer show a box that doesn't match). Collision stays the same in every look, so everyone bumps into the same thing whatever they see.
- **`Look` is a drop-down in the `/emc configure` window**: New, Middle or Original, each with a short explanation. Typed (`/emc configure Look ...`), it now refuses anything that isn't one of them.
- The release zip carries `moddb.json` with the mod's Mod DB page number.

## 1.13.0 — 2026-11-01

### Added
- **A new look, `New`: models that blend in with Vintage Story.** Rings, stones, amulets, gadgets, Klein Stars, the Philosopher's Stone, matter, fuels, covalence dust and the tablet become 3D models, and the transmutation table, pedestals, interdiction torch, matter furnaces, alchemical chest, collectors, relays, condensers and nova catalysts get models of their own, built mostly from the game's own planks, metal plates, polished stone, gems, linen, leather, paper and candles. Crystals glow; alchemical bags are the game's linen; dark and red matter (on tools, armour, blocks, pedestals and furnaces), fuel blocks and covalence dust get new textures in the game's style. See the README for what each looks like.

### Changed
- **New worlds get the New look; worlds that already had Vintage-E keep the flat look (now called Middle).** Each world remembers its look the first time it runs 1.13.0, so nothing changes in a world you're already playing.
- **The `ProjectETextures` switch is now the `Look` setting**, whose default, **`Auto`**, uses each world's own look; **`New`**, **`Middle`** (Vintage-E's own flat textures, the look until now) or **`Original`** (ProjectE's original textures, what `ProjectETextures` did) use that look in every world. A server that had `ProjectETextures` on gets `Original`. Change it with `/emc configure Look New` (or `Middle`, `Original`, `Auto`); it takes effect the next time the server starts.

## 1.12.1 — 2026-11-01

### Fixed
- **Fish with Primitive Survival.** Primitive Survival adds fish eggs to what adult fish are processed into, and the eggs only get a value from its compatibility file, so adult fish (and their taxidermy) were copied from the juvenile's value (a largemouth bass 24 instead of about 118) and 25 live fish had no value at all. Raw and taxidermied fish no longer copy values across ages (`fishraw:age`, `taxidermy:age` in `neverAcross`), and ratio rules run once more after `defaultValues`, so live fish follow their raw fish again.

## 1.12.0 — 2026-11-01

### Added
- **Compatibility values for other mods.** Vintage-E now ships `assets/vintagee/config/vintagee-emc-compat/<modid>.json` files for Primitive Survival (fish, crabs, snakes, worms, trophies, relics), Wildcraft: Trees and Shrubs, Wildcraft: Fruits and Nuts, Butchering (carcasses, blood, offal, sinew, prime meat, ivory), From Golden Combs and Expanded Matter. Each loads only when its mod is loaded, and its values are a **last resort**: a recipe, trader price, ratio rule or variant that values an item always wins, so the files only fill in raw materials nothing makes (anchored on the base game's values: a fish 24, a hide 16–80 by size, a crushed ore one nugget...). Any value file with a `"requiresMod"` key works the same way.
- **The server says when compatibility values are in use**: in its log, and in the chat summary players get when EMC is mapped (admins are pointed at `/emc compat`).
- **`/emc compat`** opens a window of every compatibility file: whether its mod is loaded, whether it's disabled, how many items it valued, and a Disable/Enable switch that remaps. `/emc compat disable|enable <name>` does the same from the console, and the files to leave out are the new `DisabledCompat` setting (`/emc configure`).

### Changed
- `defaultValues` and `relativeValues` now record which file valued each item, and `litreValues` work in last-resort files too.

## 1.11.0 — 2026-10-23

### Added
- **A Learn slot in the transmutation table and tablet**, next to Burn: drop an item on it to learn it and keep it, like the slots around ProjectE's circle. (Burning gives an item's full value back, so learning without burning costs nothing extra either way.)
- **`/emc learn hand`** (or just `/emc learn`) learns the held item, for everyone now: anything the table could burn. Admins can still learn anything.
- **Hoppers and chutes feed the transmutation table.** Point one into a table and it burns what comes in into the table owner's EMC and teaches it, up to 16 items a second while the owner is online (otherwise the items wait in the table). The owner is whoever placed it; a table placed before this version belongs to the next person to open it. Looking at the table says whose it is and what's waiting. It only takes things it can burn, and nothing comes back out of it.

### Changed
- **Clothes are worth their condition**: a coat at 40% condition is worth 40% of a new one (with `DurabilityScalesEmc`, like tools' durability). Clothes made in the table come out new (100%) instead of getting the game's random worn condition. `/emc dump hand` shows the condition step.
- **With `ProtectContainersWithContents` off, burning a container also gives what's inside** (it used to give only the empty container, and the contents were lost). The table, condensers and the hopper feed all count it.
- **EMC numbers show up to two decimals** (`1,234.56`), cut off rather than rounded, so a total never shows more than you have. Fractions were always kept; numbers of 100 and up just didn't show them.
- **The transmutation table is a thin slab on the floor**, like ProjectE's, instead of a table with legs.
- **Thatch has a value** of its own (0.5, like dry grass), so it's valued whatever else a server's mods do to thatch roofing.

### Fixed
- **The philosopher's stone is no longer used up making a transmutation table** (it already stayed in every other recipe).
- When the table says something has no EMC value but your game showed one, the server now writes what it has for that item to its log and sends you its values again, in case yours were out of date. The message names the item's code too.

## 1.10.1 — 2026-10-22

### Fixed
- **The flying wind no longer plays when another mod makes you fly** (an angel belt, say). With `ProjectESounds` on, ProjectE's wind loop now only plays while Swiftwolf's Rending Gale is what's keeping you in the air.

## 1.10.0 — 2026-10-20

### Added
- **`/emc dump hand` opens a window** that explains everything that makes up the held item's value, step by step with the numbers:
  - what the one you hold is worth: a Klein Star's stored EMC, what a container holds or what an item is made of (and its contents mode), its **durability** (e.g. `Durability 120/240: worth 50% of new: 64 x 50% = 32`, or that `DurabilityScalesEmc` is off), how many are in the stack, and whether it's a liquid;
  - where the plain item's value comes from: the value file and line, the server config's `BaseValues`/`FixedValues` (set by hand), the item's own mod, a trader price, a guess, or the recipe, with each ingredient's value and the sum (the cheapest of several that fit, free ingredients, the drying-time bonus from `TransitionEmcPerDay`, what's given back, how many it makes). Values worked out backwards or shared out between several products say so, with their sums;
  - the other ways of making it and what each would cost;
  - for something with no value, every way of making it and which ingredients have none (two levels down), and the value loop it's stuck in;
  - whether it's on the blacklist, the gray list or the no-transmute list, and whether you know it.
- Click any block or item in the window to see its own value explained (**Back** returns). **Find** keeps the sections that mention what you type. **Copy** puts the text on the clipboard, **Set value** opens the Ctrl + K box for it, **Handbook** opens its page and **Refresh** asks again after you change something. The same text is still written to `ModData/vintagee/emc-dump-<item>.txt`.
- **`/emc dump <code>`** explains any block or item without holding it (`/emc dump game:ingot-copper`).
- **The Ctrl + K box has a "Why this value?" button**, which opens the window for exactly what's under the mouse (its wear and contents count).
- **`/emc loop` opens a window too**: each value loop with its items as icons you can click, which recipe makes each from the next for short loops, and the settled loops with the values they kept. Find shows only the loops with the item you type. If the values came from the cache, they're worked out again first (the cache doesn't keep the recipes the loops are found from).

## 1.9.3 — 2026-10-20

### Fixed
- **`/emc loop` showed nothing in chat.** Chat reads messages as the game's text markup, where the `->` between items (and the `<value>`-style placeholders in `/emc help` and `/emc configure`) look like broken tags, so the whole answer was dropped. Every `/emc` answer is now escaped for chat. `/emc loop` and `/emc dump hand` also send their answer a line at a time (a long loop is shortened to its first items, `... (12 more)`), and the full text is still written to the file named at the end.

## 1.9.2 — 2026-10-18

### Fixed
- **Rings really go in the hand slot now** (and Klein Stars in the emblem slot). Clothing slots only take items marked as wearable, which they weren't, so the slot turned them away even though they were meant for it.
- **Swiftwolf's Rending Gale in shield-only mode no longer speeds you up.** The speed you pick is for flying (and running) with flight on.
- **The shield keeps creatures further away**: 8 blocks instead of 5, and it pushes ten times a second instead of twice, cancelling any step towards you, so melee creatures can't reach you between pushes. The Interdiction Torch pushes the same way.
- **The Ignition Ring's fireball sets things alight.** Creatures it hits burn their full time, things that can be lit (firepits, torches, bombs, nova explosives) are lit as if you held a torch to them, and wood and anything else that burns catches fire, as with the game's own fire. Land claims are respected.
- **Rings and other items on a pedestal stand upright and face you**, swaying a little, instead of spinning at an odd angle.

### Changed
- **Divining Rods look deeper**: 16, 32 and 128 blocks (were 3, 16 and 64). **They wear out**, after as many uses as 10x their EMC value (about 90, 230 and 4,350 uses with the default values).
- **The Mercurial Eye has 5x5, 7x7 and 9x9 modes** as well as 1x1 and 3x3 (tool-mode key). The bigger squares only change blocks like the one you clicked.

## 1.9.1 — 2026-10-18

### Added
- **The Ctrl + K box has switches for the blacklist, the gray list and free ingredients**, set to how the item is now. Tick or untick any of them, change the value or not, and press **Save**: the server applies it all and works the values out once. A value is only saved when you change it, so ticking a box doesn't also pin the item's current value. Where a value file (or a wildcard) puts an item on the gray list or makes it a free ingredient, the box says that unticking there can't undo it.

### Changed
- **Lore paper is blacklisted** again, with the rest of the lore.
- `/emc configure` shows long lists and tables 100 lines at a time, with **<** and **>** to page through them and a **Find** box that shows only the lines containing what you type. Edits on each page are kept until you save.

### Fixed
- **The `FixedValues` page of `/emc configure` was a black box** once it held a few hundred values: the editor drew the whole table into one picture, taller than the graphics card allows. It now only holds a page at a time.
- The note on free ingredients in the value file said the illuminal divergence manifold only comes from ruins. It's a story reward: Tobias gives it to you after you bring him the lens from the Devastation, along with the blueprint.

## 1.9.0 — 2026-10-17

### Added
- **Set a value from anywhere (admins).** Hover a block or item and press **Ctrl + K**: a small box shows its value and lets you set one (saved like `/emc set`) or **Unpin** it again. It works on inventory and container slots, the handbook (item pictures on a page, or the page's own item), any other window, the block you're looking at, and the held item. Change the key in the game's controls.
- **Hand-written recipes.** `/emc recipe` opens a window to tell the mapper about things it can't see being made, like other mods' boats: put the result in the first slot and its ingredients in the others by clicking them with an item held on the mouse (pick a slot to change its amount), or edit the recipe line by hand, wildcards included (`game:plank-*`). The server checks each recipe against the mapper, saves it to the new `CustomRecipes` setting and works out the values again; recipes it can't use are refused with the reason. Saved recipes can be edited or removed there, or with `/emc recipe add|remove|list` from chat. Value files can carry them too (`recipes`).
- **Constructions are found by themselves.** Things built in stages (like sailboats on rollers) from other mods, such as Shipwright's, are matched to the item they make by name, so they get a value without a `constructions` rule.
- **Gray list.** For blocks/items nothing makes yet, but that a mod might later (uncraftable blocks, say): gray-listed ones are left out of `/emc missing` and never given a guessed value, but get one as soon as a recipe makes them. `/emc graylist` opens its window (select, take off, or untick **Hide missing** to add missing ones), `/emc graylist add|remove` does the held item, and the missing window has a **Gray-list it** button. Saved as `GrayList`; value files can have `grayList`.
- **Blacklist only a mod's missing items.** With a mod picked in the `/emc missing` filter, **Blacklist its missing** blacklists just that mod's missing blocks/items by their own codes, instead of the whole mod with a wildcard, so the values its other items already have stay.
- **Watch of Flowing Time indicator.** While the watch is on, an icon on screen shows how fast time runs (`Time x10`), and the watch glows. Type `.vintagee` in chat for this computer's settings: turn either off, and set the icon's size and position and the glow's colour.
- **Nutrition from the Body and Life Stones.** A new tool mode feeds you through the game's hunger, so your food groups fill up too (the emptiest first), for 1 EMC per saturation instead of 0.5. A stone on a pedestal follows its mode.
- **Bigger Alchemical Bags.** Upgrade an Alchemical Bag with 4 dark matter for a 48-slot Dark Matter Alchemical Bag, and that with 4 red matter for a 64-slot Red Matter Alchemical Bag. Upgrading keeps what's in the bag.
- Pedestals show the item on them floating and turning above them.
- Energy Condensers show how much EMC a second their collectors and relays are giving them.

### Changed
- **Shorter tooltips.** Vintage-E's items keep a one-line description in their tooltip; the full details are on their handbook page, under **How it works**.
- **Rings go in the hand slot**, with gloves and other mods' rings, instead of the arm slot. Rings already worn on the arm keep working there.
- **Nova Catalyst and Cataclysm are lit like the game's bombs**: hold right-click on them with a torch or a firestarter. Sneak + right-click with an empty hand no longer lights them.
- The **illuminal divergence manifold** (translocator part) is a free ingredient, so the rickety translocator gets a value.
- Tooltips of lenses, amulets and the Ignition Ring name the key the fire-projectile control is bound to now, instead of always saying R.
- The Destruction Catalyst's and Catalytic Lens's charge labels show what the tunnel costs at most, so the Catalytic Lens's charges 3–7 no longer look the same. (Its shot stops growing at charge 3, the Hyperkinetic Lens's biggest; the tunnel keeps getting deeper.)
- In the `/emc missing`, `/emc blacklist`, `/emc notransmute`, `/emc graylist` and `/emc contents` windows, picks are kept when you change the filters; the selection line now says how many of them the filters are hiding, and the button that drops them all is labelled **Clear selection** (it was **Clear**).
- The `/emc configure` editor scrolls to keep the line you're typing on in view.

### Fixed
- **Full gem armour (and Swiftwolf's Rending Gale) stops fall damage again**: Vintage-E's protection now gets its turn before the game takes the damage off. The same goes for fire protection.
- **Evertide and Volcanite Amulets on a pedestal change the weather.** The game's weather command needs a player to run it, so it did nothing; the pedestal now sets the rain directly. With several pedestals, rain wins; taking the amulet off (or the pedestal unloading) gives the weather back to the game.
- **Energy Condensers fed by collectors and relays** show and keep the EMC they're given; before, their window and info only caught up when they made something.
- Archangel's Smite arrows look like arrows and point where they fly; lens, fire, water and lava shots show their whole picture instead of one corner of it.
- The cooked item on a Dark/Red Matter Furnace no longer jumps up for a moment when cooking finishes.
- The tablet's magnet filter text no longer runs into the filter slots.

## 1.8.0 — 2026-10-17

### Added
- **Magnet for the Transmutation Tablet.** The tablet window has a magnet slot: put a Black Hole Band or Void Ring in it and, while you carry the tablet, items on the ground within 7 blocks that pass its filter are pulled in and transmuted into your EMC (and learned), like burning them at the table. The filter is a row of 9 slots: **Pull: only these** (an empty filter pulls nothing) or **Pull: all except these**. Click a filter slot while holding an item to add it; click with an empty hand to clear it. Things you just threw away are left alone for a few seconds. Everything is stored on the tablet.
- **Sorting** in the transmutation window: most EMC first, least EMC first, name A to Z, name Z to A.
- **Forgetting asks first.** Ctrl + right-click on a known item opens a confirmation before it's forgotten.
- **Value loops.** The mapper finds rings of unvalued items that are each only made from the next (A needs B, B needs C, C needs A), which is why none of them can get a value. The login message says how many there are, **`/emc loop`** lists each one from its first item (`a -> b -> c -> a`) and writes them to `emc-loops.txt`, and the missing window says when an item is stuck in one. Recipe loops that kept making each other cheaper (and were settled by keeping their first value) are listed too.
- **`/emc dump hand` explains missing values**: every way the mod knows of making the item, which ingredients have no value and why (two levels deep), whether it's blacklisted or a free ingredient, and the value loop it's in. If the values came from the cache, it works them out again first so it can explain them.
- **`/emc notransmute`**: a list of blocks/items that keep their EMC value (recipes still use it) but can't be burned for EMC, learned or created, at the table, in condensers, by the Gem of Eternal Density, the Mercurial Eye or the tablet's magnet. The window works like `/emc blacklist`: tick **Show valued items** to pick some and press **Stop transmuting**; select listed ones and press **Allow transmuting**. `/emc notransmute add|remove` does the held item. Saved as the `NoTransmute` setting; such items say so in their tooltip.
- **Free ingredients**: blacklisted (no value, can't be burned or created) but free in recipes that use them. The customized translocator schematic is one by default. Add more with the `FreeIngredients` setting or a value file's `freeIngredients`.
- **Red Matter Pedestal**: twice the reach and twice the effect of the Dark Matter Pedestal (crafted from one, with red matter and red matter blocks).
- **Reset settings to their defaults**: in the `/emc configure` window, every changed setting has a **reset** link on its row and the selected one has **Reset to default**; **Reset all** puts every setting back (both ask first). From chat: `/emc configure <setting> default` and `/emc configure resetall`.
- **Shift-click** in the `/emc missing`, `/emc blacklist`, `/emc notransmute` and `/emc contents` windows selects everything between the last name you clicked and this one.

### Changed
- The bone arrow is worth the same as the flint arrow, whatever that works out to.
- The rickety translocator and the illuminal divergence manifold are off the built-in blacklist.
- The **Tome of Knowledge** is creative-only: it has no recipe and no EMC value, only works in creative mode, and only teaches what's in the creative inventory and can be transmuted.
- **The transmutation window is much faster** with many known items: each known item is looked up once and kept, so opening the window and typing in the search box only filter and sort. The server also checks knowledge with a lookup set instead of searching the whole list.
- `/emc dump`, `/emc dump hand` and `/emc loop` say in chat where their file is. All files (CSV lists, dumps, loops, the self-test and the cache) now go to `VintagestoryData/ModData/vintagee/` as documented; before, they went to `VintagestoryData/vintagee/`, which you can delete.

### Fixed
- The `/emc missing` and `/emc blacklist` windows no longer crowd or overlap: the summary is shorter and every text is measured, so the filters, buttons and hints each get their own row whatever the text length or GUI scale. The same for the `/emc contents` and `/emc configure` windows.
- `/emc configure` no longer jumps back to the top of the list when you click a setting or save.
- Items cooked on a spit no longer float above the Dark/Red Matter Furnaces: they lie on the furnace (it has no spit).

## 1.7.0 — 2026-10-16

### Added — more ways to work out EMC values
- **Placement states are worth exactly what they turn back into.** A block that only exists placed (facing another way, snow-covered, a fence piece joined to its neighbours, an open gate) gets the value of the item you get when you pick or break it, instead of a guess.
- **Smarter variant guesses.** Values are now copied using the variant groups each block/item type defines. They are copied freely across groups that only change the look or placement (rock, colour, wood, facing, snow cover...). They are never copied across groups that change what something is: ore, metal, mold type, and families like ores, crystals, clutter, boats and gadgets. Before, cinnabar was priced like gold-bearing quartz, platinum ingots like gold, and a black axe mold like an anvil mold. Things that can't be valued honestly now show in `/emc missing` instead. Groups in neither list (clothes types, for example) still get a guess, now the middle value of the variants rather than the highest.
- **Other mods' variants of base-game families** (their own wood types for the game's logs, say) borrow the base game's value when nothing else values them.
- **Fuel and food estimates** for anything nothing else can value. Fuels are valued by how hot and how long they burn, at the rate charcoal and coal are valued. Food is valued by how filling it is, at the rate of valued food of the same kind. Turn it off with `EstimateFuelAndFood`.
- **Values are worked out in stages.** The recipe graph is solved again after each step (ratios and trader prices, look/placement variants, family defaults, other variants, fuel/food), so anything made from newly valued things gets its real recipe value before a rougher step guesses at it. This fixed the Destruction Catalyst and the Hyperkinetic and Catalytic Lenses, which were guessed from the Tome of Knowledge (1,458,679 EMC) instead of costed from their recipes.
- **Beehive kiln firing** is read. Brown, gray, cream, orange and tan shingles, bricks and pottery come out of the kiln. Before, they were priced from trader sales or copied from another colour (a brown clay roof was 6x a black one, tiles 4x what their clay costs). Now they all cost the clay they're made of.
- **Things built in stages**: sailboats are built on rollers from logs, firewood, about 300 planks, support beams, rope and linen. They're now worth what those stages take (an oak sailboat is about 12,700 EMC). Other mods' stage-built things can be added with a `constructions` line in the value file.
- **Carburizing** (iron to blister steel in the stone coffin) is read, for mods that add carburizable items.
- **Crucibles of molten metal** count their metal (100 units = one ingot) in item + contents mode.
- **Cheese slices** are worth their share of the wheel. Before, 2- and 3-slice cheeses were worth a whole wheel.
- **Mineral defaults** for fluorite, kernite, phosphorite, corundum and graphite, and thatch's value for aged thatch roofs. Before, those ores were copied from anthracite and the roofs had none.
- Ratio rules are applied again after trader prices, and fuel/food estimates only apply to real inventory items (not a growing crop or a pit kiln).
- **Why something has no value**: `/emc missing` shows a reason under each entry (nothing makes it, or which ingredient has no value), and `emc-missing.csv` has a `why` column. In the base game only 19 items are left, and none of them can be crafted. They are the Erel and bone arrows, the Erel spear, four boss-themed figureheads, platinum, uranium and stainless steel items, cupronickel nails, crushed peridotite and the translocator schematic.
- `/emc dump` says which step valued each item, and why a guess was made (`differs in: rock`).
- **Show blacklisted / Hide missing.** The `/emc missing` window has a **Show blacklisted** switch that mixes everything on the blacklist into the list, tagged in red, with a **Remove from blacklist** button for them. The `/emc blacklist` window has the mirror: untick **Hide missing** to mix in everything that has no value, tagged in amber with the reason, and blacklist them from there. Both switches are remembered until you quit.

### Added — items that hold things or keep their material
- **Three modes** for every block/item that holds things (buckets, jugs, pots, bowls, crocks, barrels, bags) or keeps what it's made of on the item (round shields, lanterns, chests, clutter, chiseled blocks):
  - **Item only:** burns and is created as the plain item. A container that still holds something won't burn.
  - **Item + contents:** worth the item plus what it holds or is made of, and you learn and create exactly that version.
  - **Item price only:** exactly that version, but it costs and burns for the item alone; its contents are free.
- **Built-in defaults** only where they make sense. Containers are item only. Items whose material or type lives on the item, and chiseled blocks, are item + contents, because a plain copy of those would be the wrong or default version.
- **Each material is its own value.** A round shield ranges from 289 (tin bronze) to 4,104 (gold). Chiseled blocks are worth their voxels of each material. Containers in item + contents mode add what they hold (meals and pies times their servings).
- **Copies come out new:** no wear, freshness or clothing condition is copied. Condensers follow the same modes for their target.
- **`/emc contents`** opens a window listing every such block/item with its kind and mode, where it came from (default or set by you), search and filters by mod, kind and mode. Select several and switch them all to item only, item + contents, item price only, or back to the default. `/emc contents <item|full|itemprice|default>` sets the held item. Saved to `StackDataModes`; applies at once, no remap.
- The transmutation grid shows each exact version as its own entry. **Ctrl + right-click forgets an entry.** Each player can know up to `MaxExactKnowledge` (500) exact versions.
- `/emc dump` also writes `emc-contents.csv`: every such item, its mode and its material values.

### Added — ProjectE's original textures and sounds
- **`ProjectETextures`** (off by default) swaps Vintage-E's textures for ProjectE's wherever ProjectE has one: rings, stones, amulets, gadgets, matter, fuels, covalence dust, alchemical bags, blocks, machines, the transmutation table, nova catalysts, the interdiction torch, projectiles, and the matter look of tools, armour, the pedestal and the furnaces. Rings and stones light up while switched on, and the Ring of Arcana and Swiftwolf's Rending Gale show their mode, like in ProjectE. Condensers and the alchemical chest use faces cut from ProjectE's chest textures. It's applied by the server at start-up, so players see it without setting anything.
- **`ProjectESounds`** (off by default) plays ProjectE's eight sounds for what ProjectE plays them for: switching rings on (heal) and off (uncharge), lens and ring shots (power), the Destruction Catalyst and area mining (destruct), the Philosopher's Stone and lava (transmute), water (water magic), stones and pedestals healing (heal), putting a ring on a pedestal (charge) and taking it off (uncharge), and a looping wind while flying with Swiftwolf's Rending Gale. It applies straight away.
- Both are in `/emc configure`. The files are ProjectE's, under its MIT licence (see THIRD-PARTY-NOTICES.md), copied by `tools/import_projecte_assets.py`.

### Added — settings in game
- **`/emc configure`** opens a settings window: every setting, what it does, and an editor that fits it (a switch, a number box, or one entry per line for lists and tables). Save checks the value, writes `ModConfig/vintagee.json` and applies it straight away; settings that change values remap them.
- From chat: `/emc configure list`, `/emc configure <setting>`, `/emc configure <setting> <value>`, list `add`/`remove`/`clear`, table `set <key> <value>`/`remove <key>`/`clear`, and `/emc configure reload` after editing the file by hand. `/emc config` works too.
- Admins are told about `/emc configure` when they join.

### Changed
- **The Repair Talisman also restores clothing condition**, on clothes you wear or carry and for players near it on a pedestal: 1% a minute by default. `RepairTalismanRepairsClothing`, `RepairTalismanClothingPercentPerMinute`, `RepairTalismanClothingMinCondition` and `RepairTalismanClothingMaxCondition` turn it off, set the speed, leave badly worn clothes for a sewing kit, and set where it stops.

## 1.6.0 — 2026-10-14

### Added
- **Wear your Klein Star and rings**: a Klein Star goes in the **emblem** slot and shows on your chest; the Black Hole Band, Swiftwolf's Rending Gale, Harvest Goddess Band, Ignition Ring, Zero Ring, Ring of Arcana and Void Ring go in the **arm** slot and show as a band with its gem on your wrist. Worn, they keep working: rings keep their effects and a worn star's EMC still pays for rings and gadgets. Switch a ring on or off before you put it on (right-click still toggles it in your hand).
- **Swiftwolf's Rending Gale speed**: the tool-mode key now also picks 1x, 1.5x, 2x or 3x speed, for running and flying. Flying costs 6.4 EMC a second x your speed; running faster than normal costs 6.4 EMC a second x (speed - 1) while you move.
- **Select several entries** in the `/emc missing` and `/emc blacklist` windows: click names to tick them, or **Select shown** for everything the search and filters show, then give them all one value, blacklist them or take them off the blacklist in one go.
- **Blacklist a whole mod** from those windows: pick the mod in the mod filter and press **Blacklist whole mod** (saved as `modid:*`; **Unblacklist whole mod** undoes it). The base game can't be done as a whole.
- **`/emc dump hand`**: the held item's value, how it was worked out, and what each of its ingredients is worth, in chat and in `ModData/vintagee/emc-dump-<item>.txt`.
- `emc-values.csv` has a name column, and `/emc dump` also writes `emc-blacklisted.csv`.
- **Recipes**: 4 emeralds into 1 diamond and 1 diamond into 4 emeralds with the philosopher's stone, like iron and gold.
- **Values**: live fish (the same as the raw fish), Jonas parts 1,024, Jonas sub-assemblies 2,048, the night vision mask 4,096 and its upgrades 1,024, loose paper found in ruins (the same as parchment), metal parts and metal scraps 64 if nothing else values them, and shields from any mod 256 if nothing else values them.

### Changed
- **Matter and gem armour are silent**: no more metal clanking when you walk or run in them.
- **Creatures and NPCs from every mod, and maps from every mod**, are blacklisted (before, only the base game's). They're creative-only. Live butterflies and fish stay valued, since you can catch them.

## 1.5.0 — 2026-10-14

### Changed — closer to ProjectE
- **Matter furnaces now work like the game's firepit**: same window, fuel slot, cooking pots, crucibles and spits, lit with a firestarter or torch. The Dark Matter Furnace burns fuel 1.4x hotter, makes it last 3x as long and cooks 4x faster; the Red Matter Furnace 2x hotter, 4x as long, 12x faster. Collectors and relays next to one can keep it burning on EMC (2 or 4 EMC a second). Furnaces placed in 1.4.0 turn into the new ones by themselves; anything that was in them drops on top.
- **Hyperkinetic and Catalytic Lenses** shoot an explosive charge that flies straight and blows up where it hits, like ProjectE's. Pick the charge with the tool-mode key: radius 4, 6, 8 or 10 for 384, 768, 1,536 or 2,304 EMC. The Hyperkinetic Lens shoots on right-click; both shoot with the new **fire-projectile key (R)**, which you can rebind in the controls.
- The **Catalytic Lens** and **Destruction Catalyst** dig ProjectE's 3x3 tunnels: 1, 4, 8 or 16 deep for the catalyst, 1 and then 16 to 64 for the lens, 8 EMC a block. What they break drops where you clicked.
- **Klein Stars** use ProjectE's own artwork.
- **Swiftwolf's Rending Gale lets you fly** (jump to rise, sneak to sink) and has ProjectE's shield, which pushes hostile creatures and arrows away within 5 blocks. Pick flight + shield, flight or shield with the tool-mode key. Flying and the shield each cost 6.4 EMC a second, the ring switches off when you run out, and falling doesn't hurt while it's on or for 15 seconds after you stop flying. The 40% run speed bonus is gone.
- **Ring of Arcana**: switch each of its four effects on or off on its own with the tool-mode key, instead of only one at a time. It's free, like ProjectE's, and fire can't hurt you while you carry it.
- **Ignition Ring** and **Volcanite Amulet**: fire can't hurt you while you carry them, on or off.
- **Harvest Goddess Band** also harvests ripe crops, still grows crops slowly (for free) when switched off, and right-clicking farmland plants the seeds you carry up to 8 blocks around.
- **Black Hole Band**: right-click a water or lava source to remove it; pulls items within 7 blocks.
- **Repair Talisman** works whenever you carry it.
- **Archangel's Smite** fires homing arrows (3 damage each, costing what an arrow is worth): one on right-click, a volley of 10 on left-click.
- **Evertide and Volcanite Amulets** shoot water and lava with the fire-projectile key. The Ignition Ring (and the Ring of Arcana) shoot a fireball.
- **Pedestal**: an Evertide Amulet on it makes it rain, a Volcanite Amulet clears the sky; the Zero Ring also puts out burning creatures, the Harvest Goddess Band also harvests, the Watch also slows hostile creatures, and the Black Hole Band fills containers on any side. It now takes every ring, stone, amulet, talisman and watch.
- The **Watch of Flowing Time** now actually changes the flow of time. While it's on, time runs 10x faster for the whole world (crops, cooking, curing, drying, day and night), as when everyone sleeps, and crops near you grow faster still. The tool-mode key switches it to slow time: days last 3x longer and hostile creatures near you are slowed. It costs EMC every second it's on and stops when you run out. Before, it only grew nearby crops.
- **Interdiction Torch** is brighter: light level 20 (a torch is 14).
- Every block and item description now says what it does with the real numbers: rates, capacities, costs, ranges, temperatures.
- Emeralds are worth a quarter of a diamond (2,048 EMC).

### Added
- **Void Ring** (Black Hole Band + Gem of Eternal Density + 2 red matter): pulls in items, condenses junk, and sneak + right-click teleports you up to 64 blocks.
- **`/emc add <amount> [player]`** and **`/emc remove <amount> [player]`**: change a player's personal EMC (yours if no name is given). `/emc give` still works.
- **`/emc blacklist`**: the same window as `/emc missing`, listing everything on the blacklist. Select something to give it a value or take it off the blacklist. The `/emc missing` window gets a **Blacklist it** button. Changes are saved to the server config (`Blacklist`, and the new `Allow` list for exceptions to the built-in blacklist).
- Settings: `WatchChangesWorldTime` (turn off to keep the watch's effect local, e.g. on busy servers), `WatchSpeedUp` (default 10) and `WatchSlowDown` (default 3).

### Fixed
- **Rendered fat** and anything else cooked into an item in a cooking pot (linseed oil...) now gets its value from the pot recipe. Before it could be valued backwards from something else it's used in (one world had rendered fat at 2,494 EMC).
- The **altar** had no value and didn't show up in `/emc missing`, because it was blacklisted with the story blocks. It now has 64 EMC.

### Credits
- The Klein Star textures are ProjectE's (MIT licence); see THIRD-PARTY-NOTICES.md.

## 1.4.0 — 2026-10-13

### Added — the rest of ProjectE
- **Klein Stars** Ein, Zwei, Drei, Vier, Sphere and Omega (50,000 to 51,200,000 EMC): portable EMC. Right-click to empty one into your EMC, sneak + right-click to fill it. Rings and gadgets draw from stars you carry once your own EMC runs out, combining four stars into the next size keeps their EMC, and sneak + right-clicking a collector or relay with a star charges it.
- **Covalence Dust** (low, medium, high) and the **Iron Band**, used in the recipes below.
- **Rings, stones and amulets**: they work from anywhere in your hotbar or backpack (Vintage Story has no ring slots); right-click switches one on or off.
  - Black Hole Band: pulls loose items to you.
  - Swiftwolf's Rending Gale: run 40% faster, no fall damage.
  - Harvest Goddess Band: crops around you grow faster.
  - Ignition Ring: sets nearby hostile creatures on fire; fire can't hurt you.
  - Zero Ring: freezes water around you.
  - Ring of Arcana: all four of the above, picked with the tool-mode key.
  - Body Stone, Soul Stone and Life Stone: keep you fed and/or heal you using EMC.
  - Repair Talisman: slowly repairs everything you carry and wear.
  - Gem of Eternal Density: turns cheap junk you carry into iron, gold, diamond, dark or red matter.
  - Evertide Amulet and Volcanite Amulet: place water or lava.
  - Watch of Flowing Time: crops in a wide area grow much faster.
- **Gadgets**: Destruction Catalyst (3×3 tunnels), Hyperkinetic Lens and Catalytic Lens (explosions at range), Mercurial Eye (turn blocks into a chosen block), Archangel's Smite (strike a creature up to 48 blocks away), Tome of Knowledge (learn everything), Divining Rods (EMC in the ground below you).
- **Dark Matter Pedestal**: set a ring, stone, amulet or talisman on it and it works on the area around the pedestal for free: grows crops, burns or strikes hostile creatures, freezes water, pulls loose items into a container under it, heals and feeds nearby players, or repairs their gear.
- **Armour**: Dark Matter, Red Matter and Gem helmets, chestplates and leggings, on the game's plate armour models. They never wear out; a full gem set makes you immune to fall and fire damage.
- **Tools**: Dark and Red Matter Shears, the Red Matter Katar (sword, axe and shears) and the Red Matter Morning Star (pickaxe, shovel and sledgehammer).
- **Blocks**:
  - Alchemical Chest (104 slots) and Alchemical Bags (12 colours, 32-slot backpack bags).
  - Alchemical Coal, Mobius Fuel and Aeternalis Fuel blocks.
  - Dark and Red Matter Furnaces: smelt, fire and cook anything (ore straight to ingots), on fuel or on EMC from collectors.
  - Anti-Matter Relays MK1–MK3: store and boost collector EMC and pass it on.
  - Nova Catalyst and Nova Cataclysm explosives.
  - Interdiction Torch: keeps hostile creatures away.
- `/emc help` lists every command with a short description.
- In the `/emc missing` window, admins can click a name, type a value and press **Set value**. The value is saved like `/emc set` and the list refreshes.
- Settings: `HostileCreatures` (what the ignition ring, smite and interdiction torch affect) and `TrinketCostMultiplier`.

### Changed
- Items caught in a recipe loop that never settles now keep the first value they got instead of losing it.

### Not included
- The Mind Stone: Vintage Story has no experience points.
- Separate boots: Vintage Story armour has head, body and legs slots, so the leggings cover the feet.
- ProjectE's furnaces are adapted to how smelting works in Vintage Story, which has no furnaces.

## 1.3.1 — 2026-10-13

### Fixed
- `/emc missing` no longer crashes the game with a null pointer exception. The list now shows item icons inline (the same way the handbook does) and pages through long lists 40 entries at a time.
- The scrollbar in that window was drawn in the wrong place.

## 1.3.0 — 2026-10-13

### Added
- **Chat summary**: when you join (and after `/emc recalc`, `set` or `clear`) chat shows e.g. `Vintage-E version 1.3.0: calculated 13983 EMC values, 0 missing.` Turn it off with `AnnounceInChat`.
- **`/emc missing` window**: a scrollable list of everything without an EMC value, with item icons, a search bar, a mod filter, a blocks/items filter and a button that copies the codes ready to paste into `BaseValues`. Clicking an icon opens its handbook page.
- **3D matter tools**: the dark and red matter pickaxe, shovel, axe, sword and hoe now use the game's own 3D tool models with matter textures, so they're held, swung and displayed like vanilla metal tools (pickaxe swing, axe chop, shovel dig, falx sword swing) and fit on tool racks and the ground.
- **Sledgehammers**: the dark and red matter hammers are now sledgehammers with their own model. They smash stone, ore and other hard blocks 3×3 from the start (the red one can switch to 5×5 with the tool-mode key; sneak for a single block).
- **Trader prices**: things no recipe makes (clothes, loot armour, decorations…) are valued from what traders buy and sell them for. What a rusty gear is worth is measured each start from traded items that already have a value (about 57 EMC in vanilla), and the rusty gear itself is set to that.
- **Working backwards from crafting**: if a recipe's result has a value and only one ingredient doesn't (loot parts, gold jewellery…), that ingredient gets what's left over.
- **Value file sections**: `defaultValues` (only used when nothing else can value an item), `litreValues` (liquids per litre), `traderCurrency` and `allow` (exceptions to the blacklist).
- `/emc dump` (and the new `DumpValuesOnStart` setting) writes what every value was worked out from, e.g. `grid: 1 game:log-placed-oak-ud -> 12 game:plank-oak`.
- Soil and farmland are worth more the more fertile they are (very low 1 → terra preta 16).
- Butterflies (caught and dead) have values.
- Tooltips show liquids per litre, and buckets, bags and pots show what their contents are worth.
- New settings: `AnnounceInChat`, `InferValuesFromCrafting`, `UseTraderPrices`, `DumpValuesOnStart`.
- A "Test on a real server" GitHub workflow that compiles the mod against the real game and checks every value on a fresh 1.22.7 world.

### Changed
- Water is set per litre: 1 L of water = 1 EMC (ale and other drinks follow from their recipes: spelt ale is 45 EMC per litre).
- Coverage on vanilla 1.22.7 is now **100%** of the 8,096 blocks and items in the creative inventory (was about 80%).

### Fixed
- The mod's creative inventory tab had no name.
- Tin bronze, bismuth bronze and black bronze, and everything smithed from them, were worth almost nothing. Smithing now costs the whole ingots you have to put on the anvil, and value loops that creep down are detected and stopped.
- Rusty gears were worth far more than they buy, so selling things for gears and burning the gears made EMC from nothing.
- A few items (bear hide helmets) could lose their value on the second pass of the calculation.

## 1.2.0 — 2026-10-13

### Added
- **Drying time bonus**: drying adds 64 EMC per in-game day an item takes to dry. Other transitions (curing, ripening…) can be given a bonus too with `TransitionEmcPerDay`.
- **Casting**: items cast in tool molds cost the metal poured into them (`requiredUnits`, 100 units = 1 ingot); molds that break when filled add their own cost.
- **Processes with several outputs** share their value fairly: squeezing honeycomb (honey + beeswax), ground-storage processing such as sawing (including anything left behind) and the fruit press (juice + pressed mash).
- `relativeValues` rules in value files. Metal bits are worth 1/20 of the matching ingot, even for metals that can't be smelted.

### Changed
- Flax fibers are worth 4× as much (8 → 32).
- Beeswax and honey now get their values from squeezing honeycomb instead of fixed guesses.
- Smelting data is also read from items that work it out in code.

## 1.1.1 — 2026-10-13

### Fixed
- Barrel liquids (brine, diluted solutions, tannin) and everything made from them, such as leather, were hugely overvalued. Barrel outputs now count the portions the game actually gives.
- Crafting recipes that use a bucket or bowl of liquid now cost the liquid, not the container you get back.

### Changed
- Raw hides follow their leather yield: small 16, medium 32, large 48, huge 80.

## 1.1.0 — 2026-10-13

### Added
- **EMC cache**: values are saved per world and reused on the next start when nothing that affects them has changed (game version, mods, config, value files, recipes, item data). `/emc recalc` always recalculates; `CacheEmcValues: false` turns the cache off.

## 1.0.0 — 2026-10-13

First version (not published as a GitHub release).

- EMC values worked out automatically at server start from every loaded recipe and process, including other mods'.
- Philosopher's Stone, Transmutation Table and Tablet, alchemical fuels, dark and red matter (and blocks), unbreakable matter tools with area mining, Energy Collectors MK1–3 and Energy Condensers MK1–2.
- Base values, blacklist and philosopher's stone rules in data files any mod can extend; server config and `/emc` commands for admins.
