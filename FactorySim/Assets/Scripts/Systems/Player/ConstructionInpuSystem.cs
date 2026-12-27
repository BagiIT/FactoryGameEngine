using Brutal.GlfwApi;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using FactoryEngine;
using FactoryEngine.Components;

namespace FactorySim;

[UpdateAfter(typeof(CameraSystem))]
[UpdateBefore(typeof(ConstructionSystem))]
public partial struct ConstructionInpuSystem : ISystem
{
    private BlockId _selectedBlock;

    public void OnCreate(ref SystemState state)
    {
        _selectedBlock = BlockId.None;
    }

    public void OnUpdate(ref SystemState state)
    {
        if(!SystemAPI.TryGetSingleton<PlayerState>(ref state, out PlayerState pstate))
            return;
        
        if (Input.WasKeyPressed(GlfwKey.F1))
            _selectedBlock = BlockId.Smelter;
        else if (Input.WasKeyPressed(GlfwKey.F2))
            _selectedBlock = BlockId.Crafter;
        
        bool mouseAvailable =
            !ImGui.GetIO().WantCaptureMouse;

        bool place =
            mouseAvailable &&
            pstate.Value == (byte)PlayerStates.Building &&
            Input.IsMouseButtonHeld(GlfwMouseButton.Left);

        bool remove =
            mouseAvailable &&
            pstate.Value == (byte)PlayerStates.Removing &&
            Input.WasMouseButtonPressed(GlfwMouseButton.Left);

        bool fillChunk = Input.WasKeyPressed(GlfwKey.F6);
        bool fillWorld = Input.WasKeyPressed(GlfwKey.F7);

        if (!place && !remove && !fillChunk && !fillWorld)
            return;
        
        if(_selectedBlock == BlockId.None)
            return;
        
        if(!SystemAPI.TryGetSingleton<BuildRequests>(ref state, out var requests))
           return;

        var pending = requests.Pending;
        
        if (place || remove)
        {
            foreach (var (camera, viewport) in
                     SystemAPI.Query<RefRO<CameraComponent>, RefRO<CameraViewport>>(ref state))
            {
                int width = viewport.ValueRO.Width;
                int height = viewport.ValueRO.Height;

                if (width <= 0 || height <= 0)
                    continue;

                int2 tile = MouseUtils.GetMouseCoordinates(camera.ValueRO.Camera, width, height);

                if (place)
                {
                    pending.Enqueue(new BuildRequest(
                        ConstructionAction.Place,
                        tile.X,
                        tile.Y,
                        _selectedBlock));
                }
                else
                {
                    pending.Enqueue(new BuildRequest(
                        ConstructionAction.Remove, tile.X, tile.Y));
                }

                break;
            }
        }
        if (fillWorld)
            pending.Enqueue(new BuildRequest(ConstructionAction.FillWorld, block: _selectedBlock));

        if (fillChunk)
            pending.Enqueue(new BuildRequest(ConstructionAction.FillChunk, block: _selectedBlock));
    }
}