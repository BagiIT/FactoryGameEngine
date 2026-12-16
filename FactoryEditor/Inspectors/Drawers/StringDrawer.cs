using System.Text;
using Brutal.ImGuiApi;

namespace FactorySim.Editor;

[CustomPropertyDrawer(typeof(string))]
internal sealed class StringDrawer : ValueDrawer<string>
{
    private ImInputString _buffer = new(256);
    private string? _last;
    protected override string Initial => "";

    protected override bool Edit(string name, ref string value)
    {
        if (_last != value)
        {
            _buffer = new ImInputString(Encoding.UTF8.GetByteCount(value) + 4096);
            _buffer.SetValue(value.AsSpan());
            _last = value;
        }
        if (!ImGui.InputText(name, _buffer)) return false;
        _last = value = _buffer.ToString();
        return true;
    }
}
