using System;
using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace VintageE
{
    /// <summary>
    /// Chutes and hoppers at the alchemical chest, the condenser and the matter furnace (before 1.18.10 they saw only the table: the
    /// others weren't the game's BlockEntityContainer, which is all a chute looks for).
    /// </summary>
    public sealed class ChuteTests : VeTest
    {
        /// <summary>How long a layout has to do what it should, or to do nothing, in seconds the server has run.</summary>
        const int Limit = 40;

        readonly IBlockAccessor ba;
        readonly Item stickItem, meatItem, charcoal;
        readonly Block hopperBlock, chuteBlock, flat, dropFromWest, bringsEast, tee;
        readonly List<(string label, Func<bool> ok, Func<string> state)> chuteChecks = new List<(string label, Func<bool> ok, Func<string> state)>();

        ChuteTests(Ctx c) : base(c)
        {
            ba = sapi.World.BlockAccessor;
            stickItem = sapi.World.GetItem(new AssetLocation("game:stick"));
            meatItem = sapi.World.GetItem(new AssetLocation("game:redmeat-raw"));
            charcoal = sapi.World.GetItem(new AssetLocation("game:charcoal"));
            hopperBlock = Hoppers(sapi);
            // Taking out needs a chute: the game's hopper only catches dropped items and never pulls from above.
            chuteBlock = Chutes(b => Faces(b, "pullFaces").Contains("up") && Faces(b, "pushFaces").Contains("down"));
            string[] none = new string[0], we = { "west", "east" };
            flat = Piece(none, we, we);                                   // a straight chute lying west-east
            dropFromWest = Piece(new[] { "west" }, new[] { "down" }, none); // an elbow: in from the west, out underneath
            bringsEast = Piece(new[] { "up" }, new[] { "east" }, none);     // an elbow: in from above, out to the east
            tee = Piece(new[] { "up" }, we, we);                            // a T: in from above, out west and east
        }

        [QuickTest] static void GameChutePieces(Ctx c) => new ChuteTests(c).CheckPieces();
        [QuickTest] static void DoctorWordsForChutes(Ctx c) => new ChuteTests(c).CheckDoctorWords();

        [LiveTest("ChuteTests: a hopper on an alchemical chest", Seconds = 10)]
        static void HopperFillsAlchemicalChest(Ctx c, BlockPos at) => new ChuteTests(c).Judged("a hopper on an alchemical chest", at, false, t => t.HopperFillsAlchemicalChest(at));
        [LiveTest("ChuteTests: a chute under an alchemical chest", Seconds = 10)]
        static void ChuteEmptiesAlchemicalChest(Ctx c, BlockPos at) => new ChuteTests(c).Judged("a chute under an alchemical chest", at, false, t => t.ChuteEmptiesAlchemicalChest(at));
        [LiveTest("ChuteTests: a hopper on a condenser", Seconds = 10)]
        static void HopperFillsCondenserStorage(Ctx c, BlockPos at) => new ChuteTests(c).Judged("a hopper on a condenser", at, true, t => t.HopperFillsCondenserStorage(at));
        [LiveTest("ChuteTests: a chute under a condenser", Seconds = 10)]
        static void ChuteTakesCondenserCopies(Ctx c, BlockPos at) => new ChuteTests(c).Judged("a chute under a condenser", at, true, t => t.ChuteTakesCondenserCopies(at));
        [LiveTest("ChuteTests: a hopper on a matter furnace", Seconds = 10)]
        static void HopperFeedsFurnaceInput(Ctx c, BlockPos at) => new ChuteTests(c).Judged("a hopper on a matter furnace", at, false, t => t.HopperFeedsFurnaceInput(at));
        [LiveTest("ChuteTests: a chute under a matter furnace", Seconds = 10)]
        static void ChuteTakesFurnaceOutput(Ctx c, BlockPos at) => new ChuteTests(c).Judged("a chute under a matter furnace", at, false, t => t.ChuteTakesFurnaceOutput(at));
        [LiveTest("ChuteTests: condenser, chute, chest below", Seconds = 10)]
        static void CondenserChuteChestBelow(Ctx c, BlockPos at) => new ChuteTests(c).Judged("condenser, chute, chest below", at, false, t => t.CondenserChuteChestBelow(at));
        [LiveTest("ChuteTests: condenser, hopper, chest below", Seconds = 10)]
        static void CondenserHopperChestBelow(Ctx c, BlockPos at) => new ChuteTests(c).Judged("condenser, hopper, chest below", at, false, t => t.CondenserHopperChestBelow(at));
        [LiveTest("ChuteTests: condenser, straight chute, chest beside it", Seconds = 10)]
        static void CondenserStraightChuteChest(Ctx c, BlockPos at) => new ChuteTests(c).Judged("condenser, straight chute, chest beside it", at, false, t => t.CondenserStraightChuteChest(at));
        [LiveTest("ChuteTests: condenser, two straight chutes, chest", Seconds = 10)]
        static void CondenserTwoStraightChutesChest(Ctx c, BlockPos at) => new ChuteTests(c).Judged("condenser, two straight chutes, chest", at, false, t => t.CondenserTwoStraightChutesChest(at));
        [LiveTest("ChuteTests: condenser, straight chute, elbow, chest", Seconds = 10)]
        static void CondenserChuteElbowChest(Ctx c, BlockPos at) => new ChuteTests(c).Judged("condenser, straight chute, elbow, chest", at, false, t => t.CondenserChuteElbowChest(at));
        [LiveTest("ChuteTests: a chute line that feeds a condenser", Seconds = 10)]
        static void FeedingChuteLineGetsNoCopies(Ctx c, BlockPos at) => new ChuteTests(c).Judged("a chute line that feeds a condenser", at, true, t => t.FeedingChuteLineGetsNoCopies(at));
        [LiveTest("ChuteTests: a chute with an open end", Seconds = 10)]
        static void OpenEndedChuteSpillsNothing(Ctx c, BlockPos at) => new ChuteTests(c).Judged("a chute with an open end", at, true, t => t.OpenEndedChuteSpillsNothing(at));
        [LiveTest("ChuteTests: two condensers and a straight chute", Seconds = 10)]
        static void CondensersJoinedByStraightChute(Ctx c, BlockPos at) => new ChuteTests(c).Judged("two condensers and a straight chute", at, true, t => t.CondensersJoinedByStraightChute(at));
        [LiveTest("ChuteTests: two condensers and a T", Seconds = 10)]
        static void CondensersJoinedByTee(Ctx c, BlockPos at) => new ChuteTests(c).Judged("two condensers and a T", at, true, t => t.CondensersJoinedByTee(at));
        [LiveTest("ChuteTests: a hopper over nothing", Seconds = 10)]
        static void HopperOverNothingSpillsNothing(Ctx c, BlockPos at) => new ChuteTests(c).Judged("a hopper over nothing", at, true, t => t.HopperOverNothingSpillsNothing(at));

        /// <summary>Builds a layout on a floor and judges what it came to: as soon as all is as it should be, or (<paramref name="whole"/>:
        /// where something must not happen) after the whole time.</summary>
        void Judged(string what, BlockPos at, bool whole, Action<ChuteTests> build)
        {
            Action done = Hold(what);
            Pad(at, 4, 4);
            build(this);
            Until(Limit, () => !whole && chuteChecks.All(k => k.ok()), what, done, () =>
            {
                foreach (var (label, ok, state) in chuteChecks) Check(ok(), $"{label} ({state()})");
                done();
            });
        }

        /// <summary>The game's hopper (in an order of our own: the game's differs between computers).</summary>
        internal static Block Hoppers(ICoreServerAPI sapi) => sapi.World.Blocks.Where(b => b?.Code != null && b.Code.Domain == "game" && b.Code.Path.StartsWith("hopper"))
            .OrderBy(b => b.Code.Path, StringComparer.Ordinal).FirstOrDefault();
        Block Chutes(System.Func<Block, bool> that) => sapi.World.Blocks.Where(b => b?.Code != null && b.Code.Domain == "game" && b.Code.Path.StartsWith("chute") && that(b))
            .OrderBy(b => b.Code.Path, StringComparer.Ordinal).FirstOrDefault();
        static string[] Faces(Block b, string key) => b?.Attributes?[key].AsArray<string>(null) ?? new string[0];
        static bool Same(string[] have, params string[] want) => have.OrderBy(v => v).SequenceEqual(want.OrderBy(v => v));
        Block Piece(string[] pull, string[] push, string[] accept) =>
            Chutes(b => Same(Faces(b, "pullFaces"), pull) && Same(Faces(b, "pushFaces"), push) && Same(Faces(b, "acceptFromFaces"), accept));

        BlockEntityContainer Hopper(BlockPos at, ItemStack with)
        {
            if (hopperBlock == null) { Check(false, "the game's hopper exists"); return null; }
            var h = Place<BlockEntityContainer>(at, hopperBlock.Code.ToString());
            if (h != null && with != null) { h.Inventory[0].Itemstack = with; h.Inventory[0].MarkDirty(); }
            return h;
        }
        BlockEntityContainer Chute(BlockPos at) => chuteBlock == null ? null : Place<BlockEntityContainer>(at, chuteBlock.Code.ToString());
        int Count(IInventory inv, Item item) => inv == null ? -1 : inv.Where(sl => sl?.Itemstack?.Collectible == item).Sum(sl => sl.StackSize);
        BlockEntityContainer Put(BlockPos at, Block b) => b == null ? null : Place<BlockEntityContainer>(at, b.Code.ToString());
        BEEnergyCondenser Cond(BlockPos at, int copies, decimal emc = 0)
        {
            var c = Place<BEEnergyCondenser>(at, "vintagee:energycondenser-mk1");
            if (c == null) return null;
            c.Inventory[0].Itemstack = new ItemStack(stickItem, 1); c.Inventory[0].MarkDirty();
            if (copies > 0) { c.Inventory[3].Itemstack = new ItemStack(stickItem, copies); c.Inventory[3].MarkDirty(); }
            c.Stored = emc;
            return c;
        }
        BEAlchemicalChest Chest(BlockPos at) => Place<BEAlchemicalChest>(at, "vintagee:alchemicalchest");
        ChuteLink LinkOf(BEEnergyCondenser c, BlockFacing dir) => c == null ? ChuteLink.None : ChuteOutput.Link(ba, c.Pos, dir, out _, out _);
        void Arrives(string label, BEEnergyCondenser from, BEAlchemicalChest chest) =>
            chuteChecks.Add((label, () => Count(chest?.Inventory, stickItem) > 0, () => $"{Count(chest?.Inventory, stickItem)} sticks in the chest, {Count(from?.Inventory, stickItem)} left in the condenser"));
        void Keeps(string label, BEEnergyCondenser c, int sticks, params BlockEntityContainer[] chutes) =>
            chuteChecks.Add((label, () => Count(c?.Inventory, stickItem) >= sticks && chutes.All(ch => Count(ch?.Inventory, stickItem) <= 0),
                () => $"{Count(c?.Inventory, stickItem)} sticks in the condenser (it had {sticks}), {chutes.Sum(ch => Math.Max(0, Count(ch?.Inventory, stickItem)))} in the chutes"));

        void CheckPieces()
        {
            Check(chuteBlock != null, $"a straight up-down chute exists ({chuteBlock?.Code})");
            // "the items don't even make it into the chute". The game's chutes only take from a container
            // through an opening that pulls; a straight chute lying flat and a hopper have none, so on a
            // condenser's side or under it they took nothing. The condenser now hands its copies to chutes that
            // can only lead away (ChuteOutput), and to nothing that might be bringing things in.
            Check(flat != null && dropFromWest != null && bringsEast != null && tee != null,
                $"the game's chute pieces were found (flat {flat?.Code}, drop {dropFromWest?.Code}, feeder {bringsEast?.Code}, T {tee?.Code})");
            // The game's rule this is all about: a flat straight chute has no opening that pulls.
            Check(flat != null && Faces(flat, "pullFaces").Length == 0 && Faces(hopperBlock, "pullFaces").Length == 0,
                "in the game, a straight chute lying flat and a hopper never pull from a container (which is why they took nothing)");
        }

        /// <summary>The doctor names what each chute touching a condenser does: every answer and side has its text.</summary>
        void CheckDoctorWords()
        {
            string[] untold = Enum.GetValues(typeof(ChuteLink)).Cast<ChuteLink>().Where(l => l != ChuteLink.None).Select(l => "diag-mach-chute-" + l.ToString().ToLowerInvariant())
                .Concat(BlockFacing.ALLFACES.Select(f => "diag-mach-side-" + f.Code)).Where(k => !Lang.HasTranslation("vintagee:" + k, false, false)).ToArray(); // not Get: formatting without its values logs an error
            Check(untold.Length == 0, "the doctor has words for everything a chute next to a condenser can be doing" + (untold.Length == 0 ? "" : ": missing " + string.Join(", ", untold)));
        }

        void HopperFillsAlchemicalChest(BlockPos at)
        {
            var chestIn = Place<BEAlchemicalChest>(at.Copy(), "vintagee:alchemicalchest");
            var hopIn = Hopper(at.AddCopy(0, 1, 0), new ItemStack(stickItem, 4));
            chuteChecks.Add(("a hopper on an alchemical chest fills it", () => Count(chestIn?.Inventory, stickItem) > 0, () => $"{Count(chestIn?.Inventory, stickItem)} sticks in the chest"));
        }

        void ChuteEmptiesAlchemicalChest(BlockPos at)
        {
            var chestOut = Place<BEAlchemicalChest>(at.AddCopy(0, 1, 0), "vintagee:alchemicalchest");
            var hopOut = Chute(at.Copy());
            if (chestOut != null) { chestOut.Inventory[5].Itemstack = new ItemStack(stickItem, 4); chestOut.Inventory[5].MarkDirty(); }
            chuteChecks.Add(("a chute under an alchemical chest takes from it", () => Count(chestOut?.Inventory, stickItem) < 4, () => $"{Count(hopOut?.Inventory, stickItem)} sticks in the chute, {Count(chestOut?.Inventory, stickItem)} left in the chest"));
        }

        void HopperFillsCondenserStorage(BlockPos at)
        {
            var condIn = Place<BEEnergyCondenser>(at.Copy(), "vintagee:energycondenser-mk1");
            Hopper(at.AddCopy(0, 1, 0), new ItemStack(stickItem, 4));
            // No target, so what it's given is burned into EMC: either the sticks or their EMC shows they went in.
            chuteChecks.Add(("a hopper on a condenser fills its storage, not the target", () => condIn != null && condIn.Inventory[0].Empty && (Count(condIn.Inventory, stickItem) > 0 || condIn.Stored > 0), () => $"{Count(condIn?.Inventory, stickItem)} sticks in the condenser, {condIn?.Stored} EMC, target {condIn?.Inventory[0].Itemstack?.Collectible.Code}"));
        }

        void ChuteTakesCondenserCopies(BlockPos at)
        {
            var condOut = Place<BEEnergyCondenser>(at.AddCopy(0, 1, 0), "vintagee:energycondenser-mk1");
            var hopCond = Chute(at.Copy());
            if (condOut != null)
            {
                condOut.Inventory[0].Itemstack = new ItemStack(stickItem, 1); condOut.Inventory[0].MarkDirty();
                condOut.Inventory[3].Itemstack = new ItemStack(stickItem, 4); condOut.Inventory[3].MarkDirty();
            }
            chuteChecks.Add(("a chute under a condenser takes copies of its target, never the target", () => Count(condOut?.Inventory, stickItem) < 5 && condOut?.Inventory[0].Itemstack?.Collectible == stickItem, () => $"{Count(hopCond?.Inventory, stickItem)} sticks in the chute, {Count(condOut?.Inventory, stickItem)} left in the condenser, target still {condOut?.Inventory[0].Itemstack?.Collectible.Code}"));
        }

        void HopperFeedsFurnaceInput(BlockPos at)
        {
            BlockEntityFirepit furnIn = PlaceFurnace(at.Copy(), "dark");
            if (meatItem != null) Hopper(at.AddCopy(0, 1, 0), new ItemStack(meatItem, 2));
            chuteChecks.Add(("a hopper on a matter furnace puts food in its input", () => meatItem == null || furnIn?.inputSlot?.Itemstack?.Collectible == meatItem || furnIn?.outputSlot?.Itemstack != null, () => $"input {furnIn?.inputSlot?.Itemstack?.Collectible.Code} x{furnIn?.inputSlot?.StackSize}, chute inventory {(furnIn as BEMatterFurnace)?.ChuteInventory}"));
        }

        void ChuteTakesFurnaceOutput(BlockPos at)
        {
            BlockEntityFirepit furnOut = PlaceFurnace(at.AddCopy(0, 1, 0), "dark");
            var hopFurn = Chute(at.Copy());
            if (furnOut != null) { furnOut.outputSlot.Itemstack = new ItemStack(stickItem, 3); furnOut.outputSlot.MarkDirty(); }
            chuteChecks.Add(("a chute under a matter furnace takes its output", () => (furnOut?.outputSlot?.StackSize ?? 3) < 3, () => $"{Count(hopFurn?.Inventory, stickItem)} sticks in the chute, output {furnOut?.outputSlot?.StackSize}"));
        }

        void CondenserChuteChestBelow(BlockPos at)
        {
            // Condenser, chute underneath, chest under that: the condenser makes the copies itself here.
            var c1 = Cond(at.AddCopy(0, 2, 0), 0, 5000); var ch1 = Chest(at.Copy()); Chute(at.AddCopy(0, 1, 0));
            Check(LinkOf(c1, BlockFacing.DOWN) == ChuteLink.Pulls, "a chute under a condenser pulls for itself: " + LinkOf(c1, BlockFacing.DOWN));
            Arrives("condenser, chute underneath, alchemical chest below: the copies it makes reach the chest", c1, ch1);
        }

        void CondenserHopperChestBelow(BlockPos at)
        {
            // Condenser, hopper underneath, chest under that.
            var c2 = Cond(at.AddCopy(0, 2, 0), 6); var ch2 = Chest(at.Copy()); Hopper(at.AddCopy(0, 1, 0), null);
            Check(LinkOf(c2, BlockFacing.DOWN) == ChuteLink.HandedTo, "a hopper under a condenser with a chest below is handed the copies: " + LinkOf(c2, BlockFacing.DOWN));
            Arrives("condenser, hopper underneath, alchemical chest below: the copies reach the chest", c2, ch2);
        }

        void CondenserStraightChuteChest(BlockPos at)
        {
            // Condenser and chest side by side with one straight chute between them (the layout that did nothing).
            var c3 = Cond(at.AddCopy(0, 1, 0), 6); var ch3 = Chest(at.AddCopy(2, 1, 0)); Put(at.AddCopy(1, 1, 0), flat);
            Check(LinkOf(c3, BlockFacing.EAST) == ChuteLink.HandedTo, "a straight chute from a condenser's side into a chest is handed the copies: " + LinkOf(c3, BlockFacing.EAST));
            Arrives("condenser, straight chute on its side, alchemical chest: the copies reach the chest", c3, ch3);
        }

        void CondenserTwoStraightChutesChest(BlockPos at)
        {
            // Two straight chutes.
            var c4 = Cond(at.AddCopy(0, 1, 0), 6); var ch4 = Chest(at.AddCopy(3, 1, 0));
            Put(at.AddCopy(2, 1, 0), flat); Put(at.AddCopy(1, 1, 0), flat);
            Check(LinkOf(c4, BlockFacing.EAST) == ChuteLink.HandedTo, "two straight chutes into a chest are handed the copies: " + LinkOf(c4, BlockFacing.EAST));
            Arrives("condenser, two straight chutes, alchemical chest: the copies reach the chest", c4, ch4);
        }

        void CondenserChuteElbowChest(BlockPos at)
        {
            // A straight chute, then an elbow that drops into a chest one lower.
            var c5 = Cond(at.AddCopy(0, 1, 0), 6); var ch5 = Chest(at.AddCopy(2, 0, 0));
            Put(at.AddCopy(1, 1, 0), flat); Put(at.AddCopy(2, 1, 0), dropFromWest);
            Check(LinkOf(c5, BlockFacing.EAST) == ChuteLink.HandedTo, "a straight chute into an elbow that drops into a chest is handed the copies: " + LinkOf(c5, BlockFacing.EAST));
            Arrives("condenser, straight chute, elbow down, alchemical chest: the copies reach the chest", c5, ch5);
        }

        void FeedingChuteLineGetsNoCopies(BlockPos at)
        {
            // What must not change. A line that brings things in (hopper, elbow, straight chute, condenser):
            // the condenser gives it nothing, and what the hopper holds still gets in.
            var c6 = Cond(at.AddCopy(2, 1, 0), 6); var feed = Put(at.AddCopy(1, 1, 0), flat);
            var elbow6 = Put(at.AddCopy(0, 1, 0), bringsEast);
            var hop6 = charcoal == null ? null : Hopper(at.AddCopy(0, 2, 0), new ItemStack(charcoal, 3));
            Check(LinkOf(c6, BlockFacing.WEST) == ChuteLink.BringsIn, "a straight chute fed by an elbow brings things in, so it's handed nothing: " + LinkOf(c6, BlockFacing.WEST));
            Keeps("a condenser gives no copies to a chute line that feeds it", c6, 7, feed, elbow6, hop6);
            // The charcoal goes in and is burned; its EMC becomes more sticks (the target), so those show it arrived.
            chuteChecks.Add(("and that line still feeds it", () => c6 != null && Count(hop6?.Inventory, charcoal) == 0 && (c6.Stored > 0 || Count(c6.Inventory, charcoal) > 0 || Count(c6.Inventory, stickItem) > 7),
                () => $"{Count(hop6?.Inventory, charcoal)} charcoal left in the hopper, {Count(c6?.Inventory, charcoal)} in the condenser, {c6?.Stored} EMC, {Count(c6?.Inventory, stickItem)} sticks (it had 7)"));
        }

        void OpenEndedChuteSpillsNothing(BlockPos at)
        {
            // A straight chute that leads nowhere: nothing is handed over, so nothing spills.
            var c7 = Cond(at.AddCopy(0, 1, 0), 6); var stub = Put(at.AddCopy(1, 1, 0), flat);
            ba.SetBlock(0, at.AddCopy(2, 1, 0));
            Check(LinkOf(c7, BlockFacing.EAST) == ChuteLink.NoEnd, "a straight chute with an open end leads nowhere, so it's handed nothing: " + LinkOf(c7, BlockFacing.EAST));
            Keeps("a condenser spills nothing through a chute with an open end", c7, 7, stub);
        }

        void CondensersJoinedByStraightChute(BlockPos at)
        {
            // Two condensers joined by a straight chute, and by a T: neither gives the other anything.
            var c8 = Cond(at.AddCopy(0, 1, 0), 6); var c9 = Cond(at.AddCopy(2, 1, 0), 6); var between = Put(at.AddCopy(1, 1, 0), flat);
            Check(LinkOf(c8, BlockFacing.EAST) == ChuteLink.OtherCondenser && LinkOf(c9, BlockFacing.WEST) == ChuteLink.OtherCondenser,
                $"two condensers joined by a straight chute hand each other nothing: {LinkOf(c8, BlockFacing.EAST)}, {LinkOf(c9, BlockFacing.WEST)}");
            Keeps("two condensers joined by a straight chute keep their copies (first)", c8, 7, between);
            Keeps("two condensers joined by a straight chute keep their copies (second)", c9, 7, between);
        }

        void CondensersJoinedByTee(BlockPos at)
        {
            var c10 = Cond(at.AddCopy(0, 1, 0), 6); var c11 = Cond(at.AddCopy(2, 1, 0), 6); var teeBe = Put(at.AddCopy(1, 1, 0), tee);
            Check(LinkOf(c10, BlockFacing.EAST) == ChuteLink.BringsIn && LinkOf(c11, BlockFacing.WEST) == ChuteLink.BringsIn,
                $"a T between two condensers may be feeding them both, so it's handed nothing: {LinkOf(c10, BlockFacing.EAST)}, {LinkOf(c11, BlockFacing.WEST)}");
            Keeps("two condensers joined by a T keep their copies (first)", c10, 7, teeBe);
            Keeps("two condensers joined by a T keep their copies (second)", c11, 7, teeBe);
        }

        void HopperOverNothingSpillsNothing(BlockPos at)
        {
            // A hopper with nothing under it would spill: not handed anything.
            var c12 = Cond(at.AddCopy(0, 3, 0), 6); var hop12 = Hopper(at.AddCopy(0, 2, 0), null);
            ba.SetBlock(0, at.AddCopy(0, 1, 0));
            Check(LinkOf(c12, BlockFacing.DOWN) == ChuteLink.OpenEnd, "a hopper under a condenser with nothing below it would spill, so it's handed nothing: " + LinkOf(c12, BlockFacing.DOWN));
            Keeps("a condenser spills nothing through a hopper with nothing below it", c12, 7, hop12);
        }
    }
}
