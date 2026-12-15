using FactoryEngine;

namespace FactorySim;

public enum PlayerStates : byte
{
    None,
    Building,
    Removing
}


public struct PlayerState : IComponentData
{
    public byte Value;
}
public struct intPlayerState : IComponentData
{
    public int Value;
}
