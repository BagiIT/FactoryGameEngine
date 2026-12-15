using Brutal.Numerics;
using FactoryEngine;

namespace FactorySim;

public struct PlayerTag: IComponentData{}

public struct PlayerMouseData : IComponentData
{
    public float2 MouseInWorldPos;
    public int2 TilePos;

    public EntityId HoverEntity;
}