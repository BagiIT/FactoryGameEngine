using System.Reflection;
using Brutal.GlfwApi;
using Brutal.ImGuiApi;
using FactoryEngine;

namespace FactorySim;

[UpdateInGroup(typeof(PresentationSystemGroup))]
internal sealed class SelectedEntitySystem : ISystem
{
    private EntityId _selected;
    private readonly List<string> _lines = new List<string>();

    public void OnCreate(ref SystemState state)
    {
    }

    public void OnUpdate(ref SystemState state)
    {
        if(!SystemAPI.TryGetSingleton<PlayerState>(ref state, out var playerState) || playerState.Value != (byte)PlayerStates.None)
            return;
        
        
        
        if (Input.WasMouseButtonPressed(GlfwMouseButton.Right))
        {
            ClearSelection();
            return;
        }

        if (Input.WasMouseButtonPressed(GlfwMouseButton.Left) && !ImGui.GetIO().WantCaptureMouse)
        {
            SelectHoveredEntity(ref state);
        }
        if(_selected.IsNone)
            return;

        if (!state.World.ContainsEntity(_selected))
        {
            ClearSelection();
            return;
        }

        if (ImGui.Begin("Selected Entity"u8))
        {
            ImGui.Text($"Entity {_selected.Value}");
            ImGui.Separator();

            foreach (string line in _lines)
            {
                ImGui.Text($"{line}");
            }
        }
        ImGui.End();
    }

    public void OnDestroy(ref SystemState state)
    {
        ClearSelection();
    }

    private void SelectHoveredEntity(ref SystemState state)
    {
        ClearSelection();

        EntityId hovered = default;
        foreach (var mouse in SystemAPI.Query<RefRO<PlayerMouseData>>(ref state))
        {
            hovered = mouse.ValueRO.HoverEntity;
            break;
        }

        if (hovered.IsNone || !state.World.TryGetComponentSnapshot(hovered, out var components))
        {
            return;
        }

        _selected = hovered;

        foreach (object component in components)
        {
            AddComponentLines(component);
        }
    }

    private void ClearSelection()
    {
        _selected = default;
        _lines.Clear();
    }

    private void AddComponentLines(object component)
    {
        Type type = component.GetType();
        
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic;

        FieldInfo[] fields = type.GetFields(flags);

        if (fields.Length == 0)
        {
            _lines.Add(type.Name);
            return;
        }
        
        var values = new string[fields.Length];
        for (int i = 0; i < fields.Length; i++)
        {
            FieldInfo field = fields[i];
            string name = field.Name;

            if (name.StartsWith('<') && name.EndsWith(">k__BackingField", StringComparison.Ordinal))
            {
                name = name[1..name.IndexOf('>')];
            }

            values[i] = $"{name}={field.GetValue(component) ?? "null"}";
        }
        
        _lines.Add($"{type.Name}: {string.Join(", ", values)}");
    }
    
    
}