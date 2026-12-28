using Brutal.GlfwApi;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using FactoryEngine;
using FactoryEngine.Components;

namespace FactorySim;


[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(CameraSystem))]
[UpdateAfter(typeof(PlayerSystem))]
[UpdateBefore(typeof(ConstructionSystem))]
public partial struct ConstructionInpuSystem : ISystem
{
    private bool _placing;

    public void OnCreate(ref SystemState state)
    {
        _placing = false;
    }

    public void OnUpdate(ref SystemState state)
    {
        if (!SystemAPI.TryGetSingleton<BuildRequests>(ref state, out var requests) || requests.Pending == null)
        {
            return;
        }
        
        bool mouseAvailable = !ImGui.GetIO().WantCaptureMouse;
        
        bool keyboardAvailable = !ImGui.GetIO().WantCaptureKeyboard;

        bool fillChunk = keyboardAvailable && Input.WasKeyPressed(GlfwKey.F6);

        bool fillWorld = keyboardAvailable && Input.WasKeyPressed(GlfwKey.F7);

        bool leftPressed = Input.WasMouseButtonPressed(
            GlfwMouseButton.Left);

        bool leftHeld = Input.IsMouseButtonHeld(GlfwMouseButton.Left);

        bool rightPressed = Input.WasMouseButtonPressed(GlfwMouseButton.Right);

        if (!leftHeld || !mouseAvailable || rightPressed || Input.WasKeyPressed(GlfwKey.Escape))
            _placing = false;

        foreach (var (inventory, interaction, pstate) in SystemAPI.Query<RefRO<Inventory>, RefRO<InventoryInteraction>, RefRO<PlayerState>>(ref state))
        {
            if (interaction.ValueRO.IsDragging)
            {
                _placing = false;
                return;
            }

            bool building = pstate.ValueRO.Value == (byte)PlayerStates.Building;
            bool removing = pstate.ValueRO.Value == (byte)PlayerStates.Removing;
            if(!building)
                _placing = false;

            if (removing && mouseAvailable && leftPressed)
            {
                if (TryGetMouseTile(ref state, out int2 tile))
                {
                    requests.Pending.Enqueue(new BuildRequest(ConstructionAction.Remove, tile.X,tile.Y));
                }
                return;
            }
            
            if(!building && !fillChunk && !fillWorld)
                return;

            int selectedSlot = interaction.ValueRO.SelectedSlot;
            if (!InventoryOperations.IsValidSlot(inventory.ValueRO, selectedSlot))
            {
                _placing = false;
                return;
            }

            ref readonly var stack = ref inventory.ValueRO.Slots[selectedSlot];
            if (stack.IsEmpty)
            {
                _placing = false;
                return;
            }

            uint itemId = stack.ItemId;
            if (fillChunk)
            {
                requests.Pending.Enqueue(new BuildRequest(ConstructionAction.FillChunk, itemId: itemId));
            }

            if (fillWorld)
            {
                requests.Pending.Enqueue(new BuildRequest(ConstructionAction.FillWorld, itemId: itemId));
            }
            
            if(!building || !mouseAvailable || rightPressed || Input.WasKeyPressed(GlfwKey.Escape))
                return;

            if (leftPressed)
            {
                _placing = true;
            }

            if (!_placing || !leftHeld)
            {
                return;
            }

            if (!TryGetMouseTile(ref state, out int2 position))
            {
                return;
            }
            
            requests.Pending.Enqueue(new BuildRequest(ConstructionAction.Place, position.X, position.Y,itemId,selectedSlot));
            break;

        
        }
    }

    private static bool TryGetMouseTile(ref SystemState state, out int2 tile)
    {
        foreach (var (camera, viewport, _) in
                 SystemAPI.Query<RefRO<CameraComponent>, RefRO<CameraViewport>, RefRO<PlayerCameraTag>>(ref state))
        {
            int width = viewport.ValueRO.Width;
            int height = viewport.ValueRO.Height;

            tile = MouseUtils.GetMouseCoordinates(camera.ValueRO.Camera, width, height);

            return true;
        }

        tile = default;
        return false;
    }
}