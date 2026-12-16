using System;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Vintagestory.API.Common;

/// <summary>
/// Passive physics system for entities.
/// <br />Uses the "passivephysics" code
/// </summary>
/// <example><code lang="json">
/// "behaviors": [
///  {
///     "code": "passivephysics"
///     "groundDragFactor": 1,
///     "airDragFactor": 0.25,
///     "gravityFactor": 0.75
///  }
/// ]
/// </code></example>
[DocumentAsJson]
[AddDocumentationProperty("waterDragFactor", "Gravity drag factor when in water", "System.Double", "Optional", "1", false)]
[AddDocumentationProperty("airDragFactor", "Gravity drag factor when falling. Overrides airDragFallingFactor when present", "System.Double", "Optional", "1", false)]
[AddDocumentationProperty("airDragFallingFactor", "Gravity drag factor when falling", "System.Double", "Optional", "1", false)]
[AddDocumentationProperty("groundDragFactor", "Horizontal drag factor when on the ground", "System.Double", "Optional", "1", false)]
[AddDocumentationProperty("gravityFactor", "Multiplier for gravity strength", "System.Double", "Optional", "1", false)]
public class EntityBehaviorPassivePhysics : PhysicsBehaviorBase, IPhysicsTickable, IRemotePhysics
{
	protected readonly Vec3d prevPos = new Vec3d();

	protected double motionBeforeY;

	protected bool feetInLiquidBefore;

	protected bool onGroundBefore;

	protected bool swimmingBefore;

	protected bool collidedBefore;

	protected Vec3d newPos = new Vec3d();

	/// <summary>
	/// The amount of drag while travelling through water.
	/// </summary>
	public double WaterDragValue = GlobalConstants.WaterDrag;

	/// <summary>
	/// The amount of drag while travelling through the air.
	/// </summary>
	public double AirDragValue = GlobalConstants.AirDragAlways;

	/// <summary>
	/// The amount of drag while travelling on the ground.
	/// </summary>
	public double GroundDragValue = 0.699999988079071;

	/// <summary>
	/// The amount of drag while travelling on the ground.
	/// </summary>
	public double BoyancyMul = 1.0;

	/// <summary>
	/// The amount of gravity applied per tick to this entity.
	/// </summary>
	public double GravityPerSecond = GlobalConstants.GravityPerSecond;

	/// <summary>
	/// If set, will test for entity collision every tick (expensive)
	/// </summary>
	public Action<float> OnPhysicsTickCallback;

	/// <summary>
	/// True when theres 1000 currently loaded entities. This will cause dropped items to enter a physics dormancy state if the conditions are right. Set by ModSystemDormancyStateChecker in EntityItemRenderer.cs
	/// </summary>
	public static bool UsePhysicsDormancyStateServer;

	/// <summary>
	/// Used for performance, to put near-stationary passive entities (eg. EntityItem) into a low update state
	/// </summary>
	protected int restingCounter;

	[ThreadStatic]
	private static BlockPos tmpPos;

	public Entity Entity => entity;

	public bool Ticking { get; set; } = true;

	public EntityBehaviorPassivePhysics(Entity entity)
		: base(entity)
	{
	}

	public void SetState(EntityPos pos)
	{
		prevPos.Set(pos);
		motionBeforeY = pos.Motion.Y;
		Entity entity = base.entity;
		onGroundBefore = entity.OnGround;
		feetInLiquidBefore = entity.FeetInLiquid;
		swimmingBefore = entity.Swimming;
		collidedBefore = entity.Collided;
	}

	public virtual void SetProperties(JsonObject attributes)
	{
		WaterDragValue = 1.0 - (1.0 - WaterDragValue) * attributes["waterDragFactor"].AsDouble(1.0);
		JsonObject jsonObject = attributes["airDragFactor"];
		double num = (jsonObject.Exists ? jsonObject.AsDouble(1.0) : attributes["airDragFallingFactor"].AsDouble(1.0));
		AirDragValue = 1.0 - (1.0 - AirDragValue) * num;
		if (entity.WatchedAttributes.HasAttribute("airDragFactor"))
		{
			AirDragValue = 1f - (1f - GlobalConstants.AirDragAlways) * (float)entity.WatchedAttributes.GetDouble("airDragFactor");
		}
		GroundDragValue = 0.3 * attributes["groundDragFactor"].AsDouble(1.0);
		GravityPerSecond *= attributes["gravityFactor"].AsDouble(1.0);
		BoyancyMul = attributes["boyancyMul"].AsDouble(1.0);
		if (entity.WatchedAttributes.HasAttribute("gravityFactor"))
		{
			GravityPerSecond = GlobalConstants.GravityPerSecond * (float)entity.WatchedAttributes.GetDouble("gravityFactor");
		}
	}

	public override void Initialize(EntityProperties properties, JsonObject attributes)
	{
		Init();
		SetProperties(attributes);
		if (entity.Api is ICoreServerAPI coreServerAPI)
		{
			coreServerAPI.Server.AddPhysicsTickable(this);
			return;
		}
		EnumHandling handled = EnumHandling.Handled;
		OnReceivedServerPos(isTeleport: true, ref handled);
	}

	public void OnReceivedClientPos(int version)
	{
		if (version > previousVersion)
		{
			previousVersion = version;
			HandleRemotePhysics(1f / 15f, isTeleport: true);
		}
		else
		{
			HandleRemotePhysics(1f / 15f, isTeleport: false);
		}
	}

	public void HandleRemotePhysics(float dt, bool isTeleport)
	{
		if (nPos == null)
		{
			nPos = new Vec3d();
			nPos.Set(entity.Pos);
		}
		float num = dt * 60f;
		EntityPos entityPos = lPos;
		entityPos.SetFrom(nPos);
		nPos.Set(entity.Pos);
		Vec3d motion = entityPos.Motion;
		if (isTeleport)
		{
			entityPos.SetFrom(nPos);
		}
		motion.X = (nPos.X - entityPos.X) / (double)num;
		motion.Y = (nPos.Y - entityPos.Y) / (double)num;
		motion.Z = (nPos.Z - entityPos.Z) / (double)num;
		if (motion.Length() > 20.0)
		{
			motion.Set(0.0, 0.0, 0.0);
		}
		entity.Pos.Motion.Set(motion);
		PhysicsBehaviorBase.collisionTester.NewTick(entityPos);
		SetState(entityPos);
		RemoteMotionAndCollision(entityPos, num);
		ApplyTests(entityPos);
	}

	public void RemoteMotionAndCollision(EntityPos pos, float dtFactor)
	{
		double num = GravityPerSecond / 60.0 * (double)dtFactor + Math.Max(0.0, -0.014999999664723873 * pos.Motion.Y * (double)dtFactor);
		pos.Motion.Y -= num;
		PhysicsBehaviorBase.collisionTester.ApplyTerrainCollision(entity, pos, dtFactor, ref newPos, 0f, CollisionYExtra);
		bool flag = pos.Motion.Y < 0.0;
		entity.OnGround = entity.CollidedVertically & flag;
		pos.Motion.Y += num;
		pos.SetPos(nPos);
	}

	public void MotionAndCollision(EntityPos pos, float dt)
	{
		float num = 60f * dt;
		Entity entity = base.entity;
		Vec3d motion = pos.Motion;
		IBlockAccessor blockAccessor = entity.World.BlockAccessor;
		int dimension = pos.Dimension;
		if (onGroundBefore)
		{
			if (motion.HorLength() < 1E-05)
			{
				motion.X = 0.0;
				motion.Z = 0.0;
			}
			else if (!feetInLiquidBefore)
			{
				Block blockRaw = blockAccessor.GetBlockRaw((int)pos.X, (int)(pos.InternalY - 0.05000000074505806), (int)pos.Z, 1);
				double num2 = 1.0 - GroundDragValue * (double)blockRaw.DragMultiplier;
				motion.X *= num2;
				motion.Z *= num2;
			}
		}
		Block block = null;
		if (feetInLiquidBefore || swimmingBefore)
		{
			motion.Scale(Math.Pow(WaterDragValue, dt * 33f));
			if ((object)tmpPos == null)
			{
				tmpPos = new BlockPos(pos.Dimension);
			}
			tmpPos.Set(pos);
			block = blockAccessor.GetBlock(tmpPos, 2);
			if (feetInLiquidBefore && block is IBlockFlowing { IsStill: false } blockFlowing)
			{
				float num3 = 300f / GameMath.Clamp(entity.MaterialDensity, 750f, 2500f) * num;
				FastVec3f pushVector = blockFlowing.GetPushVector(tmpPos);
				motion.Add(pushVector * num3);
			}
		}
		else
		{
			motion.Scale((float)Math.Pow(AirDragValue, dt * 33f));
		}
		if (entity.ApplyGravity)
		{
			double num4 = GravityPerSecond / 60.0 * (double)num;
			if (entity.Swimming)
			{
				float num5 = GameMath.Clamp(1f - entity.MaterialDensity / (float)block.MaterialDensity, -1f, 1f);
				Block blockRaw2 = blockAccessor.GetBlockRaw((int)pos.X, (int)(pos.InternalY + 1.0), (int)pos.Z, 2);
				float num6 = GameMath.Clamp((float)(int)pos.Y + (float)block.LiquidLevel / 8f + (blockRaw2.IsLiquid() ? 1.125f : 0f) - (float)pos.Y - (entity.SelectionBox.Y2 - (float)entity.SwimmingOffsetY), 0f, 1f);
				double num7 = GameMath.Clamp(60f * num5 * num6, -0.5f, 1.5f) - 1f;
				double num8 = GameMath.Clamp(10.0 * Math.Abs(motion.Length() * (double)num) - 0.019999999552965164, 1.0, 1.25);
				motion.Y += num4 * num7 * BoyancyMul;
				motion.Mul(1.0 / num8);
			}
			else
			{
				motion.Y -= num4;
			}
		}
		double num9 = motion.X * (double)num + pos.X;
		double num10 = motion.Y * (double)num + pos.Y;
		double num11 = motion.Z * (double)num + pos.Z;
		applyCollision(pos, num);
		Vec3d vec3d = newPos;
		if (blockAccessor.IsNotTraversable((int)num9, (int)pos.Y, (int)pos.Z, dimension))
		{
			vec3d.X = pos.X;
		}
		if (blockAccessor.IsNotTraversable((int)pos.X, (int)num10, (int)pos.Z, dimension))
		{
			vec3d.Y = pos.Y;
		}
		if (blockAccessor.IsNotTraversable((int)pos.X, (int)pos.Y, (int)num11, dimension))
		{
			vec3d.Z = pos.Z;
		}
		pos.SetPos(vec3d);
		if ((num9 < vec3d.X && motion.X < 0.0) || (num9 > vec3d.X && motion.X > 0.0))
		{
			motion.X = 0.0;
		}
		if ((num10 < vec3d.Y && motion.Y < 0.0) || (num10 > vec3d.Y && motion.Y > 0.0))
		{
			motion.Y = 0.0;
		}
		if ((num11 < vec3d.Z && motion.Z < 0.0) || (num11 > vec3d.Z && motion.Z > 0.0))
		{
			motion.Z = 0.0;
		}
	}

	protected virtual void applyCollision(EntityPos pos, float dtFactor)
	{
		PhysicsBehaviorBase.collisionTester.ApplyTerrainCollision(entity, pos, dtFactor, ref newPos, 0f, CollisionYExtra);
	}

	public void ApplyTests(EntityPos pos)
	{
		Entity entity = base.entity;
		IBlockAccessor blockAccessor = entity.World.BlockAccessor;
		bool flag = pos.Motion.Y <= 0.0;
		entity.OnGround = entity.CollidedVertically & flag;
		Block blockRaw = blockAccessor.GetBlockRaw((int)pos.X, (int)pos.InternalY, (int)pos.Z, 2);
		entity.FeetInLiquid = blockRaw.MatterState == EnumMatterState.Liquid;
		entity.InLava = blockRaw.LiquidCode == "lava";
		if (entity.FeetInLiquid)
		{
			Block blockRaw2 = blockAccessor.GetBlockRaw((int)pos.X, (int)(pos.InternalY + 1.0), (int)pos.Z, 2);
			float num = (float)(int)pos.Y + (float)blockRaw.LiquidLevel / 8f + (blockRaw2.IsLiquid() ? 1.125f : 0f) - (float)pos.Y - (entity.SelectionBox.Y2 - (float)entity.SwimmingOffsetY);
			entity.Swimming = num > 0f;
			if (!feetInLiquidBefore && !(entity is EntityAgent { MountedOn: not null }) && !IsFirstTick(entity))
			{
				entity.OnCollideWithLiquid();
			}
		}
		else
		{
			entity.Swimming = false;
			if (swimmingBefore || feetInLiquidBefore)
			{
				entity.OnExitedLiquid();
			}
		}
		if (!collidedBefore && entity.Collided)
		{
			entity.OnCollided();
		}
		if (entity.OnGround)
		{
			if (!onGroundBefore)
			{
				entity.OnFallToGround(motionBeforeY);
			}
			entity.PositionBeforeFalling.Set(newPos);
		}
		if (GlobalConstants.OutsideWorld(pos.X, pos.Y, pos.Z, entity.World.BlockAccessor))
		{
			entity.DespawnReason = new EntityDespawnData
			{
				Reason = EnumDespawnReason.Death,
				DamageSourceForDeath = new DamageSource
				{
					Source = EnumDamageSource.Fall
				}
			};
			return;
		}
		Cuboidd entityBox = PhysicsBehaviorBase.collisionTester.entityBox;
		int num2 = (int)entityBox.X2;
		int num3 = (int)entityBox.Y2;
		int num4 = (int)entityBox.Z2;
		int num5 = (int)entityBox.Z1;
		BlockPos blockPos = PhysicsBehaviorBase.collisionTester.tmpPos;
		blockPos.SetDimension(entity.Pos.Dimension);
		for (int i = (int)entityBox.Y1; i <= num3; i++)
		{
			for (int j = (int)entityBox.X1; j <= num2; j++)
			{
				for (int k = num5; k <= num4; k++)
				{
					blockPos.Set(j, i, k);
					blockAccessor.GetBlock(blockPos).OnEntityInside(entity.World, entity, blockPos);
				}
			}
		}
		OnPhysicsTickCallback?.Invoke(0f);
		entity.PhysicsUpdateWatcher?.Invoke(0f, prevPos);
	}

	public void OnPhysicsTick(float dt)
	{
		Entity entity = base.entity;
		if (entity.State != EnumEntityState.Active || !Ticking)
		{
			return;
		}
		EntityPos pos = entity.Pos;
		if (UsePhysicsDormancyStateServer)
		{
			if (entity.OnGround && entity.NearestPlayerDistance > 7f && pos.Motion.LengthSq() < 0.0001)
			{
				restingCounter++;
				if (restingCounter > 90 && restingCounter % 15 != 0)
				{
					return;
				}
			}
			else
			{
				restingCounter = 0;
			}
		}
		IMountable mountable = mountableSupplier;
		if (mountable == null || !mountable.IsBeingControlled() || entity.World.Side != EnumAppSide.Server)
		{
			PhysicsBehaviorBase.collisionTester.AssignToEntity(this, pos.Dimension);
			int num = ((!(pos.Motion.Length() > 0.1)) ? 1 : 10);
			float dt2 = dt / (float)num;
			for (int i = 0; i < num; i++)
			{
				SetState(pos);
				MotionAndCollision(pos, dt2);
				ApplyTests(pos);
			}
			entity.Pos.SetFrom(pos);
		}
	}

	public void AfterPhysicsTick(float dt)
	{
		entity.AfterPhysicsTick?.Invoke();
	}

	protected virtual bool IsFirstTick(Entity entity)
	{
		EntityPos previousServerPos = entity.PreviousServerPos;
		if (previousServerPos.X == 0.0 && previousServerPos.Y == 0.0 && previousServerPos.Z == 0.0 && prevPos.X == 0.0 && prevPos.Y == 0.0)
		{
			return prevPos.Z == 0.0;
		}
		return false;
	}

	public override void OnEntityDespawn(EntityDespawnData despawn)
	{
		if (sapi != null)
		{
			sapi.Server.RemovePhysicsTickable(this);
		}
	}

	public override string PropertyName()
	{
		return "entitypassivephysics";
	}
}
