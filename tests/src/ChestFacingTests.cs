using System;
using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace VintageE
{
    /// <summary>
    /// The Alchemical Chest stands the way it was placed. A player reported it "not rotating (always facing
    /// north)", and the owner asked for everything that is meant to turn to be gone through. The chest is the one
    /// block of Vintage-E's whose model has a front (see the list in the project's notes for this version). Drawing
    /// happens in a player's game, which the test doesn't have; what it checks is which way a chest is set to stand,
    /// that this is kept, and that the game's wrench finds it.
    /// </summary>
    public sealed class ChestFacingTests : VeTest
    {
        ChestFacingTests(Ctx c) : base(c) { }

        [QuickTest]
        static void ChestFacesWhoPlacesIt(Ctx c) => new ChestFacingTests(c).CheckChestFacesWhoPlacesIt();

        void CheckChestFacesWhoPlacesIt()
        {
            Check(!BEAlchemicalChest.TurnedFor(0, 2) && !BEAlchemicalChest.TurnedFor(0.4, -3) && BEAlchemicalChest.TurnedFor(2, 0) && BEAlchemicalChest.TurnedFor(-3, 0.4) && !BEAlchemicalChest.TurnedFor(1, 1),
                "placed from its north or south a chest stands as it always did; from its east or west it is turned a quarter, so a lock faces whoever placed it");
        }

        [LiveTest("ChestFacingTests: the wrench turns an Alchemical Chest, and it stays so")]
        static void WrenchTurnsChest(Ctx c, BlockPos at) => new ChestFacingTests(c).CheckWrenchTurnsChest(at);

        void CheckWrenchTurnsChest(BlockPos at)
        {
            BEAlchemicalChest chest = Place<BEAlchemicalChest>(at, "vintagee:alchemicalchest");
            if (chest == null) return;
            Block block = chest.Block;
            bool startsUnturned = !chest.Turned;
            var saved = new TreeAttribute();
            chest.ToTreeAttributes(saved);
            bool savedPlain = !saved.HasAttribute("vintageeTurned");

            // The wrench's way in: the game asks the block for this, and finds it on the block entity.
            IWrenchOrientable byWrench = block.GetInterface<IWrenchOrientable>(sapi.World, at);
            chest.Inventory[0].Itemstack = new ItemStack(sapi.World.GetBlock(new AssetLocation("game:rock-granite")), 7);
            byWrench?.Rotate(null, new BlockSelection { Position = at, Face = BlockFacing.NORTH }, 1);
            bool turnedByWrench = chest.Turned && chest.Inventory[0].Itemstack?.StackSize == 7;
            Check(startsUnturned && savedPlain && byWrench == chest && turnedByWrench,
                $"a chest starts the way every chest stood before, saved as before; the game's wrench finds it and turns it a quarter with everything in it (turned: {chest.Turned})");

            // Kept: what the server saves and sends is read back turned.
            var turnedTree = new TreeAttribute();
            chest.ToTreeAttributes(turnedTree);
            BlockPos above = at.UpCopy();
            BEAlchemicalChest other = Place<BEAlchemicalChest>(above, "vintagee:alchemicalchest");
            // A saved block entity carries where it stands; this copy stands one higher.
            turnedTree.SetInt("posx", above.X);
            turnedTree.SetInt("posy", above.Y);
            turnedTree.SetInt("posz", above.Z);
            other?.FromTreeAttributes(turnedTree, sapi.World);
            byWrench?.Rotate(null, new BlockSelection { Position = at, Face = BlockFacing.NORTH }, -1);
            Check(turnedTree.GetBool("vintageeTurned") && other != null && other.Turned && other.Inventory[0].Itemstack?.StackSize == 7 && !chest.Turned,
                "a turned chest is saved and read back turned, and a second turn of the wrench puts it back");
        }

        [LiveTest("ChestFacingTests: a turned chest's box")]
        static void ChestBoxTurns(Ctx c, BlockPos at) => new ChestFacingTests(c).CheckChestBoxTurns(at);

        void CheckChestBoxTurns(BlockPos at)
        {
            BEAlchemicalChest chest = Place<BEAlchemicalChest>(at, "vintagee:alchemicalchest");
            if (chest == null) return;
            Block block = chest.Block;
            // Its box turns with it.
            var boxes = new[] { new Cuboidf(0.1f, 0f, 0.3f, 0.9f, 0.8f, 0.7f) };
            Cuboidf turned = BlockEmcMachine.TurnedBoxes(boxes)[0];
            bool boxTurned = Math.Abs(turned.X1 - 0.3f) < 1e-4 && Math.Abs(turned.X2 - 0.7f) < 1e-4 && Math.Abs(turned.Z1 - 0.1f) < 1e-4 && Math.Abs(turned.Z2 - 0.9f) < 1e-4 && Math.Abs(turned.Y2 - 0.8f) < 1e-4;
            chest.SetTurned(true);
            Cuboidf[] selTurned = block.GetSelectionBoxes(sapi.World.BlockAccessor, at);
            chest.SetTurned(false);
            Cuboidf[] sel = block.GetSelectionBoxes(sapi.World.BlockAccessor, at);
            bool selFollows = sel != null && selTurned != null && sel.Length == selTurned.Length && sel.Length > 0
                && Math.Abs(sel[0].X1 - selTurned[0].Z1) < 1e-4 && Math.Abs(sel[0].X2 - selTurned[0].Z2) < 1e-4;
            Check(boxTurned && selFollows, $"a turned chest's selection box is turned with it ({turned.X1:0.##}-{turned.X2:0.##} by {turned.Z1:0.##}-{turned.Z2:0.##})");
        }

        [QuickTest]
        static void OnlyChestTurnsByBlock(Ctx c) => new ChestFacingTests(c).CheckOnlyChestTurnsByBlock();

        void CheckOnlyChestTurnsByBlock()
        {
            Block block = sapi.World.GetBlock(new AssetLocation("vintagee:alchemicalchest"));
            // No block of Vintage-E's is wrench-turnable through its block class. The chest is through its block entity,
            // and since 1.29.13 so is the Power Flower (FlowerSideTests): no other block has a front or a side to stand on.
            string[] others = sapi.World.Blocks.Where(b => b?.Code != null && b.Code.Domain == "vintagee" && b != block && b.GetInterface<IWrenchOrientable>(sapi.World, null) != null).Select(b => b.Code.ToString()).ToArray();
            Check(others.Length == 0 && block.Attributes?["turnInteractionHelp"].AsString(null) == "vintagee:blockhelp-turnchest" && Vintagestory.API.Config.Lang.HasTranslation("vintagee:blockhelp-turnchest", false, false),
                "no block is turned with a wrench by its block class, and the chest says in its help that it can be" + (others.Length > 0 ? ": also " + string.Join(", ", others) : ""));
        }
    }
}
