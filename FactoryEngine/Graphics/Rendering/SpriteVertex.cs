using System.Runtime.InteropServices;
using Brutal.Numerics;

namespace FactorySim.Engine.Graphics.Rendering;

[StructLayout(LayoutKind.Sequential)]
public struct SpriteVertex
{
    public float2 Position;
    public float2 TextCoord;
    public float4 Color;
    
    public SpriteVertex(float2 position, float2 textCoord, float4 color)
    {
        Position = position;
        TextCoord = textCoord;
        Color = color;
    }
}