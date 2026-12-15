using Brutal.GlfwApi;
using Brutal.Numerics;
using FactoryEngine;
using FactoryEngine.Components;

namespace FactorySim;


[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(CameraSystem))]
[UpdateBefore(typeof(ConstructionInpuSystem))]
public partial struct PlayerSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        
    }

    public void OnUpdate(ref SystemState state)
    {
        foreach (var (pmouseData,tag,pstate) in SystemAPI.Query<RefRW<PlayerMouseData>, RefRO<PlayerTag>, RefRW<PlayerState>>(ref state))
        {
            if(!SystemAPI.TryGetSingleton<CameraComponent>(ref state, out var camera))
                return;
            if(!SystemAPI.TryGetSingleton<CameraViewport>(ref state, out var viewport))
                return;
            if(!SystemAPI.TryGetSingleton<TileMap>(ref state, out var tileMap))
                return;
            
            int2 tilePostion = MouseUtils.GetMouseCoordinates(camera.Camera, viewport.Width, viewport.Height);
            var mousePos = camera.Camera.ScreenToWorld(Input.MousePosition, viewport.Width, viewport.Height);

            if (tileMap.World.TryGetTile(tilePostion.X, tilePostion.Y, out var tile))
            {
                uint occupantId = tile.OccupantId;

                if (occupantId != 0 && state.World.TryGet<PlacedBlock>(new EntityId(occupantId), out var smelter))
                {
                    var hoverEntity = EntityId.None;
                    if (state.World.TryGetEntity(occupantId, out var entity))
                    {
                        hoverEntity = entity;
                    }

                    pmouseData.ValueRW.HoverEntity = hoverEntity;
                    pmouseData.ValueRW.MouseInWorldPos = mousePos;
                    pmouseData.ValueRW.TilePos = tilePostion;
                }
            }

            if (Input.WasKeyPressed(GlfwKey.Tab))
            {
                byte tempState = pstate.ValueRW.Value;
                tempState++;
                if (tempState > (byte)PlayerStates.Removing)
                    tempState = 0;
                pstate.ValueRW.Value = tempState;
            }

            
        }
    }
}