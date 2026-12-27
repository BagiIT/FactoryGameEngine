using FactoryEngine;

namespace FactorySim;

public struct Inventory : IComponentData
{
    public ItemStack[] Slots;

    public int Capacity => Slots?.Length ?? 0;

    public Inventory(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        Slots = new ItemStack[capacity];
    }
}

public struct ItemStack
{
    public uint ItemId;
    public int Amount;
    public bool IsEmpty => ItemId == 0 || Amount <= 0;
    
    public ItemStack(uint itemId, int amount)
    {
        ItemId = itemId;
        Amount = amount;
    }

    public void Clear()
    {
        ItemId = 0;
        Amount = 0;
    }
}