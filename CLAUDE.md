# Notes for Claude

More about this repository is in the "vintage story mods" project docs (claude/vintage-e-top50-test.md and claude/projecte-vs-vintage-e.md).

## Waiting for CI without using up GitHub's limit

Wait for a run with `gh run watch <run id> --interval 60 --exit-status`, never with the default. The default refreshes
every 3 seconds, and while a run is in progress each refresh reads the run, its jobs, the workflow and annotations:
14 API requests in 10 seconds when measured on 2026-11-03, about 5,000 an hour. A session's GitHub requests go
through the Claude GitHub App as demonic69, and GitHub counts them against the account's personal 5,000 an hour, which
the user's own tokens share (the Mod DB Uploader app, Vintage Auto Update in the game). On 2026-11-03 sessions waiting
on builds used it up twice, and the app stopped working until the reset. `--interval 60` is about 300 an hour and
needs no `sleep`.

- Take the run id from the URL `gh workflow run` prints; don't poll `actions/runs` for it.
- Never spin an `until` loop on `gh api` (or `git ls-remote`): it asks as fast as it can. Wait on the run instead.

## Tests

- They are a mod of their own, `tests/`, run by Base's harness in `tools/harness` (`/selftest` on a server with `BASE_SELFTEST=1`) and never released.
  All are C#, in `tests/src/`: `[QuickTest]` for what is judged at once, `[LiveTest]` for what places blocks or takes time. A class of tests is built
  on `VeTest.cs`; each line in the log begins with its file's name. How to write them: `kit/docs/test-mod.md` and `self-test.md` in Comp-any/Base. Files
  in `.base-lock.json` are Base's copies; `build.sh`, `smoke.sh` and `modcfg.py` in `.github/scripts/` are this mod's own versions.
- Live tests run beside each other. What they share (settings, statics, recipes, the calendar) is changed, used and put back in the same tick. Only
  `WeatherTests` changes the world's weather, a minute after the start, so fires and furnaces in other tests need a roof.
- **In a session**, with a clone of Comp-any/Base: `python3 <base>/tools/server/try.py <this clone>` builds the mod and runs all tests on the real server
  (`only="words"` just some, `doctor` with Vintage Doctor, which also tries its `/doctor` command). It needs `cdn.vintagestory.at` and
  `api.vintagestory.at` among the session's allowed hosts. `smoke.sh` writes the settings they run with (`VE_LOOK`, `VE_EXPANSION`).
- On GitHub `analyze.yml` does the same, with the other mods it is given. The step fails when a test does; `selftest.txt` on the results branch is the summary.
- The lines starting `BENCH` are timings (`Benchmarks.cs`): compare them between two runs, they never fail.

## Texts the game reads as formatting (1.29.11)

- Chat, tooltips, item descriptions, the handbook and the game's own command help (`/help emc`, the command handbook:
  every `WithDescription`) are read as formatted text. Anything between `<` and `>` is a tag, and one left open makes
  the game log "Found closing tag <font> ... but <x> should be closed first" each time the text is drawn. Vintage
  Doctor lists such texts under Vintage-E.
- A placeholder is written `‹name›` (U+2039/U+203A, which every font of the game has), never `<name>`, and not
  `&lt;name&gt;` either: the same texts also go to the console, saved reports, the clipboard and windows that draw
  text as it is, where an entity would show as typed.
- `tools/validate_assets.py` refuses a tag the game doesn't know, a tag left open, a bare `<` or `>` in a lang text,
  and `<` or `>` in a command's description or a usage line of `/emc help`. The test (`LangTagTests.cs`) puts
  every text and the game's help for `/emc` through the game's own reader.
- Text built in code that goes to chat outside a command's answer (`player.SendMessage`) goes through
  `EmcCommands.ChatSafe` when it can hold anything not written here (an exception's message, a log line).

## Settings that come with entries (1.29.12)

- The game's settings loader (and `ConfigSnapshot()`, the copy the background mapping works on) adds a file's list or
  table to the one the class already made. A setting of `VintageEConfig` that starts with entries needs
  `[Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]`, or its
  entries come back at every start and an admin can't take one out. `HostileCreatures`, `CollectorFuels` and
  `TransitionEmcPerDay` have it. `SavedListTests.cs` fails for any list or table that changes its length when
  saved and read again, through the game's own loader too.
- Giving a list that already ships a new entry (the fuels of 1.29.4) needs a number kept in the file
  (`collectorFuelsVersion`), so a list an admin trimmed isn't added to again.

## Turning a recipe off (1.29.20)

- Only the crafting grid leaves out a recipe that is marked as off (`Enabled = false`). The anvil and the barrel (and
  clay forming, knapping, cooking and alloying) use every recipe in the game's lists, marked or not. On
  `CraftingMethods: Grid` the iron band was still offered on the anvil until 1.29.20.
- So a smithing or barrel recipe is turned off by taking it out of the game's list: `CraftingRoutes.ApplyRecipes`
  does it for Vintage-E's own recipes, on the server before anyone joins (players are sent the lists without them)
  and again on the player's game. A test that tries it passes a list and calls `CraftingRoutes.PutBack`, which puts
  each recipe back where it was: the checks after it use them.
- The self-test asks the game itself: the anvil's recipes for an iron ingot (`IAnvilWorkable.GetMatchingRecipes`) and
  the barrel's list.

## The saved values (1.29.22)

- The fingerprint that decides whether saved values are reused (`EmcCache.Fingerprint`) may hold nothing that depends on the order the game loads things in. It loads
  items and blocks on several threads, so the numbers of tags differ between starts once there are enough mods: write tags by name (`TagText`).
- The test server maps afresh at every start (`CacheEmcValues: false` in `smoke.sh`), so it can't see this go wrong. To try it: a server with Real Vintage, Built Vintage and
  Greg Story beside the mod, started twice on one world with the cache on. The second start has to say "EMC values loaded from cache"; if not, the log names the part that changed.

## Checks that failed now and then

- "lens explosion broke blocks": fixed in 1.29.12. The blast started in the air next to the block that was hit, and the
  game's blast (ServerMain.CreateExplosion) can't break gravel from there at radius 4. It starts in the block now, and
  the check lands on gravel it puts there.
- "dark furnace on charcoal cooked the meat": seen with 50 mods when one server tick took over a minute (the test's own
  work); the furnace is cold with one charcoal used. Not looked into further.
- With `-f topMods=50`, six checks fail by design: their expected values were written for the plain set (bass, the
  Jonas tank, fluorite, kiln shingles, the oil lamp and the tin bronze anvil in Emc Craft).

## The Mod DB page (2026-12-06)

- The page's description is edited on the site, so read what is there before changing it. A session can't reach the
  Mod DB: push anything to a branch named `work/moddb-page*` and `.github/workflows/moddb-page.yml` writes the live
  description (`description.html`), the page as served and its details (`meta.json`) to the branch `ci-moddb-page`.
  The user's screenshots are in the page's gallery, not in the description, so a new description doesn't touch them.
- The files on the Mod DB are the user's to upload (their Mod DB Uploader app), and not every GitHub release goes
  there: on 2026-12-17 its newest was 1.29.17 (uploaded the day before; 1.29.13 to 1.29.16 never went up) while
  GitHub had 1.29.18, and its description was still the one of 2026-12-06 (the 1.29.16 and 1.29.17 texts were never
  pasted). `meta.json` on `ci-moddb-page` lists the
  site's releases. A description that tells of newer things should go up together with that version's file: say so.
- What was last handed over is `docs/moddb-description.html`, and `python3 tools/moddb_page_check.py` checks it. It
  goes in through the description editor's **Source code** button.
- **A description over 65,535 bytes is refused** ("Excessive size"): the site keeps it in a TEXT column and measures it
  after its editor has written `×`, `–`, `‹ ›` as entities. The check estimates that size. The page for 1.29.17
  (2026-12-17: the Ever-full Quiver and Pouch on top of 1.29.16's additions) left about 1,700 bytes, so something
  new has to take the place of something, or go in the README and be linked. The user
  asked that whatever is shortened says where the detail is ("More detail: ..." naming the handbook, `/emc help`,
  `/emc configure` or a part of the README).
- Long parts are folded in the site's spoilers ("bars"): `<div class="spoiler" id="ve-..."><div class="spoiler-toggle">
  title</div><div class="spoiler-text">...</div></div>`. A link may point at a heading (`<h2 id="ve-...">`) or at a
  bar, never into a bar: its text is hidden until it is opened. Bars don't go inside bars. The contents list has every
  heading and the bars worth jumping to. Ids start with `ve-`, and the old ones are kept so links from elsewhere work.
- The AI disclaimer at the top stays, in the user's wording. The link for Vintage Doctor goes to its GitHub repository:
  its Mod DB page (80941) is still a draft.

## The Ever-full Quiver and Pouch (1.29.17, looked through in 1.29.18)

- `MatterQuivers` keeps a worn bag's slots stocked; `BagSlots` gives a worn bag of this mod the slots its item has now.
- The game's bow takes its arrow with `TakeOut(1)`, which empties a slot that holds one (the stack becomes null), so
  a slot is never kept at fewer than two (`emcQuiverAtLeast` on the item). A slot goes by the stack object
  (`Kept.What`), not the kind: the game keeps the object while a stack shrinks or grows and replaces it on a swap.
- A bag that holds anything can't be put in a crafting grid or any ordinary slot (`ItemSlotSurvival.CanHold`), so no
  recipe can "keep what's inside": texts say "empty it first", and a recipe has no use for `copyAttributesFrom` there.
- A server keeps an item's shape but neither its textures nor its placements (`Textures` empty, `GuiTransform` null):
  a self-test can't compare those. `tools/validate_assets.py` checks that the textures exist.

## The doctor and Vintage Doctor (1.26.0)

- With the mod Vintage Doctor (github.com/Comp-any/Vintage-Doctor, 1.2.0+) on the server and on a player's game, the
  EMC doctor is shown in its window: `src/Diagnostics/DoctorBridge.cs` answers its event-bus questions with the
  reports `EmcDiagnose.Run(..., handover: true)` builds. Vintage-E never references that mod's DLL. Without it (or
  with it on one side only) Vintage-E's own window is used, so both ways have to keep working.
- A new page or fix of the doctor needs nothing extra: the bridge turns any report's links into Vintage Doctor's.
  A new kind of link (anything but `{{action|arg|label}}`, `{{fix-what|...}}`, `{{setvalue|...}}`,
  `{{copy|text|label}}`, `[[i:code]]`, `[[b:code]]`) needs a case in `DoctorBridge.Convert`; the self-test
  (`HandoverTests.cs`) fails on a link Vintage Doctor wouldn't know.
- This repository is public and Vintage Doctor's is private: don't put its code on a branch here (a results
  branch included). How it reads what a mod hands it is in its docs/api.md and the VintageDoctor.xml in its zip.
- Copy buttons (1.26.7): a new finding needs nothing either. `EmcDiagnose.Run` ends with `AddCopyButtons`
  (`EmcDiagnoseCopy.cs`) whenever a player asked (a window will show the page): a `{{copy|text|label}}` line after
  each warning and problem, and each note with text behind it, holding that finding in plain words with the
  versions. The console and the saved files get the page without them. Vintage Doctor takes it as
  `{{copy|text||label}}` (the text is the target) and cuts any handed-over line at 4,000 characters, hence
  `CopyTextMax`.
- Vintage Doctor 1.7.0 and newer puts its own *Copy this for a report* on every card that isn't a pass, so a page
  for its window is built without Vintage-E's (1.26.9, `DoctorBridge.CopyButtonsFor`). The window is the player's:
  their game sends its Vintage Doctor version along (`EmcDiagnoseRequestPacket.ClientDoctorVersion`), and the
  server's own decides when theirs didn't say. Vintage-E's own window and a Vintage Doctor before 1.7.0 still get
  them. `DoctorBridge.TestCopyButtons` forces them on for the test's last console step, whatever the version.
- Test both ways: `gh workflow run analyze.yml ... -f doctor=true` installs the newest Vintage Doctor release
  (`.github/scripts/get-doctor.sh`: its repository is public since 2026-11-25, so no token is needed; the copy in
  `tools/vendor/vintagedoctor/` is only the fallback when the download fails, and `doctor-version.txt` in the results
  says which ran) and the self-test then uses its `/doctor` command from the console; without the input the same
  checks run against the bridge directly. When Vintage Doctor's event-bus protocol changes, still put its new zip there.
- The copy there is Vintage Doctor 1.3.0 (2026-11-22). Its check-up is laid out by mod, so Vintage-E's card and
  the button for the EMC pages are under a "Vintage-E <version>" heading, and it runs every check each time (no
  "deeper" round). It writes out symbols the game's font may lack in whatever a mod hands it, so a report's marks
  and arrows can stay as they are. Nothing in the protocol changed: 1.2.0 still works with the bridge.
