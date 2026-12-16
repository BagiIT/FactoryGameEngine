using System.Text.Json.Nodes;
using Brutal.ImGuiApi;
using FactoryEngine;

namespace FactorySim.Editor;

internal sealed class SerializableDrawer : PropertyDrawer
{
    private readonly Dictionary<string, InspectorField?> _fields;

    private readonly JsonObject _defaults;

    private SerializableDrawer(Dictionary<string, InspectorField?> fields, JsonObject defaults)
    {
        _fields = fields;
        _defaults = defaults;
    }

    [ThreadStatic] private static HashSet<Type>? _path;

    public static PropertyDrawer? TryCreate(Type type)
    {
        var defaults = PrefabSerialization.CreateNestedData(type);
        if (defaults == null || defaults.Count == 0) return null;

        var path = _path ??= new HashSet<Type>();
        if (path.Count >= 12 || !path.Add(type))
        {
            Console.WriteLine($"Skipping recursive or deeply nested field of type {type.FullName}");
            return null;
        }
        try
        {
            var fields = PrefabSerialization.GetFields(type)
                .ToDictionary(field => field.Name, field => (InspectorField?)new InspectorField(field));
            if (!fields.Values.Any(f => f?.Drawer != null && f.Error == null))
                return null;

            return new SerializableDrawer(fields, defaults);
        }
        finally
        {
            // Do not retain game types from the collectible assembly.
            path.Remove(type);
        }
    }
    
    public override JsonNode DefaultValue() => _defaults.DeepClone();

    public override bool Draw(string name, JsonObject data)
    {
        if (!ImGui.TreeNode(name)) return false;
        try
        {
            bool missing = !data.TryGetPropertyValue(name, out var node);
            if (missing) node = DefaultValue();
            if (node is not JsonObject nested)
            {
                ImGui.Text($"{name} needs a JSON object. Check Edit JSON.");
                return false;
            }

            bool changed = false;
            foreach (var (key, field) in _fields)
            {
                if (field?.Drawer == null || field.Error != null || field.Hidden) continue;
                changed |= field.Draw(key, nested);
            }
            if (missing && changed) data[name] = nested;
            return changed;
        }
        finally { ImGui.TreePop(); }
    }
}