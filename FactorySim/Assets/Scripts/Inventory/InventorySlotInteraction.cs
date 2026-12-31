using Brutal.GlfwApi;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using FactoryEngine;

namespace FactorySim;

public static class InventorySlotInteraction
{
    private const float DragDelay = 0.15f;
    private const float DragThreshold = 5f;

    public static void HandleSlot(
        int slotIndex,
        in Inventory inventory,
        ref InventoryInteraction interaction,
        ref PlayerState pstate,
        DefinitionSystem definitions)
    {
        if (!InventoryOperations.IsValidSlot(
                inventory,
                slotIndex))
        {
            return;
        }

        if (!IsSlotHovered(interaction.IsDragging))
            return;

        ref ItemStack stack = ref inventory.Slots[slotIndex];

        bool leftPressed =
            Input.WasMouseButtonPressed(GlfwMouseButton.Left);

        bool rightPressed =
            Input.WasMouseButtonPressed(GlfwMouseButton.Right);

        // Start a potential drag.
        if (!interaction.IsDragging &&
            !interaction.IsDragPending &&
            (leftPressed || rightPressed))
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

            interaction.DragAmount = rightPressed
                ? InventoryOperations.GetSplitAmount(stack.Amount)
                : stack.Amount;

            interaction.DragStartPosition = ImGui.GetMousePos();

            interaction.DragTimer = 0f;

            interaction.IsDragPending = true;
            interaction.IsDragging = false;
        }

        if (!interaction.IsDragging &&
            !interaction.IsDragPending)
        {
            return;
        }

        bool released = interaction.IsSplitting
            ? Input.WasMouseButtonReleased(GlfwMouseButton.Right)
            : Input.WasMouseButtonReleased(GlfwMouseButton.Left);

        if (!released)
            return;

        int sourceIndex = interaction.DragSourceSlot;

        if (!InventoryOperations.IsValidSlot(
                inventory,
                sourceIndex))
        {
            interaction.CancelDrag();
            return;
        }

        ref ItemStack source =
            ref inventory.Slots[sourceIndex];

        if (source.IsEmpty ||
            source.ItemId != interaction.DragItemId ||
            source.Amount < interaction.DragAmount)
        {
            interaction.CancelDrag();
            return;
        }

        // Mouse released before drag threshold was reached.
        // Treat this as a normal click.
        if (interaction.IsDragPending)
        {
            if (sourceIndex == slotIndex &&
                !interaction.IsSplitting)
            {
                SelectSlot(
                    slotIndex,
                    inventory,
                    ref interaction,
                    ref pstate,
                    definitions);
            }

            interaction.CancelDrag();

            return;
        }

        // Dropped back onto the original slot.
        if (sourceIndex == slotIndex)
        {
            interaction.CancelDrag();
            return;
        }

        ItemDefinition definition =
            definitions.Item(source.ItemId);

        bool moved = InventoryOperations.TryMove(
            inventory,
            sourceIndex,
            slotIndex,
            interaction.DragAmount,
            definition.MaxStack);

        if (moved)
        {
            interaction.ClearSelection();

            pstate.Value = (byte)PlayerStates.None;
        }

        interaction.CancelDrag();
    }

    private static void SelectSlot(
        int slotIndex,
        in Inventory inventory,
        ref InventoryInteraction interaction,
        ref PlayerState pstate,
        DefinitionSystem definitions)
    {
        ref ItemStack stack =
            ref inventory.Slots[slotIndex];

        if (stack.IsEmpty)
        {
            interaction.ClearSelection();

            pstate.Value = (byte)PlayerStates.None;

            return;
        }

        ItemDefinition definition =
            definitions.Item(stack.ItemId);

        interaction.SelectedSlot = slotIndex;

        pstate.Value = !definition.PrefabEntity.IsNone
            ? (byte)PlayerStates.Building
            : (byte)PlayerStates.None;
    }

    public static void EndFrame(
        ref InventoryInteraction interaction)
    {
        if (!interaction.IsDragging &&
            !interaction.IsDragPending)
        {
            return;
        }

        bool released = interaction.IsSplitting
            ? Input.WasMouseButtonReleased(GlfwMouseButton.Right)
            : Input.WasMouseButtonReleased(GlfwMouseButton.Left);

        if (released)
            interaction.CancelDrag();
    }

    public static bool IsSlotHovered(bool dragging = false)
    {
        float2 mouse = ImGui.GetMousePos();

        float2 min = ImGui.GetItemRectMin();
        float2 max = ImGui.GetItemRectMax();

        if (dragging)
        {
            float2 padding = ImGui.GetStyle().ItemSpacing * 0.5f;

            min -= padding;
            max += padding;
        }

        return ImGui.IsWindowHovered(
                   ImGuiHoveredFlags.AllowWhenBlockedByActiveItem) &&
               mouse.X >= min.X &&
               mouse.X < max.X &&
               mouse.Y >= min.Y &&
               mouse.Y < max.Y;
    }

    public static void UpdateDrag(
        ref InventoryInteraction interaction,
        float deltaTime)
    {
        if (!interaction.IsDragPending ||
            interaction.IsDragging)
        {
            return;
        }

        interaction.DragTimer += deltaTime;

        float2 mousePosition = ImGui.GetMousePos();

        float2 difference =
            mousePosition - interaction.DragStartPosition;

        float distanceSquared =
            difference.X * difference.X +
            difference.Y * difference.Y;

        bool movedEnough =
            distanceSquared >= DragThreshold * DragThreshold;

        bool heldEnough =
            interaction.DragTimer >= DragDelay;

        if (movedEnough || heldEnough)
        {
            interaction.IsDragging = true;
            interaction.IsDragPending = false;
        }
    }
}