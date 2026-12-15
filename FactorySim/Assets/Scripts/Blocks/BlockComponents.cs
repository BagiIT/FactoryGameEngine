using FactoryEngine;

namespace FactorySim;

public struct PlacedBlock : IComponentData
{
    public BlockId Id;
    public int Width;
    public int Height;
}

public struct ConveyorTag : IComponentData { }
public struct CraftingStationTag : IComponentData { }
public struct TreeTag : IComponentData { }
public struct OreTag : IComponentData { }