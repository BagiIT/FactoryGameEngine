using Brutal.Numerics;

namespace FactorySim.Engine.Graphics;

public readonly struct Bounds2D
{
    public float2 Min { get; }
    public float2 Max { get; }
    
    public float Width => Max.X - Min.X;
    public float Height => Max.Y - Min.Y;
    
    public Bounds2D(float2 min, float2 max)
    {
        Min = min;
        Max = max;
    }

    public bool Containes(float2 point)
    {
        return point.X >= Min.X &&
               point.X <= Max.X &&
               point.Y >= Min.Y &&
               point.Y <= Max.Y;
    }

    public bool Intersects(Bounds2D other)
    {
        return Min.X < other.Max.X &&
               Max.X > other.Min.X &&
               Min.Y < other.Max.Y &&
               Min.Y > other.Min.Y;
    }
}