using System;
using Vintagestory.API.Config;

namespace Vintagestory.API.Common;

public class ItemSlotCreative : ItemSlot
{
	public ItemSlotCreative(InventoryBase inventory)
		: base(inventory)
	{
	}

	public override ItemStack TakeOutWhole()
	{
		return Itemstack.Clone();
	}

	public override ItemStack TakeOut(int quantity)
	{
		ItemStack emptyClone = Itemstack.GetEmptyClone();
		emptyClone.StackSize = quantity;
		return emptyClone;
	}

	public override int TryPutInto(ItemSlot sinkSlot, ref ItemStackMoveOperation op)
	{
		if (!sinkSlot.CanTakeFrom(this) || !CanTake() || Itemstack == null)
		{
			return 0;
		}
		InventoryBase inventoryBase = sinkSlot.Inventory;
		if (inventoryBase != null && !inventoryBase.CanContain(sinkSlot, this))
		{
			return 0;
		}
		if (op.ShiftDown)
		{
			if (Empty)
			{
				return 0;
			}
			int maxStackSize = Itemstack.Collectible.MaxStackSize;
			if (sinkSlot.Itemstack == null)
			{
				op.RequestedQuantity = maxStackSize;
			}
			else
			{
				op.RequestedQuantity = maxStackSize - sinkSlot.StackSize;
			}
		}
		if (sinkSlot.Itemstack == null)
		{
			int quantity = Math.Min(sinkSlot.GetRemainingSlotSpace(itemstack), op.RequestedQuantity);
			sinkSlot.Itemstack = TakeOut(quantity);
			sinkSlot.OnItemSlotModified(sinkSlot.Itemstack);
			op.MovedQuantity = sinkSlot.StackSize;
			return op.MovedQuantity;
		}
		ItemStack itemStack = Itemstack.Clone();
		ItemStackMergeOperation itemStackMergeOperation = (ItemStackMergeOperation)(op = op.ToMergeOperation(sinkSlot, this));
		int requestedQuantity = op.RequestedQuantity;
		op.RequestedQuantity = Math.Min(sinkSlot.GetRemainingSlotSpace(itemstack), op.RequestedQuantity);
		sinkSlot.Itemstack.Collectible.TryMergeStacks(itemStackMergeOperation);
		Itemstack = itemStack;
		if (itemStackMergeOperation.MovedQuantity > 0)
		{
			sinkSlot.OnItemSlotModified(sinkSlot.Itemstack);
		}
		op.RequestedQuantity = requestedQuantity;
		return op.MovedQuantity;
	}

	protected override void ActivateSlotLeftClick(ItemSlot sinkSlot, ref ItemStackMoveOperation op)
	{
		if (Empty)
		{
			sinkSlot.TakeOutWhole();
		}
		else if (sinkSlot.Empty)
		{
			op.RequestedQuantity = StackSize;
			TryPutInto(sinkSlot, ref op);
		}
		else if (sinkSlot.Itemstack.Equals(op.World, Itemstack, GlobalConstants.IgnoredStackAttributes))
		{
			op.RequestedQuantity = 1;
			ItemStackMergeOperation op2 = (ItemStackMergeOperation)(op = op.ToMergeOperation(sinkSlot, this));
			ItemStack itemStack = Itemstack.Clone();
			sinkSlot.Itemstack.Collectible.TryMergeStacks(op2);
			Itemstack = itemStack;
		}
		else
		{
			sinkSlot.TakeOutWhole();
		}
	}

	protected override void ActivateSlotMiddleClick(ItemSlot sinkSlot, ref ItemStackMoveOperation op)
	{
		if (!Empty)
		{
			sinkSlot.Itemstack = Itemstack.Clone();
			sinkSlot.Itemstack.StackSize = Itemstack.Collectible.MaxStackSize;
			op.MovedQuantity = Itemstack.Collectible.MaxStackSize;
			sinkSlot.OnItemSlotModified(sinkSlot.Itemstack);
		}
	}

	protected override void ActivateSlotRightClick(ItemSlot sourceSlot, ref ItemStackMoveOperation op)
	{
		if (!Empty)
		{
			if (sourceSlot.Empty)
			{
				op.RequestedQuantity = 1;
				sourceSlot.TryPutInto(this, ref op);
			}
			else
			{
				sourceSlot.TakeOut(1);
			}
		}
	}

	public override bool TryFlipWith(ItemSlot itemSlot)
	{
		bool num = (itemSlot.Empty || CanHold(itemSlot)) && (Empty || CanTake());
		bool flag = (Empty || itemSlot.CanHold(this)) && (itemSlot.Empty || itemSlot.CanTake());
		if (num & flag)
		{
			itemSlot.Itemstack = Itemstack.Clone();
			itemSlot.OnItemSlotModified(itemSlot.Itemstack);
			return true;
		}
		return false;
	}

	protected override void FlipWith(ItemSlot withslot)
	{
		ItemStack itemStack = Itemstack.Clone();
		if (withslot.Itemstack != null && withslot.Itemstack.Equals(Itemstack))
		{
			itemStack.StackSize += withslot.Itemstack.StackSize;
		}
		withslot.Itemstack = itemStack;
	}

	public override void OnItemSlotModified(ItemStack sinkStack)
	{
		if (itemstack != null)
		{
			itemstack.StackSize = 1;
		}
		base.OnItemSlotModified(sinkStack);
	}
}
