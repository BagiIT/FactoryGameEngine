using Brutal.ImGuiApi;
using Brutal.Numerics;

namespace FactorySim.Editor;

[CustomPropertyDrawer(typeof(int))]
internal sealed class IntDrawer : ValueDrawer<int>
{
    private int _min = int.MinValue;
    private int _max = int.MaxValue;
    private bool _slider;
    protected override int Initial => Math.Clamp(0, _min, _max);
    
    public override bool SetRange(double min, double max)
    {
        if (!(min < max) || min < int.MinValue / 2 || max > int.MaxValue / 2 ||
            min != Math.Truncate(min) || max != Math.Truncate(max)) return false;

        _min = (int)min;
        _max = (int)max;
        _slider = true;
        return true;
    }

    protected override bool Edit(string name, ref int value) => EditNumber(name, ref value);

    internal bool EditNumber(string name, ref int value)
    {
        bool changed = _slider
            ? ImGui.SliderInt(name, ref value, _min, _max)
            : ImGui.InputInt(name, ref value);
        if (!changed) return false;
        value = Math.Clamp(value, _min, _max);
        return true;
    }
}

[CustomPropertyDrawer(typeof(byte))]
internal sealed class ByteDrawer : ValueDrawer<byte>
{
    private readonly IntDrawer _integer = new();
    private byte _initial;
    protected override byte Initial => _initial;

    public override bool SetRange(double min, double max)
    {
        if (min < 0 || max > 255 || !_integer.SetRange(min, max)) return false;
        _initial = (byte)min;
        return true;
    }

    protected override bool Edit(string name, ref byte value)
    {
        int number = value;
        if (!_integer.EditNumber(name, ref number)) return false;
        value = (byte)Math.Clamp(number, 0, 255);
        return true;
    }
}

[CustomPropertyDrawer(typeof(int2))]
internal sealed class IntVectorDrawer : VectorDrawer
{
    public override void Configure(Type type) => SetAxes(2, new IntDrawer());
}