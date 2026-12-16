using Brutal.ImGuiApi;

namespace FactorySim.Editor;

[CustomPropertyDrawer(typeof(bool))]
internal sealed class BoolDrawer : ValueDrawer<bool>
{
    protected override bool Initial => false;
    protected override bool Edit(string name, ref bool value) =>
        ImGui.Checkbox(name, ref value);
}