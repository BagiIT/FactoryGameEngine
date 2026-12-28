using Brutal.GlfwApi;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using FactoryEngine;

namespace FactorySim;

public static class InventorySlotInteraction
{
    private const float DragDelay = 0.15f;
    private const float DragThreshold = 5f;
    
    
    public static void HandleSlot(int slotIndex, in Inventory inventory, ref InventoryInteraction interaction,
        ref PlayerState pstate, DefinitionSystem definitions)
    {
        if (!InventoryOperations.IsValidSlot(inventory, slotIndex))
            return;

        if (!IsSlotHovered())
            return;

        ref ItemStack stack = ref inventory.Slots[slotIndex];

        bool leftPressed = Input.WasMouseButtonPressed(GlfwMouseButton.Left);
        bool rightPressed = Input.WasMouseButtonPressed(GlfwMouseButton.Right);
        if (!interaction.IsDragging && (leftPressed || rightPressed))
        {
            if (stack.IsEmpty)
            {
                interaction.ClearSelection();
                pstate.Value = (byte)PlayerStates.None;
                return;
            }

            interaction.DragSourceSlot = slotIndex;
            interaction.DragItemId = stack.ItemId;
            interaction.IsSplitting = rightPressed;
            interaction.DragAmount = rightPressed ? InventoryOperations.GetSplitAmount(stack.Amount) : stack.Amount;
            interaction.IsDragging = true;
        }

        if (!interaction.IsDragging)
        {
            return;
        }

        bool released = interaction.IsSplitting
            ? Input.WasMouseButtonReleased(GlfwMouseButton.Right)
            : Input.WasMouseButtonReleased(GlfwMouseButton.Left);
        if (!released)
            return;

        int sourceIndex = interaction.DragSourceSlot;

        if (!InventoryOperations.IsValidSlot(inventory,sourceIndex))
        {
            interaction.CancelDrag();
            return;
        }

        ref ItemStack source = ref inventory.Slots[sourceIndex];

        if (source.IsEmpty)
        {
            interaction.CancelDrag();
            return;
        }

        if (source.ItemId != interaction.DragItemId)
        {
            interaction.CancelDrag();
            return;
        }

        if (source.Amount < interaction.DragAmount)
        {
            interaction.CancelDrag();
            return;
        }

        if (sourceIndex == slotIndex)
        {
            if (!interaction.IsSplitting)
            {
                SelectSlot(slotIndex, inventory, ref interaction, ref pstate, definitions);
            }

            interaction.CancelDrag();
            return;
        }

        ItemDefinition definition = definitions.Item(source.ItemId);

        bool moved = InventoryOperations.TryMove(inventory, sourceIndex, slotIndex, interaction.DragAmount, definition.MaxStack);

        if (moved)
        {
            interaction.ClearSelection();
            pstate.Value = (byte)PlayerStates.None;
        }

        interaction.CancelDrag();
    }

    private static void SelectSlot(int slotIndex, in Inventory inventory, ref InventoryInteraction interaction,
        ref PlayerState pstate, DefinitionSystem definitions)
    {
        ref var stack = ref inventory.Slots[slotIndex];
        if (stack.IsEmpty)
        {
            interaction.CancelDrag();
            pstate.Value = (byte)PlayerStates.None;
            return;
        }
        
        var definition = definitions.Item(stack.ItemId);
        interaction.SelectedSlot = slotIndex;
        if (!definition.PrefabEntity.IsNone)
        {
            pstate.Value = (byte)PlayerStates.Building;
        }
        else
        {
            pstate.Value = (byte)PlayerStates.None;
        }
    }

    public static void EndFrame(ref InventoryInteraction interaction)
    {
        if (!interaction.IsDragging && !interaction.IsDragPending)
        {
            return;
        }
        
        bool released = interaction.IsSplitting ? Input.WasMouseButtonReleased(GlfwMouseButton.Right) : Input.WasMouseButtonReleased(GlfwMouseButton.Left);

        if (released)
        {
            interaction.CancelDrag();
        }
    }
    
    public static bool IsSlotHovered()
    {
        var mouse = ImGui.GetMousePos();

        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();

        return ImGui.IsWindowHovered(
                   ImGuiHoveredFlags.AllowWhenBlockedByActiveItem) &&
               mouse.X >= min.X &&
               mouse.X < max.X &&
               mouse.Y >= min.Y &&
               mouse.Y < max.Y;
    }
    
    public static void UpdateDrag(ref InventoryInteraction interaction, float deltaTime)
    {
        if (!interaction.IsDragPending || interaction.IsDragging)
        {
            return;
        }

        interaction.DragTimer += deltaTime;

        float2 mousePosition = ImGui.GetMousePos();

        float2 difference = mousePosition - interaction.DragStartPosition;

        float distanceSquared = difference.X * difference.X + difference.Y * difference.Y;

        bool movedEnough = distanceSquared >= DragThreshold * DragThreshold;

        bool heldEnough = interaction.DragTimer >= DragDelay;

        if (movedEnough || heldEnough)
        {
            interaction.IsDragging = true;
            interaction.IsDragPending = false;
        }
    }
}