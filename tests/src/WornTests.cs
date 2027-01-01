using System;
using System.Collections.Generic;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace VintageE
{
    /// <summary>The worn Klein star and rings on the player model.</summary>
    public sealed class WornTests : VeTest
    {
        WornTests(Ctx c) : base(c) { }

        [QuickTest] static void WornStarAndRing(Ctx c) => new WornTests(c).CheckWorn();
        [QuickTest] static void PlayerModelPlaces(Ctx c) => new WornTests(c).ShowPlaces();

        /// <summary>The player model, or null (and a failed check) when it doesn't load.</summary>
        Shape Seraph()
        {
            Shape seraph = Shape.TryGet(sapi, new AssetLocation("game:shapes/entity/humanoid/seraph.json"));
            Check(seraph != null, "player model loads");
            seraph?.ResolveReferences(sapi.Logger, "seraph");
            return seraph;
        }

        /// <summary>For the log: where the parts of the player model are that things hang on.</summary>
        void ShowPlaces()
        {
            Shape seraph = Seraph();
            if (seraph == null) return;
            foreach (string name in new[] { "UpperTorso", "Head", "LowerArmL", "LowerArmR" })
            {
                ShapeElement e = seraph.GetElementByName(name);
                Line($"{name}: " + (e == null ? "missing" : $"{Describe(e)} (own box {string.Join(",", e.From)} to {string.Join(",", e.To)}, rotation {e.RotationX},{e.RotationY},{e.RotationZ})"));
            }
            // Where the hands are (rings are worn in the hand slot): any element named like a hand or finger.
            void Hands(ShapeElement e)
            {
                string n = e.Name ?? "";
                if (n.IndexOf("hand", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("finger", StringComparison.OrdinalIgnoreCase) >= 0)
                    Line($"{n} (in {e.ParentElement?.Name ?? "-"}): {Describe(e)} (own box {string.Join(",", e.From)} to {string.Join(",", e.To)})");
                if (e.Children != null) foreach (var c in e.Children) Hands(c);
            }
            foreach (ShapeElement e in seraph.Elements ?? Array.Empty<ShapeElement>()) Hands(e);
        }

        /// <summary>
        /// The worn Klein star and rings: they fit their clothing slots, their models load and hang on the player model.
        /// Also prints where they end up next to the game's own emblem and bracelet, to compare positions.
        /// </summary>
        void CheckWorn()
        {
            Shape seraph = Seraph();
            if (seraph == null) return;
            foreach (var (code, dress, path, root) in new[] {
                ("vintagee:kleinstar-omega", EnumCharacterDressType.Emblem, (string)null, "vintageekleinstar"),
                ("vintagee:trinket-voidring", EnumCharacterDressType.Hand, null, "vintageering"),
                (null, EnumCharacterDressType.Emblem, "game:entity/humanoid/seraph/clothing/emblem/silver-star", "origin"),
                (null, EnumCharacterDressType.Arm, "game:entity/humanoid/seraph/clothing/arm/copper-bracelet", "hidelowerarm") })
            {
                string shapeBase = path;
                if (code != null)
                {
                    Item item = sapi.World.GetItem(new AssetLocation(code));
                    Check(item != null, code + " exists");
                    if (item == null) continue;
                    Check(ItemSlotCharacter.IsDressType(new ItemStack(item), dress), $"{code} fits the {dress} slot");
                    // The real slot also checks the item's storage flags (rings and stars lacked Outfit, so the slot refused them).
                    var charSlot = new ItemSlotCharacter(dress, new DummyInventory(sapi, 1));
                    Check(charSlot.CanHold(new DummySlot(new ItemStack(item))), $"{code} can be put in a {dress} slot");
                    shapeBase = item.Attributes?["attachableToEntity"]["attachedShape"]["base"].AsString();
                }
                Shape worn = shapeBase == null ? null : Shape.TryGet(sapi, new AssetLocation(shapeBase).WithPathPrefixOnce("shapes/").WithPathAppendixOnce(".json"));
                if (code != null) Check(worn != null, $"{code} worn model {shapeBase} loads");
                if (worn == null) { Line($"{shapeBase}: not found"); continue; }
                worn.ResolveReferences(sapi.Logger, shapeBase);
                Shape target = seraph.Clone();
                target.ResolveReferences(sapi.Logger, "seraph");
                // Step-parenting prefixes the worn model's element and texture names.
                bool added = target.StepParentShape(worn, "vintageetest-", shapeBase, "seraph", sapi.Logger, (a, b) => { });
                ShapeElement r = target.GetElementByName("vintageetest-" + root);
                if (code != null) Check(added && r?.ParentElement != null, $"{code} worn model hangs on {r?.ParentElement?.Name ?? "nothing"}");
                else Line($"{shapeBase} hangs on {r?.ParentElement?.Name ?? "nothing"}");
                var all = new List<ShapeElement>();
                void Collect(ShapeElement e) { all.Add(e); if (e.Children != null) foreach (var c in e.Children) Collect(c); }
                if (r != null) Collect(r);
                foreach (ShapeElement e in all) if (e != r) Line($"  {e.Name}: {Describe(e)}");
            }
        }

        /// <summary>An element's box in model space at rest, in voxels.</summary>
        static string Describe(ShapeElement e)
        {
            var chain = new List<ShapeElement>();
            for (ShapeElement p = e; p != null; p = p.ParentElement) chain.Insert(0, p);
            float[] m = Mat4f.Create();
            foreach (ShapeElement p in chain) m = Mat4f.Mul(Mat4f.Create(), m, p.GetLocalTransformMatrix(0, Mat4f.Create()));
            float[] a = Mat4f.MulWithVec4(m, 0, 0, 0, 1);
            float[] b = Mat4f.MulWithVec4(m, (float)((e.To[0] - e.From[0]) / 16), (float)((e.To[1] - e.From[1]) / 16), (float)((e.To[2] - e.From[2]) / 16), 1);
            string V(float[] v) => $"[{v[0] * 16:0.##}, {v[1] * 16:0.##}, {v[2] * 16:0.##}]";
            return $"{V(a)} to {V(b)}";
        }
    }
}
