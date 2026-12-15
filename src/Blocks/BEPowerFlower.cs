using System;
using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace VintageE
{
    /// <summary>
    /// A Power Flower (1.29.2, Project Expansion's): makes EMC every second, with no sunlight needed, as much as 18
    /// collectors and 30 relay bonuses of its tier (the block's <c>emcPerSecond</c>), and pays it straight into its
    /// owner's personal EMC. While the owner isn't in the game it banks what it makes and pays it all when they're back;
    /// broken, the bank goes with the block (<see cref="BlockOwnedMachine"/>). A Compact Sun under it multiplies its
    /// output (<see cref="VintageEConfig.CompactSunBonus"/>), and the server's <see cref="VintageEConfig.PowerFlowerMultiplier"/>.
    /// Since 1.29.13 it can go on a wall or a ceiling too (<see cref="Base"/>), and the sun is then whatever its base plate is on.
    /// </summary>
    public class BEPowerFlower : BlockEntity, IOwnedMachine, IWrenchOrientable
    {
        public string OwnerUid { get; private set; }
        public string OwnerName { get; private set; }
        /// <summary>EMC made while its owner was away, waiting for them.</summary>
        public decimal Stored;
        double basePerSecond;

        public decimal Held { get => Stored; set => Stored = value < 0 ? 0 : value; }

        public override void Initialize(ICoreAPI api)
        {
            base.Initialize(api);
            ReadTier();
            if (api.Side == EnumAppSide.Server) RegisterGameTickListener(OnServerTick, 1000);
        }

        /// <summary>The Matter Upgrader swaps the block in place: read the new tier's numbers.</summary>
        public override void OnExchanged(Block block)
        {
            base.OnExchanged(block);
            ReadTier();
        }

        void ReadTier() => basePerSecond = (Block ?? Api?.World.BlockAccessor.GetBlock(Pos))?.Attributes?["emcPerSecond"].AsDouble(0) ?? 0;

        public double BasePerSecond => basePerSecond;
        // Players' games have the default settings, so they show what the server last sent (as the collector does).
        double shownRate;
        int shownSun = 1;
        bool OnServer => Api?.Side == EnumAppSide.Server;
        public int SunBonus => !OnServer ? shownSun : BlockCompactSun.Behind(Api?.World, Pos, Base) ? BlockCompactSun.Bonus(Api) : 1;

        /// <summary>
        /// The side its base plate is on (1.29.13): down for a flower standing on the ground, as every flower stood
        /// before; a wall's side or up for one put on a wall or a ceiling. A player asked for it, "so we can place it on
        /// a wall....or even ceeling(for deco ;p)". It lives here and not in the block's code, so a flower on a wall is
        /// still vintagee:powerflower-mk1: nothing in a saved world, a recipe, the Matter Upgrader or what a player has
        /// learned changes. It only changes how the flower is drawn and where its Compact Sun goes.
        /// </summary>
        public BlockFacing Base { get; private set; } = BlockFacing.DOWN;

        /// <summary>
        /// Where a flower's plate goes when it is placed: against the block whose side was clicked. Placed into
        /// something that gives way (tall grass, snow), no side was really clicked, and it stands on the ground.
        /// </summary>
        public static BlockFacing BaseFor(BlockSelection sel) => sel != null && sel.DidOffset && sel.Face != null ? sel.Face.Opposite : BlockFacing.DOWN;

        public void SetBase(BlockFacing face)
        {
            face ??= BlockFacing.DOWN;
            if (face == Base) return;
            Base = face;
            // Where the sun counts from has moved with it.
            if (OnServer) { shownSun = SunBonus; shownRate = PerSecond; }
            MarkDirty(true);
        }

        /// <summary>The order a wrench goes through: the ground, the four walls, the ceiling.</summary>
        public static readonly BlockFacing[] TurnOrder = { BlockFacing.DOWN, BlockFacing.NORTH, BlockFacing.EAST, BlockFacing.SOUTH, BlockFacing.WEST, BlockFacing.UP };

        /// <summary>
        /// The game's wrench turns a flower that is already placed (a left-click), one side on each time, keeping
        /// its owner and what it holds. The wrench finds this on the block entity (Block.GetInterface), checks the
        /// land claim, makes the sound and wears itself, as with the Alchemical Chest (1.29.10).
        /// </summary>
        public void Rotate(EntityAgent byEntity, BlockSelection blockSel, int dir)
        {
            int at = Math.Max(0, Array.IndexOf(TurnOrder, Base));
            int n = TurnOrder.Length;
            SetBase(TurnOrder[((at + (dir < 0 ? -1 : 1)) % n + n) % n]);
        }

        /// <summary>
        /// The turn (about X, Y and Z, in radians) that carries the model as it stands on the ground to one with its
        /// plate on <paramref name="face"/>. The model looks the same from all four sides, so one turn a side is all
        /// there is.
        /// </summary>
        public static (float x, float y, float z) AnglesFor(BlockFacing face)
        {
            if (face == BlockFacing.UP) return (GameMath.PI, 0, 0);
            if (face == BlockFacing.NORTH) return (GameMath.PIHALF, 0, 0);
            if (face == BlockFacing.SOUTH) return (-GameMath.PIHALF, 0, 0);
            if (face == BlockFacing.EAST) return (0, 0, GameMath.PIHALF);
            if (face == BlockFacing.WEST) return (0, 0, -GameMath.PIHALF);
            return (0, 0, 0);
        }

        /// <summary>Turns a mesh made for a flower on the ground to one with its plate on <paramref name="face"/>, about the block's middle.</summary>
        public static MeshData Turn(MeshData mesh, BlockFacing face)
        {
            var (x, y, z) = AnglesFor(face);
            if (mesh != null && (x != 0 || y != 0 || z != 0)) mesh.Rotate(new Vec3f(0.5f, 0.5f, 0.5f), x, y, z);
            return mesh;
        }

        bool meshFailed;

        /// <summary>
        /// A flower on a wall or a ceiling is drawn here, turned, and the block's own mesh is left out; one on the
        /// ground is drawn by the game as always. The mesh is made from whatever shape the block has at that moment,
        /// so a change of look or of tier shows.
        /// </summary>
        public override bool OnTesselation(ITerrainMeshPool mesher, ITesselatorAPI tesselator)
        {
            if (Base == BlockFacing.DOWN || Block == null || Block.DrawType != EnumDrawType.JSON) return base.OnTesselation(mesher, tesselator);
            try
            {
                tesselator.TesselateBlock(Block, out MeshData mesh);
                if (mesh == null) return base.OnTesselation(mesher, tesselator);
                mesher.AddMeshData(Turn(mesh, Base));
                return true;
            }
            catch (Exception e)
            {
                if (!meshFailed)
                {
                    meshFailed = true;
                    Api?.Logger.Warning("Vintage-E: the Power Flower at {0} couldn't be drawn on its {1} side ({2}: {3}); it is drawn standing on the ground. Said once for this flower.", Pos, Base.Code, e.GetType().Name, e.Message);
                }
                return base.OnTesselation(mesher, tesselator);
            }
        }

        /// <summary>EMC a second with the server's multiplier and a Compact Sun under it.</summary>
        public double PerSecond
        {
            get
            {
                if (!OnServer) return shownRate;
                double mult = Math.Max(0, VintageEModSystem.Of(Api)?.Config?.PowerFlowerMultiplier ?? 1);
                return basePerSecond * mult * SunBonus;
            }
        }

        public void SetOwner(string uid, string name)
        {
            OwnerUid = uid;
            OwnerName = name;
            MarkDirty(true);
        }

        void OnServerTick(float dt) => Produce(dt);

        /// <summary>One tick's work: makes <paramref name="seconds"/> worth and pays the owner if they're in the game. Returns what it paid.</summary>
        public decimal Produce(float seconds)
        {
            decimal made = EmcTransfer.PerTick(PerSecond * seconds);
            decimal before = Stored;
            Stored = EmcAmount.Add(Stored, made);
            IServerPlayer owner = OwnedMachine.OnlineOwner(Api, OwnerUid);
            decimal paid = 0;
            if (owner != null && Stored > 0)
            {
                paid = Stored;
                PlayerEmc.AddEmcExact(owner, Stored);
                Stored = 0;
            }
            // Sent to players only when what's waiting or the rate changes (not every second while it pays).
            double rate = PerSecond;
            if (Stored != before || Math.Abs(rate - shownRate) > 1e-9)
            {
                shownRate = rate;
                shownSun = SunBonus;
                MarkDirty(false);
            }
            return paid;
        }

        public override void ToTreeAttributes(ITreeAttribute tree)
        {
            base.ToTreeAttributes(tree);
            if (OwnerUid != null) tree.SetString("ownerUid", OwnerUid);
            if (OwnerName != null) tree.SetString("ownerName", OwnerName);
            EmcAmount.Write(tree, "emc", Stored);
            tree.SetDouble("rate", OnServer ? PerSecond : shownRate);
            tree.SetInt("sun", SunBonus);
            // Only when it isn't on the ground, so a flower saved before 1.29.13 and one saved now read the same.
            if (Base != BlockFacing.DOWN) tree.SetString("vintageeBase", Base.Code);
        }

        public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldAccessForResolve)
        {
            base.FromTreeAttributes(tree, worldAccessForResolve);
            OwnerUid = tree.GetString("ownerUid");
            OwnerName = tree.GetString("ownerName");
            Stored = EmcAmount.Read(tree, "emc");
            shownRate = tree.GetDouble("rate");
            shownSun = Math.Max(1, tree.GetInt("sun", 1));
            string side = tree.GetString("vintageeBase");
            BlockFacing was = Base;
            Base = (side == null ? null : BlockFacing.FromCode(side)) ?? BlockFacing.DOWN;
            // The player's game draws the flower again when the server says it was turned.
            if (was != Base && Api?.Side == EnumAppSide.Client) Api.World.BlockAccessor.MarkBlockDirty(Pos);
        }

        public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
        {
            base.GetBlockInfo(forPlayer, dsc);
            dsc.AppendLine(OwnerName == null ? Lang.Get("vintagee:owned-noowner")
                : Lang.Get(forPlayer?.PlayerUID == OwnerUid ? "vintagee:owned-owner-you" : "vintagee:owned-owner", OwnerName));
            int sun = SunBonus;
            dsc.AppendLine(Lang.Get(sun > 1 ? "vintagee:flower-rate-sun" : "vintagee:flower-rate", EmcFormat.Format(PerSecond), sun));
            if (Base != BlockFacing.DOWN) dsc.AppendLine(Lang.Get("vintagee:flower-base", Lang.Get("vintagee:flower-base-" + Base.Code)));
            if (Stored > 0) dsc.AppendLine(Lang.Get("vintagee:flower-waiting", EmcFormat.Total(Stored)));
        }
    }
}
