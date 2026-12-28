namespace FactorySim;

public static class InventoryOperations
{
    public static bool IsValidSlot(in Inventory inventory, int slot)
    {
        return inventory.Slots != null && (uint)slot < (uint)inventory.Slots.Length;
    }

    public static bool TryMove(in Inventory inventory, int sourecIndex, int destinationIndex, int amount, int maxStack)
    {
        if (!IsValidSlot(inventory, sourecIndex) || !IsValidSlot(inventory, destinationIndex))
        {
            return false;
        }

        if (sourecIndex == destinationIndex)
            return false;

        if (amount <= 0 || maxStack <= 0)
        {
            return false;
        }

        ref ItemStack source = ref inventory.Slots[sourecIndex];

        ref ItemStack destination = ref inventory.Slots[destinationIndex];

        if (source.IsEmpty || amount > source.Amount)
            return false;

        if (destination.IsEmpty)
        {
            int moved = Math.Min(amount, maxStack);
            destination = new ItemStack
            {
                ItemId = source.ItemId,
                Amount = moved
            };
            source.Amount -= moved;

            if (source.Amount <= 0)
                source = default;

            return true;
        }

        if (destination.ItemId == source.ItemId)
        {
            int availableSpace = maxStack - destination.Amount;
            if (availableSpace <= 0)
                return false;

            int moved = Math.Min(amount, availableSpace);
            destination.Amount += moved;
            source.Amount -= moved;

            if (source.Amount <= 0)
                source = default;

            return true;
        }

        if (amount != source.Amount)
            return false;

        (destination, source) = (source, destination);

        return true;
    }

    public static bool TryConsume(in Inventory inventory, int slot, uint expectedItemId, int amount)
    {
        if (!IsValidSlot(in inventory, slot))
            return false;

        if (amount <= 0)
            return false;
        
        ref ItemStack stack = ref inventory.Slots[slot];

        if (stack.IsEmpty || stack.ItemId != expectedItemId || stack.Amount < amount)
            return false;

        stack.Amount -= amount;
        if (stack.Amount == 0)
            stack = default;

        return true;
    }

    public static int GetSplitAmount(int amount)
    {
        if (amount <= 0)
            return 0;

        return amount / 2 + amount % 2;
    }
}