using System;
using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace VintageE
{
    /// <summary>
    /// The bug-hunt fixes that can be checked without a player in the world.
    /// </summary>
    public sealed class BugfixTests : VeTest
    {
        BugfixTests(Ctx c) : base(c) { }

        [QuickTest]
        static void TablePacketSettings(Ctx c) => new BugfixTests(c).CheckTablePacketSettings();

        void CheckTablePacketSettings()
        {
            // Settings players' games need: a multiplier of 0 (left out of the packet until now), the table's range
            // and the collector fuels.
            var sent = new EmcTablePacket { TrinketCostMultiplier = 0, TableUseRange = 5, CollectorFuels = new[] { "game:charcoal" } };
            EmcTablePacket got;
            using (var ms = new System.IO.MemoryStream())
            {
                ProtoBuf.Serializer.Serialize(ms, sent);
                ms.Position = 0;
                got = ProtoBuf.Serializer.Deserialize<EmcTablePacket>(ms);
            }
            Check(got != null && got.TrinketCostMultiplier == 0 && got.TableUseRange == 5 && got.CollectorFuels?.Length == 1,
                $"a TrinketCostMultiplier of 0, TableUseRange and CollectorFuels reach clients ({got?.TrinketCostMultiplier}, {got?.TableUseRange}, {got?.CollectorFuels?.Length} fuel)");
            EmcTablePacket live = mod.Emc.BuildPacket();
            Check(live.TableUseRange == mod.Config.TableUseRange && live.CollectorFuels != null,
                $"the table sent to clients carries the server's TableUseRange and CollectorFuels ({live.TableUseRange}, {live.CollectorFuels?.Length} fuels)");
        }

        [QuickTest]
        static void CondenserCopiesClothes(Ctx c) => new BugfixTests(c).CheckCondenserCopiesClothes();

        void CheckCondenserCopiesClothes()
        {
            // Clothes from a condenser come out new.
            CollectibleObject warm = sapi.World.Collectibles.FirstOrDefault(c => c?.Code != null && c.Attributes != null && c.Attributes["warmth"].AsFloat(0) > 0);
            if (warm != null)
            {
                ItemStack made = BEEnergyCondenser.CopyOf(mod, new ItemStack(warm));
                float condition = made.Attributes.GetFloat("condition", -1);
                Check(condition == 1, $"a condenser's copy of warm clothing ({warm.Code}) comes out at full condition ({condition})");
            }
            else Check(false, "found warm clothing for the condenser to copy");
        }

        [QuickTest]
        static void FireBlockOfThisWorld(Ctx c) => new BugfixTests(c).CheckFireBlockOfThisWorld();

        void CheckFireBlockOfThisWorld()
        {
            // The fire block is looked up in this world.
            Block fire = FireUtil.Fire(sapi.World);
            Check(fire != null && fire.Id != 0 && fire.Code?.Path == "fire", $"the game's fire block is this world's ({fire?.Code}, id {fire?.Id})");
        }

        [QuickTest]
        static void ClaimStopsBlast(Ctx c) => new BugfixTests(c).CheckClaimStopsBlast();

        void CheckClaimStopsBlast()
        {
            // A blast needs every claim in reach to allow it: a claim 6 blocks off stops a radius-11 blast nobody
            // answers for, not a radius-3 one.
            var here = sapi.World.DefaultSpawnPosition.AsBlockPos;
            var claim = new LandClaim { OwnedByPlayerUid = "vintagee-selftest", LastKnownOwnerName = "Vintage-E self-test", ProtectionLevel = 1 };
            claim.Areas.Add(new Cuboidi(here.X + 6, here.Y - 2, here.Z - 2, here.X + 9, here.Y + 3, here.Z + 2));
            bool clear = ClaimUtil.BlastAllowed(sapi, null, here, 11);
            sapi.World.Claims.Add(claim);
            try
            {
                bool small = ClaimUtil.BlastAllowed(sapi, null, here, 3), big = ClaimUtil.BlastAllowed(sapi, null, here, 11);
                Check(!big && (small || !clear), $"a blast is stopped by a land claim anywhere in its reach (no claim: {clear}; claim 6 blocks off: radius 3 {small}, radius 11 {big})");
            }
            finally { sapi.World.Claims.Remove(claim); }
        }
    }
}
