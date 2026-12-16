using System.Text.Json.Nodes;
using Brutal.ImGuiApi;
using Brutal.Numerics;

namespace FactorySim.Editor;

internal abstract class VectorDrawer : PropertyDrawer
{
    private int _count;
    private PropertyDrawer _axis = null!;

    protected void SetAxes(int count, PropertyDrawer axis)
    {
        _count = count;
        _axis = axis;
    }

    public override JsonNode DefaultValue()
    {
        var result = new JsonObject();
        foreach (char axis in "XYZW"[.._count])
            result[axis.ToString()] = _axis.DefaultValue();
        return result;
    }
    
    public override bool Draw(string name, JsonObject data)
    {
        bool missing = !data.TryGetPropertyValue(name, out var node);
        if (missing) node = DefaultValue();
        if (node is not JsonObject vector)
        {
            ImGui.Text($"{name} needs a vector object.");
            return false;
        }
        ImGui.Text(name);
        ImGui.PushID(name);
        bool changed = false;
        foreach (char axis in "XYZW"[.._count])
            changed |= _axis.Draw(axis.ToString(), vector);
        ImGui.PopID();
        if (changed && missing) data[name] = vector;
        return changed;
    }
}