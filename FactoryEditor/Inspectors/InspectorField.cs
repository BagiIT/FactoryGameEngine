using System.Reflection;
using System.Text.Json.Nodes;
using Brutal.ImGuiApi;
using FactoryEngine;

namespace FactorySim.Editor;

internal sealed class InspectorField
{
    public PropertyDrawer? Drawer { get; }
    public bool Hidden { get; }
    public bool ReadOnly { get; }
    public string? Header { get; }
    public string? Tooltip { get; }
    public string? Error { get; }

    public InspectorField(FieldInfo field)
    {
        Hidden = field.IsDefined(typeof(HideInInspectorAttribute));
        ReadOnly = field.IsInitOnly || field.IsDefined(typeof(ReadOnlyAttribute));
        Header = field.GetCustomAttribute<HeaderAttribute>()?.Text;
        Tooltip = field.GetCustomAttribute<TooltipAttribute>()?.Text;
        Drawer = PropertyDrawerRegistry.Create(field.FieldType);

        if (Drawer == null || field.IsInitOnly)
        {
            Error = field.IsInitOnly ? "readonly storage" : field.FieldType.Name;
            return;
        }

        if (field.GetCustomAttribute<RangeAttribute>() is { } range)
        {
            if (!Drawer.SetRange(range.Min, range.Max))
                Error = $"Invalid or unsupported range on {field.Name}";
        }
    }

    public bool Draw(string name, JsonObject data)
    {
        if (Hidden) return false;

        if (!string.IsNullOrEmpty(Header))
        {
            ImGui.Separator();
            ImGui.Text(Header);
        }

        if (Error != null || Drawer == null)
        {
            ImGui.Text($"{name} (unsupported; {Error ?? "unknown"}");
            return false;
        }
        
        ImGui.BeginGroup();
        if(ReadOnly)
            ImGui.BeginDisabled();

        bool changed;
        try
        {
            changed = Drawer.Draw(name, data);
        }
        finally
        {
            if(ReadOnly)
                ImGui.EndDisabled();
            ImGui.EndGroup();
        }

        if (!string.IsNullOrEmpty(Tooltip) && ImGui.IsItemHovered())
            ImGui.SetTooltip(Tooltip);

        return changed && !ReadOnly;
    }
    
}