using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using TestHarness;
using Vintagestory.API.Config;

namespace VintageE
{
    /// <summary>
    /// 1.29.12, from a look through everything since 1.26.10: a setting that comes with entries of its own is read in
    /// place of them. The game's settings loader (Newtonsoft, as it is set up) fills a list or table the class already
    /// made instead of putting the file's in its place, so for the three settings that start with entries the file's
    /// came after the defaults:
    ///   - HostileCreatures grew by its ten defaults at every start of the server;
    ///   - an entry an admin took out of HostileCreatures, CollectorFuels or TransitionEmcPerDay was back at the next
    ///     start (and in every value mapping done on another thread, which works on a copy made the same way);
    ///   - CollectorFuels came back in the default order.
    /// 1.29.4 saw the growing in CollectorFuels and stopped it there by dropping doubles; the cause was left in.
    /// The checks go through the game's own loader as well as Newtonsoft directly.
    /// </summary>
    public sealed class SavedListTests : VeTest
    {
        SavedListTests(Ctx c) : base(c) { }

        [QuickTest] static void SettingsListsDontGrow(Ctx c) => new SavedListTests(c).CheckNothingGrows();
        [QuickTest] static void AdminsOwnListsAreKept(Ctx c) => new SavedListTests(c).CheckAdminsLists();
        [QuickTest] static void GrownAndSilentSettingsFiles(Ctx c) => new SavedListTests(c).CheckGrownAndSilent();
        [QuickTest] static void MappingCopyOfTheSettings(Ctx c) => new SavedListTests(c).CheckSnapshot();
        [QuickTest] static void BookPlaceNamesInChat(Ctx c) => new SavedListTests(c).CheckPlaceNames();

        static VintageEConfig Again(VintageEConfig c)
        {
            var read = JsonConvert.DeserializeObject<VintageEConfig>(JsonConvert.SerializeObject(c));
            read.Normalize();
            return read;
        }
        static IEnumerable<string> Tidy(IEnumerable<string> list) => list.Where(e => !string.IsNullOrWhiteSpace(e)).Select(e => e.Trim()).Distinct();

        static VintageEConfig Fresh()
        {
            var fresh = new VintageEConfig();
            fresh.Normalize();
            return fresh;
        }

        void CheckNothingGrows()
        {
            // Every list and table of the settings as it comes: saved and read twice, none has changed its length. This
            // one also catches the next setting that is given entries of its own without the attribute.
            VintageEConfig fresh = Fresh();
            VintageEConfig twice = Again(Again(fresh));
            var changed = new List<string>();
            int withEntries = 0, collections = 0;
            foreach (FieldInfo f in typeof(VintageEConfig).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!(f.GetValue(fresh) is ICollection before)) continue;
                collections++;
                if (before.Count > 0) withEntries++;
                int after = (f.GetValue(twice) as ICollection)?.Count ?? -1;
                if (after != before.Count) changed.Add($"{f.Name} {before.Count} -> {after}");
            }
            Check(changed.Count == 0 && withEntries >= 3,
                $"no list or table of the settings grows when saved and read again ({collections} of them, {withEntries} that come with entries)"
                + (changed.Count == 0 ? "" : ": " + string.Join(", ", changed)));
        }

        void CheckAdminsLists()
        {
            // An admin's own lists: entries taken out, one put in, another order.
            var mine = new VintageEConfig();
            mine.Normalize();
            mine.HostileCreatures.Remove("game:wolf-*");
            mine.HostileCreatures.Insert(0, "game:selftest-*");
            mine.CollectorFuels.Remove("game:ore-lignite");
            mine.CollectorFuels.Reverse();
            mine.TransitionEmcPerDay.Remove("dry");
            mine.TransitionEmcPerDay["cure"] = 12;
            VintageEConfig back = Again(Again(mine));
            Check(back.HostileCreatures.SequenceEqual(mine.HostileCreatures) && !back.HostileCreatures.Contains("game:wolf-*"),
                $"a hostile creature taken off the list stays off, and the list keeps its order ({mine.HostileCreatures.Count} saved, {back.HostileCreatures.Count} read)");
            Check(back.CollectorFuels.SequenceEqual(mine.CollectorFuels) && !back.CollectorFuels.Contains("game:ore-lignite"),
                $"a collector fuel taken off the list stays off, and the list keeps its order ({mine.CollectorFuels.Count} saved, {back.CollectorFuels.Count} read)");
            Check(back.TransitionEmcPerDay.Count == 1 && back.TransitionEmcPerDay.TryGetValue("cure", out double cure) && cure == 12,
                "the drying bonus taken out of TransitionEmcPerDay stays out (" + string.Join(", ", back.TransitionEmcPerDay.Select(kv => kv.Key + " " + kv.Value)) + ")");

            // The same through the game's own loader, which is what reads vintagee.json.
            const string file = "vintagee-selftest-lists.json";
            try
            {
                sapi.StoreModConfig(mine, file);
                VintageEConfig loaded = sapi.LoadModConfig<VintageEConfig>(file);
                loaded?.Normalize();
                Check(loaded != null && loaded.HostileCreatures.SequenceEqual(mine.HostileCreatures) && loaded.CollectorFuels.SequenceEqual(mine.CollectorFuels)
                      && !loaded.TransitionEmcPerDay.ContainsKey("dry"),
                    "the game's settings loader reads the three as they were saved"
                    + (loaded == null ? " (nothing was read)" : $" ({loaded.HostileCreatures.Count} creatures, {loaded.CollectorFuels.Count} fuels, {loaded.TransitionEmcPerDay.Count} bonus)"));
            }
            finally
            {
                try { File.Delete(Path.Combine(sapi.GetOrCreateDataPath("ModConfig"), file)); } catch { }
            }
        }

        void CheckGrownAndSilent()
        {
            VintageEConfig fresh = Fresh();
            // A file that already grew (three starts of the server) is tidied when it is read.
            string grown = "{ \"HostileCreatures\": [" + string.Join(",", Enumerable.Repeat(fresh.HostileCreatures, 3).SelectMany(l => l).Select(c => "\"" + c + "\"")) + "] }";
            var tidied = JsonConvert.DeserializeObject<VintageEConfig>(grown);
            tidied.Normalize();
            Check(tidied.HostileCreatures.SequenceEqual(fresh.HostileCreatures),
                $"a hostile creature list that grew is read with each entry once ({fresh.HostileCreatures.Count * 3} in the file, {tidied.HostileCreatures.Count} read)");

            // A file that says nothing of them gets the entries they come with.
            var silent = JsonConvert.DeserializeObject<VintageEConfig>("{ \"ProjectESounds\": false }");
            silent.Normalize();
            Check(silent.HostileCreatures.SequenceEqual(fresh.HostileCreatures) && silent.CollectorFuels.SequenceEqual(fresh.CollectorFuels)
                  && silent.TransitionEmcPerDay.TryGetValue("dry", out double dry) && dry == 64,
                "a settings file without them gets the entries they come with");
        }

        void CheckSnapshot()
        {
            // The copy the value mapping works on (other threads) is the settings, not the settings plus the defaults.
            VintageEConfig snapshot = mod.ConfigSnapshot();
            Check(!ReferenceEquals(snapshot, mod.Config) && snapshot.HostileCreatures.SequenceEqual(Tidy(mod.Config.HostileCreatures))
                  && snapshot.CollectorFuels.SequenceEqual(Tidy(mod.Config.CollectorFuels)) && snapshot.TransitionEmcPerDay.Count == mod.Config.TransitionEmcPerDay.Count,
                $"the mapping's copy of the settings has the same lists ({snapshot.HostileCreatures.Count} creatures, {snapshot.CollectorFuels.Count} fuels, {snapshot.TransitionEmcPerDay.Count} bonus)");
        }

        void CheckPlaceNames()
        {
            // An Alchemical Book's place is named by its player; the line chat gets after a teleport holds the name.
            string raw = Lang.GetL("en", "vintagee:abook-went", "<base> -> home", "1,024");
            string chat = AlchemicalBooks.ChatLine(raw);
            List<string> rawProblems = LangTagTests.TagProblems(raw);
            Check(rawProblems.Count > 0 && LangTagTests.TagProblems(chat).Count == 0 && chat.Contains("&lt;base&gt; -&gt; home"),
                "a place named \"<base> -> home\" made the game's error in chat (" + (rawProblems.FirstOrDefault() ?? "no error") + ") and makes none now: " + chat);
        }
    }
}
