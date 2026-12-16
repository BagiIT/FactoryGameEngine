using Brutal.ImGuiApi;

namespace FactorySim.Editor;

[CustomPropertyDrawer(typeof(Enum))]
internal sealed class EnumDrawer : ValueDrawer<string>
{
    private string[] _names = [];
    public override void Configure(Type type) => _names = Enum.GetNames(type);
    protected override string Initial => _names.FirstOrDefault() ?? "";

    protected override bool Edit(string name, ref string value)
    {
        if (!ImGui.BeginCombo(name, value)) return false;
        bool changed = false;
        foreach (string option in _names)
        {
            if (!ImGui.Selectable(option)) continue;
            value = option;
            changed = true;
        }
        ImGui.EndCombo();
        return changed;
    }
}