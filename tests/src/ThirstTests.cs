using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace VintageE
{
    /// <summary>
    /// With a thirst mod (Hydrate or Diedrate) whatever feeds a player quenches their thirst too. The server
    /// test has no player, so thirst is tried on a creature: with a stand-in that looks like that mod's thirst (always),
    /// and with the mod's own when the test runs with it (-f extraMods=hydrateordiedrate).
    /// </summary>
    public sealed class ThirstTests : VeTest
    {
        ThirstTests(Ctx c) : base(c) { }

        /// <summary>What Hydrate or Diedrate's thirst looks like from outside: a behaviour answering to "thirst" with these members.</summary>
        sealed class StandInThirst : EntityBehavior
        {
            public StandInThirst(Entity entity) : base(entity) { }
            public override string PropertyName() => Thirst.BehaviorName;
            public float MaxThirst { get; set; } = 1500;
            float current = 1500;
            public float CurrentThirst { get => current; set => current = GameMath.Clamp(value, 0, MaxThirst); }
            public int Calls;
            public void ModifyThirst(float amount, float hydLossDelay = 0) { Calls++; CurrentThirst += amount; }
        }

        [LiveTest("ThirstTests: stones quench thirst, tried with a stand-in")]
        static void StonesQuenchThirst(Ctx c, BlockPos at) => new ThirstTests(c).CheckStonesQuenchThirst(at);

        void CheckStonesQuenchThirst(BlockPos at)
        {
            Vec3d where = at.ToVec3d().Add(0.5, 0, 0.5);
            Entity hen = ParityTests.SpawnCreature(sapi, "chicken-hen", where) ?? ParityTests.SpawnCreature(sapi, "chicken", where);
            if (hen == null) { Check(false, "a creature to try thirst on could be spawned"); return; }
            VintageEConfig cfg = mod.Config;
            bool settingBefore = cfg.StonesQuenchThirst;
            double costBefore = cfg.TrinketCostMultiplier;
            try
            {
                cfg.StonesQuenchThirst = true;
                cfg.TrinketCostMultiplier = 1;
                double paid = 0;
                bool rich = true;
                bool Quench() => TrinketEffects.QuenchFor(hen, cfg, c => rich, c => { paid += c; return true; });

                // Nothing to quench: nothing happens and nothing is paid.
                bool nothing = !Thirst.TryRead(hen, out _, out _) && Thirst.Give(hen, 100) == 0 && !Quench() && paid == 0;
                Check(nothing, "without thirst on it, nothing is quenched and nothing is paid");

                var standIn = new StandInThirst(hen);
                hen.AddBehavior(standIn);
                standIn.CurrentThirst = 700;
                bool read = Thirst.TryRead(hen, out float cur, out float max) && cur == 700 && max == 1500;
                bool first = Quench() && standIn.CurrentThirst == 900 && Math.Abs(paid - 200 * Thirst.Cost) < 1e-6 && standIn.Calls == 1;
                Check(read && first, $"a stone quenches 200 points of thirst at a time for {Thirst.Cost} EMC each, through the mod's own ModifyThirst (700 → {standIn.CurrentThirst:0} of {max:0}, paid {paid:0.##})");

                paid = 0;
                standIn.CurrentThirst = 1450;
                bool nearFull = !Quench() && paid == 0 && standIn.CurrentThirst == 1450;
                standIn.CurrentThirst = 1350;
                bool partly = Quench() && standIn.CurrentThirst == 1500 && Math.Abs(paid - 150 * Thirst.Cost) < 1e-6;
                Check(nearFull && partly, "it waits until thirst is 100 below full, and never pays for more than it gave (150 points for the last 150)");

                paid = 0;
                standIn.CurrentThirst = 500;
                rich = false;
                bool poor = !Quench() && standIn.CurrentThirst == 500 && paid == 0;
                rich = true;
                cfg.StonesQuenchThirst = false;
                bool off = !Quench() && standIn.CurrentThirst == 500 && paid == 0;
                cfg.StonesQuenchThirst = true;
                cfg.TrinketCostMultiplier = 3;
                bool dearer = Quench() && Math.Abs(paid - 200 * Thirst.Cost * 3) < 1e-6;
                cfg.TrinketCostMultiplier = 1;
                Check(poor && off && dearer, "with too little EMC, or the setting StonesQuenchThirst off, nothing is quenched or paid; TrinketCostMultiplier scales the price");

                // 1.29.16: the amounts follow the size of a full bar. With a full bar of 150 (a tenth of the usual)
                // a stone starts 10 below full and gives 20 at a time.
                standIn.MaxThirst = 150;
                standIn.CurrentThirst = 145;
                paid = 0;
                bool smallWaits = !Quench() && paid == 0;
                standIn.CurrentThirst = 100;
                bool smallGives = Quench() && Math.Abs(standIn.CurrentThirst - 120) < 0.01f && Math.Abs(paid - 20 * Thirst.Cost) < 1e-4;
                standIn.MaxThirst = 1500;
                Check(smallWaits && smallGives, $"with a smaller full bar the amounts shrink with it: of 150, a stone waits until 10 below full and gives 20 at a time (paid {paid:0.##})");

                standIn.CurrentThirst = 1490;
                float capped = Thirst.Give(hen, 100);
                Check(Math.Abs(capped - 10) < 1e-3 && standIn.CurrentThirst == 1500, $"a pedestal or the gem chestplate never fills thirst past full (asked 100, gave {capped:0.##})");
                hen.RemoveBehavior(standIn);
            }
            finally
            {
                cfg.StonesQuenchThirst = settingBefore;
                cfg.TrinketCostMultiplier = costBefore;
                hen.Die(EnumDespawnReason.Removed);
            }
        }

        [QuickTest]
        static void DoctorTellsOfThirst(Ctx c) => new ThirstTests(c).CheckDoctorTellsOfThirst();

        void CheckDoctorTellsOfThirst()
        {
            bool modLoaded = sapi.ModLoader.IsModEnabled(Thirst.ModId);
            Line("Thirst from the stones: " + (modLoaded ? "with Hydrate or Diedrate " + (sapi.ModLoader.GetMod(Thirst.ModId)?.Info?.Version ?? "?") : "no thirst mod, a stand-in"));
            // What the doctor and the tooltips go by: what is registered, with no player needed.
            Thirst.State state = Thirst.Check(sapi, out string detail);
            string health = EmcDiagnose.Run(mod, sapi, null, "en", "health", "", null).PlainText(sapi.World);
            bool said = health.Contains("Thirst:");
            if (!modLoaded)
                Check(state == Thirst.State.None && !said, $"with no thirst mod the doctor says nothing about thirst (state {state}{(detail == null ? "" : ", " + detail)})");
            else
                Check(state == Thirst.State.Works && said && !health.Contains("diag-thirst"), $"with Hydrate or Diedrate the doctor says the stones quench thirst (state {state}, {detail ?? "no class found"})");
        }

        [LiveTest("ThirstTests: Hydrate or Diedrate's own thirst is quenched")]
        static void ThirstModsOwnThirst(Ctx c, BlockPos at) => new ThirstTests(c).CheckThirstModsOwnThirst(at);

        void CheckThirstModsOwnThirst(BlockPos at)
        {
            if (!sapi.ModLoader.IsModEnabled(Thirst.ModId)) { Line("no thirst mod here: its own thirst is not tried"); return; }
            Vec3d where = at.ToVec3d().Add(0.5, 0, 0.5);
            Entity hen = ParityTests.SpawnCreature(sapi, "chicken-hen", where) ?? ParityTests.SpawnCreature(sapi, "chicken", where);
            if (hen == null) { Check(false, "a creature to try thirst on could be spawned"); return; }
            VintageEConfig cfg = mod.Config;
            bool settingBefore = cfg.StonesQuenchThirst;
            double costBefore = cfg.TrinketCostMultiplier;
            try
            {
                cfg.StonesQuenchThirst = true;
                cfg.TrinketCostMultiplier = 1;
                double paid = 0;
                bool rich = true;
                bool Quench() => TrinketEffects.QuenchFor(hen, cfg, c => rich, c => { paid += c; return true; });

                // The mod's own thirst, on the creature: read, quenched, capped.
                EntityBehavior real = null;
                string how = null;
                foreach (string name in new[] { "HoD:thirst", Thirst.BehaviorName })
                {
                    try { real = sapi.ClassRegistry.CreateEntityBehavior(hen, name); }
                    catch (Exception e) { how = e.GetType().Name + ": " + e.Message; real = null; }
                    if (real != null) break;
                }
                if (real == null) { Check(false, "Hydrate or Diedrate's thirst could be put on a creature to try it" + (how == null ? "" : " (" + how + ")")); return; }
                real.Initialize(hen.Properties, new JsonObject(new JObject()));
                hen.AddBehavior(real);
                bool realRead = Thirst.TryRead(hen, out float realCur, out float realMax);
                float took = 0, gave = 0, after = 0;
                if (realRead)
                {
                    // Down to half through its own method, then a stone's 200 points back.
                    real.GetType().GetMethod("ModifyThirst")?.Invoke(real, new object[] { -realMax / 2, 0f });
                    Thirst.TryRead(hen, out took, out _);
                    paid = 0;
                    bool quenched = Quench();
                    Thirst.TryRead(hen, out after, out _);
                    gave = after - took;
                    ITreeAttribute tree = hen.WatchedAttributes.GetTreeAttribute("thirst");
                    bool inTree = tree != null && Math.Abs(tree.GetFloat("currentThirst") - after) < 0.01f;
                    Check(quenched && Math.Abs(gave - 200) < 0.01f && Math.Abs(paid - 200 * Thirst.Cost) < 1e-6 && inTree,
                        $"Hydrate or Diedrate's own thirst is read ({realCur:0} of {realMax:0}), and a stone quenches it: {took:0} → {after:0} for {paid:0.##} EMC, as the mod keeps it");
                    float over = Thirst.Give(hen, realMax * 2);
                    Thirst.TryRead(hen, out float full, out _);
                    Check(Math.Abs(full - realMax) < 0.01f && Math.Abs(over - (realMax - after)) < 0.01f, $"and it is never filled past full ({full:0} of {realMax:0})");
                }
                else Check(false, "Hydrate or Diedrate's own thirst can be read from a creature it is on");
                hen.RemoveBehavior(real);
            }
            finally
            {
                cfg.StonesQuenchThirst = settingBefore;
                cfg.TrinketCostMultiplier = costBefore;
                hen.Die(EnumDespawnReason.Removed);
            }
        }
    }
}
