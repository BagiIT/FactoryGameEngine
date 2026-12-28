namespace FactorySim;

public static class InventoryUtils
{
    public static long GetAmount(in Inventory inventory, uint itemId)
    {
        if (itemId == 0 || inventory.Slots == null)
            return 0;

        long total = 0;

        for (int i = 0; i < inventory.Slots.Length; i++)
        {
            ref readonly ItemStack slot = ref inventory.Slots[i];
            if(slot.ItemId == itemId)
                total += slot.Amount;
        }

        return total;
    }

    public static bool HasItem(in Inventory inventory,uint itemId, int amount = 1)
    {
        if (itemId == 0 || amount <= 0 || inventory.Slots == null)
        {
            return false;
        }

        int remaining = amount;

        for (int i = 0; i < inventory.Slots.Length; i++)
        {
            ref readonly ItemStack slot = ref inventory.Slots[i];
            
            if(slot.ItemId != itemId)
                continue;

            remaining -= slot.Amount;

            if (remaining <= 0)
                return true;
        }

        return false;
    }

    public static int Add(ref Inventory inventory, ItemDefinition item, int amount)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentOutOfRangeException.ThrowIfNegative(amount);

        if (item.ItemId == 0 || item.MaxStack <= 0)
            throw new ArgumentException($"Invalid item definition.", nameof(item));

        if (inventory.Slots == null || amount == 0)
            return amount;
        int remaining = amount;
        for (int i = 0; i < inventory.Slots.Length; i++)
        {
            ref ItemStack slot = ref inventory.Slots[i];
            if (slot.ItemId != item.ItemId)
                continue;

            int available = item.MaxStack - slot.Amount;
            if(available <= 0)
                continue;

            int added = Math.Min(remaining, available);
            slot.Amount += added;
            remaining -= added;

            if (remaining == 0)
                return 0;
        }

        for (int i = 0; i < inventory.Slots.Length; i++)
        {
            ref ItemStack slot = ref inventory.Slots[i];
            if(!slot.IsEmpty)
                continue;

            int added = Math.Min(remaining, item.MaxStack);
            slot.ItemId = item.ItemId;
            slot.Amount = added;

            remaining -= added;
            if (remaining == 0)
                return 0;
        }

        return remaining;
    }

    public static bool TryRemove(ref Inventory inventory, uint itemId, int amount)
    {
        if (!HasItem(inventory, itemId, amount))
            return false;

        int remaining = amount;

        for (int i = 0; i < inventory.Slots.Length; i++)
        {
            ref ItemStack slot =
                ref inventory.Slots[i];

            if (slot.ItemId != itemId)
                continue;

            int removed = Math.Min(
                slot.Amount,
                remaining);

            slot.Amount -= removed;
            remaining -= removed;

            if (slot.Amount == 0)
                slot = default;

            if (remaining == 0)
                return true;
        }

        return false;
    }
    
    public static int GetUsedSlots(
        in Inventory inventory)
    {
        if (inventory.Slots == null)
            return 0;

        int count = 0;

        for (int i = 0; i < inventory.Slots.Length; i++)
        {
            if (!inventory.Slots[i].IsEmpty)
                count++;
        }

        return count;
    }

    public static void Clear(ref Inventory inventory)
    {
        if (inventory.Slots == null)
            return;

        Array.Clear(inventory.Slots);
    }
}