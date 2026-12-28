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

    private const float PickupDuraction = 0.1f;

    private float _pickupTimer;
    private float2 _pickupStartPos;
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
            ref Inventory inventory = ref pinventory.ValueRW;

            ref InventoryInteraction inventoryInteraction =
                ref interaction.ValueRW;

            ref PlayerState playerState = ref pstate.ValueRW;

            HandleInput(
                ref inventoryInteraction,
                ref playerState);

            ValidateSelection(
                inventory,
                ref inventoryInteraction,
                ref playerState);

            if (!inventoryInteraction.IsOpen)
                break;
            
            InventorySlotInteraction.UpdateDrag(ref inventoryInteraction, state.DeltaTime);

            DrawInventory(
                inventory,
                ref inventoryInteraction,
                ref playerState);

            if (!inventoryInteraction.IsOpen)
            {
                inventoryInteraction.CancelDrag();
                break;
            }

            InventorySlotInteraction.EndFrame(
                ref inventoryInteraction);

            if (inventoryInteraction.IsDragging)
            {
                DrawDraggedItem(inventoryInteraction);
            }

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

        var draw = ImGui.GetWindowDrawList();

        bool hovered =
            InventorySlotInteraction.IsSlotHovered();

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
        bool ghost = dragSource;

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
        in InventoryInteraction interaction)
    {
        if (interaction.DragItemId == 0 ||
            interaction.DragAmount <= 0)
        {
            return;
        }

        ItemDefinition item =
            _definitions.Item(interaction.DragItemId);

        ImGui.BeginTooltip();

        try
        {
            if (_graphics.TryGetItemIcon(
                    interaction.DragItemId,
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

                    float2 size =
                        new float2(width, height) * scale;

                    ImGui.Image(
                        texture,
                        size,
                        region.UVMin,
                        region.UVMax);
                }
            }
            else
            {
                ImGui.Text(item.Name);
            }

            ImGui.Text($"x{interaction.DragAmount}");
        }
        finally
        {
            ImGui.EndTooltip();
        }
    }
}