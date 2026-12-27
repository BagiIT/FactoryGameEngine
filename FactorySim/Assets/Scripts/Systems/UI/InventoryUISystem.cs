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

    private static readonly float2 SlotSize = new float2(72f,72f);

    private bool _visible;
    private DefinitionSystem _definitions = null!;
    private GraphicsSystem _graphics = null!;

    public override void OnCreate(ref SystemState state)
    {
        _definitions = state.GetSystem<SimulationSystemGroup, DefinitionSystem>();
        _graphics = state.GetSystem<PresentationSystemGroup, GraphicsSystem>();
    }

    public override void OnUpdate(ref SystemState state)
    {
        if (Input.WasKeyPressed(GlfwKey.E) && !ImGui.GetIO().WantCaptureKeyboard)
        {
            _visible = !_visible;
        }
        
        
        if(!_visible)
            return;

        foreach (var (tag, pinventory) in SystemAPI.Query<RefRO<PlayerTag>, RefRO<Inventory>>(ref state))
        {
            DrawInventory(pinventory.ValueRO);
            break;
        }
    }

    private void DrawInventory(in Inventory inventory)
    {
        ImGui.SetNextWindowSize(
            new float2(680f, 480f),
            ImGuiCond.FirstUseEver);

        bool expanded = ImGui.Begin(
            "Player Inventory"u8,
            ref _visible);

        try
        {
            if (!expanded || inventory.Slots == null)
                return;

            int used = InventoryUtils.GetUsedSlots(
                inventory);

            ImGui.Text(
                $"Slots: {used} / {inventory.Capacity}");

            ImGui.Separator();

            for (int i = 0; i < inventory.Slots.Length; i++)
            {
                if (i % Columns != 0)
                    ImGui.SameLine();

                ImGui.PushID(i);

                DrawSlot(inventory.Slots[i]);

                ImGui.PopID();
            }
        }
        finally
        {
            ImGui.End();
        }
    }

    private void DrawSlot(in ItemStack slot)
    {
        if (slot.IsEmpty)
        {
            ImGui.Button(
                "##empty"u8,
                SlotSize);

            return;
        }

        ItemDefinition item =
            _definitions.Item(slot.ItemId);

        if (_graphics.TryGetItemIcon(
                slot.ItemId, out var region))
        {
            // Draw the slot background.
            ImGui.Button(
                "##slot"u8,
                SlotSize);

            float2 min = ImGui.GetItemRectMin();
            float2 max = ImGui.GetItemRectMax();

            var draw = ImGui.GetWindowDrawList();

            // Convert the OpenGL texture handle
            // into a Brutal ImGui texture reference.
            var texture = new ImTextureRef
            {
                _TexID = new ImTextureID(
                    (nint)region.Texture.Handle)
            };

            // Calculate the original image dimensions
            // from its atlas UV coordinates.
            float width =
                (region.UVMax.X - region.UVMin.X) *
                region.Texture.Width;

            float height =
                (region.UVMax.Y - region.UVMin.Y) *
                region.Texture.Height;

            // Fit the icon inside a 50x50 area.
            float scale = 50f / MathF.Max(
                width,
                height);

            float2 half =
                new float2(width, height) *
                (scale * 0.5f);

            float2 center =
                (min + max) * 0.5f -
                new float2(0f, 4f);

            // Draw only the relevant atlas region.
            draw.AddImage(
                texture,
                center - half,
                center + half,
                region.UVMin,
                region.UVMax);

            // Draw stack quantity.
            string count = slot.Amount.ToString();

            float2 textSize = ImGui.CalcTextSize(count);

            float2 textPosition =
                max - textSize - new float2(5f, 3f);

            // Text shadow.
            draw.AddText(
                textPosition + float2.One,
                ImGui.GetColorU32(
                    new float4(0f, 0f, 0f, 1f)),
                count);

            // Text foreground.
            draw.AddText(
                textPosition,
                ImGui.GetColorU32(float4.One),
                count);
        }
        else
        {
            // Fallback when no icon is available.
            ImGui.Button(
                $"{item.Name}\n{slot.Amount}",
                SlotSize);
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip(
                $"{item.Name}\n" +
                $"Item ID: {item.ItemId}\n" +
                $"Amount: {slot.Amount}/{item.MaxStack}\n" +
                $"Placeable: {!item.PrefabEntity.IsNone}");
        }
    }
}