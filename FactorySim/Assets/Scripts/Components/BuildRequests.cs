using System.Runtime.InteropServices.ComTypes;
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
    public ConstructionAction Action { get; }
    public int X { get; }
    public int Y { get; }
    public BlockId Block { get; }
    public BuildRequest(
        ConstructionAction action,
        int x = 0,
        int y = 0,
        BlockId block = BlockId.None)
    {
        Action = action;
        X = x;
        Y = y;
        Block = block;
    }
}

public struct BuildRequests : IComponentData
{
    public Queue<BuildRequest> Pending;
}