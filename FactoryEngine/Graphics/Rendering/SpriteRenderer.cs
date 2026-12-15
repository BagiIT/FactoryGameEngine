using Brutal.Numerics;
using FactorySim.Engine.ECS;

namespace FactorySim.Engine.Graphics.Rendering;

public struct SpriteRenderer : IComponentData
{
    public TextureRegion Region;
    public float2 Size;
    public float4 Tint;
}