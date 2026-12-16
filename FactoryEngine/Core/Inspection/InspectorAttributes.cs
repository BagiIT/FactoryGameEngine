using System;

namespace FactoryEngine;

[AttributeUsage(AttributeTargets.Field)]
public sealed class HideInInspectorAttribute : Attribute
{
}

[AttributeUsage(AttributeTargets.Field)]
public sealed class ReadOnlyAttribute : Attribute
{
}

[AttributeUsage(AttributeTargets.Field)]
public sealed class HeaderAttribute : Attribute
{
    public string Text { get; }

    public HeaderAttribute(string text)
    {
        Text = text;
    }
}

[AttributeUsage(AttributeTargets.Field)]
public sealed class TooltipAttribute : Attribute
{
    public string Text { get; }

    public TooltipAttribute(string text)
    {
        Text = text;
    }
}

[AttributeUsage(AttributeTargets.Field)]
public sealed class RangeAttribute : Attribute
{
    public double Min { get; }
    public double Max { get; }

    public RangeAttribute(double min, double max)
    {
        Min = min;
        Max = max;
    }
}