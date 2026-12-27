using FactoryEngine;

namespace FactorySim;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(DefinitionSystem))]
public sealed class PlayerInventoryInitializationSystem
    : SystemBase
{
    public override void OnCreate(ref SystemState state)
    {
        var definitions = state.GetSystem<
            SimulationSystemGroup,
            DefinitionSystem>();

        foreach (var (_, inventory) in
                 SystemAPI.Query<
                     RefRO<PlayerTag>,
                     RefRW<Inventory>>(ref state))
        {
            ref Inventory inv = ref inventory.ValueRW;

            InventoryUtils.Add(
                ref inv,
                definitions.Item(1),
                150);

            InventoryUtils.Add(
                ref inv,
                definitions.Item(2),
                45);

            InventoryUtils.Add(
                ref inv,
                definitions.Item(3),
                10);

            InventoryUtils.Add(
                ref inv,
                definitions.Item(4),
                5);

            break;
        }
    }

    public override void OnUpdate(ref SystemState state)
    {
    }
}