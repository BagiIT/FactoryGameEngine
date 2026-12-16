using Brutal.ImGuiApi;
using Brutal.Numerics;

namespace FactorySim.Editor;

[CustomPropertyDrawer(typeof(float))]
internal sealed class FloatDrawer : ValueDrawer<float>
{
    private float _min = float.MinValue;
    private float _max = float.MaxValue;
    private bool _slider;
    protected override float Initial => Math.Clamp(0f, _min, _max);

    public override bool SetRange(double min, double max)
    {
        if (!float.IsFinite((float)min) || !float.IsFinite((float)max) || (float)min >= (float)max ||
            min < float.MinValue / 2 || max > float.MaxValue / 2)
        {
            return false;
        }
        
        _min = (float)min;
        _max = (float)max;
        _slider = true;
        return true;
    }


    protected override bool Edit(string name, ref float value)
    {
        bool changed =
            _slider ? ImGui.SliderFloat(name, ref value, _min, _max) : ImGui.DragFloat(name, ref value, 0.01f);
        if(!changed || !float.IsFinite(value)) return false;
        value = Math.Clamp(value, _min, _max);
        return true;
    }
}

[CustomPropertyDrawer(typeof(double))]
internal sealed class DoubleDrawer : ValueDrawer<double>
{
    protected override double Initial => 0d;

    protected override bool Edit(string name, ref double value) =>
        ImGui.InputDouble(name, ref value) && double.IsFinite(value);
}

[CustomPropertyDrawer(typeof(float2))]
[CustomPropertyDrawer(typeof(float3))]
[CustomPropertyDrawer(typeof(float4))]
internal sealed class FloatVectorDrawer : VectorDrawer
{
    public override void Configure(Type type)
    {
        int count = type == typeof(float4) ? 4 : type == typeof(float3) ? 3 : 2;
        SetAxes(count, new FloatDrawer());
    }
}