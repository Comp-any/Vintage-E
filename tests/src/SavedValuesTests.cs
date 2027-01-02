using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace VintageE
{
    /// <summary>
    /// 1.29.22: the saved EMC values are reused at the next start only if the fingerprint comes out the same, and with
    /// many mods it never did: it held the numbers the game gives tags while it loads on several threads. It goes by
    /// their names now. (That a second start really reuses them was tried by hand: the test server maps afresh each time.)
    /// </summary>
    public sealed class SavedValuesTests : VeTest
    {
        SavedValuesTests(Ctx c) : base(c) { }

        [QuickTest] static void SavedValuesGoByTagNames(Ctx c) => new SavedValuesTests(c).CheckTags();
        [QuickTest] static void SavedValuesSayWhatChanged(Ctx c) => new SavedValuesTests(c).CheckParts();

        void CheckTags()
        {
            int tagged = 0;
            var wrong = new List<string>();
            foreach (IRecipeIngredient ing in sapi.World.GridRecipes.Where(r => r != null).SelectMany(r => ((IRecipeBase)r).RecipeIngredients))
            {
                if (ing == null || ing.Tags.IsEmpty) continue;
                tagged++;
                string text = EmcCache.TagText(ing.Tags, sapi.CollectibleTagRegistry.SlowEnumerateTagNames);
                string turned = EmcCache.TagText(ing.Tags, set => sapi.CollectibleTagRegistry.SlowEnumerateTagNames(set).Reverse());
                bool named = ing.Tags.conditions.All(k => sapi.CollectibleTagRegistry.SlowEnumerateTagNames(k.RequiredTags).All(t => text.Contains(t)));
                if (text != turned || !named || !text.Any(char.IsLetter) || text.Contains("Required")) wrong.Add(ing.Tags + " as " + text);
            }
            Check(tagged > 0 && wrong.Count == 0, $"the tags of {tagged} ingredients go into the saved values' fingerprint by name, in one order"
                + (wrong.Count == 0 ? "" : ": " + string.Join(" | ", wrong.Distinct().Take(3))));
        }

        void CheckParts()
        {
            string now = EmcCache.Fingerprint(sapi, mod, sapi.Logger);
            Check(now == EmcCache.Fingerprint(sapi, mod, sapi.Logger) && EmcCache.ChangedParts(now, now) == "", "the fingerprint comes out the same twice: " + now);
            string other = now.Replace("recipes=", "recipes=0").Replace("mods=", "mods=0");
            Check(EmcCache.ChangedParts(other, now) == "mods, recipes", "the log can say which parts changed: " + EmcCache.ChangedParts(other, now));
            Check(EmcCache.ChangedParts("0123ABCD", now) == null, "values saved by 1.29.21 or older have no parts to compare");
        }
    }
}
