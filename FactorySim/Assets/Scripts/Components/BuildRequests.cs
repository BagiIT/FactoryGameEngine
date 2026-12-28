using System.Runtime.InteropServices.ComTypes;
using CommunityToolkit.HighPerformance.Enumerables;
using FactoryEngine;

namespace FactorySim;

public enum ConstructionAction
{
    Place,
    Remove,
    FillWorld,
    FillChunk
}

[System.Serializable]
public struct BuildRequest
{
    public ConstructionAction Action;
    public int X;
    public int Y;
    public uint ItemId;
    public int InventorySlot;
    
    public BuildRequest(
        ConstructionAction action,
        int x = 0,
        int y = 0,
        uint itemId = 0,
        int inventorySlot = -1)
    {
        Action = action;
        X = x;
        Y = y;
        ItemId = itemId;
        InventorySlot = inventorySlot;
    }
}

public struct BuildRequests : IComponentData
{
    public Queue<BuildRequest> Pending;
}