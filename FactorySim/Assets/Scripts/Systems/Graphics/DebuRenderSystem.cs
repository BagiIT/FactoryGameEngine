using Brutal.GlfwApi;
using FactoryEngine;

namespace FactorySim;

[UpdateOrder(OrderLast =  true)]
[UpdateInGroup(typeof(PresentationSystemGroup))]
public class DebuRenderSystem : ISystem
{
    private struct DebugRenderSettings : IComponentData
    {
        public bool WireframeEnabled;
        public bool LogPeformaceEnabled;
    }

    private EntityId _settingsEntity;

    public void OnCreate(ref SystemState state)
    {
        _settingsEntity = state.World.Create();
        state.World.Set(_settingsEntity, new DebugRenderSettings());
    }

    public void OnUpdate(ref SystemState state)
    {
        if(!Input.WasKeyPressed(GlfwKey.F9))
            return;
        
        ref var settings = ref state.World.GetRef<DebugRenderSettings>(_settingsEntity);
        settings.WireframeEnabled = !settings.WireframeEnabled;
    }

    public void OnDestroy(ref SystemState state)
    {
        state.World.Destroy(_settingsEntity);
    }

    public static bool IsWireframeEnabled(ref SystemState state)
    {
        foreach (var settings in SystemAPI.Query<RefRO<DebugRenderSettings>>(ref state))
            return settings.ValueRO.WireframeEnabled;

        return false;
    }
}