using FactoryEngine;

namespace FactorySim;

public struct SmelterState : IComponentData
{
    [Header("Production Settings")]
    [Tooltip("Time required to smelt one item in seconds.")]
    [Range(0.1, 60)]
    public float ProcessingTime;

    [Range(1, 100)]
    public int InventoryCapacity;

    [Range(1, 5)]
    public byte Tier;

    public bool Enabled;

    [Header("Power Settings")]

    [Tooltip("Power consumption in kW.")]
    public float PowerConsumption;

    [Header("Runtime Information")]

    [ReadOnly]
    public float ElapsedSeconds;

    [HideInInspector]
    public int InternalCounter;
}