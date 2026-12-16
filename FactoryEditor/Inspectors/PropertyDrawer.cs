using System.Text.Json.Nodes;
using Brutal.ImGuiApi;

namespace FactorySim.Editor;

internal abstract class PropertyDrawer
{
    public virtual void Configure(Type type){}
    public virtual bool SetRange(double min, double max) => false;
    public abstract JsonNode DefaultValue();
    public abstract bool Draw(string name, JsonObject data);
}

internal abstract class ValueDrawer<T> : PropertyDrawer where T : notnull
{
    protected abstract T Initial { get; }
    protected abstract bool Edit(string name, ref T value);
    public override JsonNode DefaultValue() => JsonValue.Create(Initial)!;

    public override bool Draw(string name, JsonObject data)
    {
        T value = Initial;
        if (data.TryGetPropertyValue(name, out var node))
        {
            if (node is not JsonValue json || !json.TryGetValue<T>(out var parsed) || parsed is null)
            {
                ImGui.Text($"{name} needs {typeof(T).Name}. Check JSON");
                return false;
            }
            value = parsed;
        }

        if (!Edit(name, ref value)) return false;
        data[name] = JsonValue.Create(value);
        return true;
    }
}