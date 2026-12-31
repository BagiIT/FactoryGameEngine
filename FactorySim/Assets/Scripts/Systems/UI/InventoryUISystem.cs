using Brutal.GlfwApi;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using FactoryEngine;

namespace FactorySim;

[UpdateInGroup(typeof(PresentationSystemGroup))]
[UpdateAfter(typeof(GraphicsSystem))]
public sealed class InventoryUISystem : SystemBase
{
    private const int Columns = 8;

    private const float IconSize = 50f;
    private const float GhostOpacity = 0.35f;
    private const float GhostBrightness = 0.65f;

    private const float PickupDuration  = 0.1f;
    private const float PickupScale = 0.15f;


    private float _pickupTimer;
    private float2 _pickupStartPosition;
    private bool _wasDragging;


    private static readonly float2 SlotSize =
        new float2(72f, 72f);

    private DefinitionSystem _definitions = null!;
    private GraphicsSystem _graphics = null!;

    public override void OnCreate(ref SystemState state)
    {
        _definitions = state.GetSystem<
            SimulationSystemGroup,
            DefinitionSystem>();

        _graphics = state.GetSystem<
            PresentationSystemGroup,
            GraphicsSystem>();
    }

    public override void OnUpdate(ref SystemState state)
    {
        foreach (var (pinventory, interaction, pstate) in
                 SystemAPI.Query<
                     RefRW<Inventory>,
                     RefRW<InventoryInteraction>,
                     RefRW<PlayerState>>(ref state))
        {
            ref Inventory inventory =
                ref pinventory.ValueRW;

            ref InventoryInteraction inventoryInteraction =
                ref interaction.ValueRW;

            ref PlayerState playerState =
                ref pstate.ValueRW;

            HandleInput(
                ref inventoryInteraction,
                ref playerState);

            ValidateSelection(
                inventory,
                ref inventoryInteraction,
                ref playerState);

            if (!inventoryInteraction.IsOpen)
            {
                inventoryInteraction.CancelDrag();

                _wasDragging = false;
                _pickupTimer = 0f;

                break;
            }

            InventorySlotInteraction.UpdateDrag(
                ref inventoryInteraction,
                state.DeltaTime);

            DrawInventory(
                inventory,
                ref inventoryInteraction,
                ref playerState);

            if (!inventoryInteraction.IsOpen)
            {
                inventoryInteraction.CancelDrag();

                _wasDragging = false;

                break;
            }

            InventorySlotInteraction.EndFrame(
                ref inventoryInteraction);

            if (inventoryInteraction.IsDragging)
            {
                DrawDraggedItem(
                    inventoryInteraction,
                    state.DeltaTime);
            }

            _wasDragging =
                inventoryInteraction.IsDragging;

            break;
        }
    }

    private static void HandleInput(
        ref InventoryInteraction interaction,
        ref PlayerState playerState)
    {
        if (Input.WasKeyPressed(GlfwKey.E) &&
            !ImGui.GetIO().WantCaptureKeyboard)
        {
            interaction.IsOpen = !interaction.IsOpen;

            if (!interaction.IsOpen)
                interaction.CancelDrag();
        }

        if (Input.WasKeyPressed(GlfwKey.Escape))
        {
            if (interaction.IsDragging || interaction.IsDragPending)
            {
                interaction.CancelDrag();
                return;
            }

            if (interaction.SelectedSlot >= 0)
            {
                interaction.ClearSelection();

                playerState.Value =
                    (byte)PlayerStates.None;

                return;
            }

            interaction.IsOpen = false;
        }

        if (Input.WasMouseButtonPressed(
                GlfwMouseButton.Right) &&
            !ImGui.GetIO().WantCaptureMouse &&
            !interaction.IsDragging)
        {
            interaction.ClearSelection();

            if (playerState.Value ==
                (byte)PlayerStates.Building)
            {
                playerState.Value =
                    (byte)PlayerStates.None;
            }
        }
    }

    private static void ValidateSelection(
        in Inventory inventory,
        ref InventoryInteraction interaction,
        ref PlayerState playerState)
    {
        if (interaction.SelectedSlot < 0)
            return;

        if (!InventoryOperations.IsValidSlot(
                inventory,
                interaction.SelectedSlot) ||
            inventory.Slots[interaction.SelectedSlot].IsEmpty)
        {
            interaction.ClearSelection();

            if (playerState.Value ==
                (byte)PlayerStates.Building)
            {
                playerState.Value =
                    (byte)PlayerStates.None;
            }
        }
    }

    private void DrawInventory(
        in Inventory inventory,
        ref InventoryInteraction interaction,
        ref PlayerState playerState)
    {
        ImGui.SetNextWindowSize(
            new float2(680f, 480f),
            ImGuiCond.FirstUseEver);

        bool expanded = ImGui.Begin(
            "Player Inventory"u8,
            ref interaction.IsOpen);

        try
        {
            if (!expanded ||
                !interaction.IsOpen ||
                inventory.Slots == null)
            {
                interaction.CancelDrag();
                return;
            }

            int used = InventoryUtils.GetUsedSlots(
                inventory);

            ImGui.Text(
                $"Slots: {used} / {inventory.Capacity}");

            if (interaction.SelectedSlot >= 0)
            {
                ref readonly ItemStack selected =
                    ref inventory.Slots[interaction.SelectedSlot];

                ItemDefinition item =
                    _definitions.Item(selected.ItemId);

                ImGui.SameLine();

                ImGui.Text(
                    $"Selected: {item.Name} x{selected.Amount}");
            }

            ImGui.Separator();

            for (int i = 0; i < inventory.Slots.Length; i++)
            {
                if (i % Columns != 0)
                    ImGui.SameLine();

                ImGui.PushID(i);

                try
                {
                    bool selected =
                        interaction.SelectedSlot == i;

                    bool dragSource =
                        interaction.IsDragging &&
                        interaction.DragSourceSlot == i;

                    DrawSlot(
                        inventory.Slots[i],
                        selected,
                        dragSource,
                        interaction);

                    InventorySlotInteraction.HandleSlot(
                        i,
                        inventory,
                        ref interaction,
                        ref playerState,
                        _definitions);
                }
                finally
                {
                    ImGui.PopID();
                }
            }
        }
        finally
        {
            ImGui.End();
        }
    }

    private void DrawSlot(
        in ItemStack slot,
        bool selected,
        bool dragSource,
        in InventoryInteraction interaction)
    {
        int displayedAmount = slot.Amount;

        if (dragSource)
        {
            displayedAmount = Math.Max(
                0,
                slot.Amount - interaction.DragAmount);
        }

        ImGui.Button(
            "##slot"u8,
            SlotSize);

        float2 min = ImGui.GetItemRectMin();
        float2 max = ImGui.GetItemRectMax();

        // Capture the original icon position when dragging begins.
        if (dragSource && !_wasDragging)
        {
            _pickupStartPosition =
                (min + max) * 0.5f -
                new float2(0f, 4f);

            _pickupTimer = 0f;
        }

        var draw = ImGui.GetWindowDrawList();

        bool hovered =
            InventorySlotInteraction.IsSlotHovered(interaction.IsDragging);

        // Potential drop destination.
        if (hovered &&
            interaction.IsDragging &&
            !dragSource)
        {
            draw.AddRectFilled(
                min,
                max,
                ImGui.GetColorU32(
                    new float4(0.2f, 0.8f, 0.3f, 0.35f)));

            draw.AddRect(
                min,
                max,
                ImGui.GetColorU32(
                    new float4(0.2f, 1f, 0.3f, 1f)));
        }

        // Selected slot.
        if (selected)
        {
            draw.AddRect(
                min,
                max,
                ImGui.GetColorU32(
                    new float4(1f, 0.8f, 0.1f, 1f)));
        }

        // Drag source.
        if (dragSource)
        {
            draw.AddRect(
                min,
                max,
                ImGui.GetColorU32(
                    new float4(0.4f, 0.7f, 1f, 1f)));
        }

        if (slot.IsEmpty)
            return;

        ItemDefinition item =
            _definitions.Item(slot.ItemId);

        // Ghost when the entire stack is being dragged.
        bool ghost = dragSource && displayedAmount == 0;

        float4 tint = ghost
            ? new float4(
                GhostBrightness,
                GhostBrightness,
                GhostBrightness,
                GhostOpacity)
            : float4.One;

        if (_graphics.TryGetItemIcon(
                slot.ItemId,
                out var region))
        {
            var texture = new ImTextureRef
            {
                _TexID = new ImTextureID(
                    (nint)region.Texture.Handle)
            };

            float width =
                (region.UVMax.X - region.UVMin.X) *
                region.Texture.Width;

            float height =
                (region.UVMax.Y - region.UVMin.Y) *
                region.Texture.Height;

            float largestDimension =
                MathF.Max(width, height);

            if (largestDimension > 0f)
            {
                float scale =
                    IconSize / largestDimension;

                float2 half =
                    new float2(width, height) *
                    (scale * 0.5f);

                float2 center =
                    (min + max) * 0.5f -
                    new float2(0f, 4f);

                draw.AddImage(
                    texture,
                    center - half,
                    center + half,
                    region.UVMin,
                    region.UVMax,
                    ImGui.GetColorU32(tint));
            }
        }
        else
        {
            draw.AddText(
                min + new float2(4f, 4f),
                ImGui.GetColorU32(tint),
                item.Name);
        }

        // Hide the quantity when dragging the entire stack.
        if (displayedAmount > 0)
        {
            DrawStackAmount(displayedAmount, max);
        }

        if (hovered &&
            !interaction.IsDragging &&
            !interaction.IsDragPending)
        {
            ImGui.SetTooltip(
                $"{item.Name}\n" +
                $"Item ID: {item.ItemId}\n" +
                $"Amount: {slot.Amount}/{item.MaxStack}\n" +
                $"Placeable: {!item.PrefabEntity.IsNone}");
        }
    }

    private static void DrawStackAmount(
        int amount,
        float2 max)
    {
        var draw = ImGui.GetWindowDrawList();

        string count = amount.ToString();

        float2 textSize =
            ImGui.CalcTextSize(count);

        float2 textPosition =
            max - textSize - new float2(5f, 3f);

        draw.AddText(
            textPosition + float2.One,
            ImGui.GetColorU32(
                new float4(0f, 0f, 0f, 1f)),
            count);

        draw.AddText(
            textPosition,
            ImGui.GetColorU32(float4.One),
            count);
    }

    private void DrawDraggedItem(
        in InventoryInteraction interaction,
        float deltaTime)
    {
        if (interaction.DragItemId == 0 ||
            interaction.DragAmount <= 0)
        {
            return;
        }

        float2 mousePosition = ImGui.GetMousePos();

        float2 position = mousePosition;

        float scale = 1f;

        // Only animate during pickup.
        if (_pickupTimer < PickupDuration)
        {
            _pickupTimer += deltaTime;

            float t = Math.Clamp(
                _pickupTimer / PickupDuration,
                0f,
                1f);

            // EaseOutCubic
            float inverse = 1f - t;

            float eased =
                1f - inverse * inverse * inverse;

            // Move from the inventory slot to the mouse.
            position =
                _pickupStartPosition +
                (mousePosition - _pickupStartPosition) * eased;

            // Small lifting effect.
            scale =
                1f + PickupScale *
                MathF.Sin(t * MathF.PI);
        }

        DrawFloatingIcon(
            interaction.DragItemId,
            interaction.DragAmount,
            position,
            scale);
    }

    private void DrawFloatingIcon(
        uint itemId,
        int amount,
        float2 position,
        float scale)
    {
        var draw = ImGui.GetForegroundDrawList();

        float2 half =
            new float2(IconSize, IconSize) *
            (0.5f * scale);

        if (_graphics.TryGetItemIcon(
                itemId,
                out var region))
        {
            var texture = new ImTextureRef
            {
                _TexID = new ImTextureID(
                    (nint)region.Texture.Handle)
            };

            float width =
                (region.UVMax.X - region.UVMin.X) *
                region.Texture.Width;

            float height =
                (region.UVMax.Y - region.UVMin.Y) *
                region.Texture.Height;

            float largestDimension =
                MathF.Max(width, height);

            if (largestDimension <= 0f)
                return;

            float imageScale =
                IconSize / largestDimension * scale;

            half = new float2(width, height) *
                   (imageScale * 0.5f);

            // Shadow
            float2 shadowOffset =
                new float2(3f, 4f);

            draw.AddImage(
                texture,
                position - half + shadowOffset,
                position + half + shadowOffset,
                region.UVMin,
                region.UVMax,
                ImGui.GetColorU32(
                    new float4(0f, 0f, 0f, 0.45f)));

            // Item icon
            draw.AddImage(
                texture,
                position - half,
                position + half,
                region.UVMin,
                region.UVMax,
                ImGui.GetColorU32(float4.One));
        }
        else
        {
            ItemDefinition item =
                _definitions.Item(itemId);

            float2 nameSize =
                ImGui.CalcTextSize(item.Name);

            draw.AddText(
                position - nameSize * 0.5f,
                ImGui.GetColorU32(float4.One),
                item.Name);
        }

        string count = amount.ToString();

        float2 textSize =
            ImGui.CalcTextSize(count);

        float2 textPosition =
            position + half -
            textSize +
            new float2(3f, 3f);

        // Text shadow
        draw.AddText(
            textPosition + float2.One,
            ImGui.GetColorU32(
                new float4(0f, 0f, 0f, 1f)),
            count);

        // Quantity
        draw.AddText(
            textPosition,
            ImGui.GetColorU32(float4.One),
            count);
    }

}