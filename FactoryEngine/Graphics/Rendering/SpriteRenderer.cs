using Brutal.Numerics;
using FactoryEngine.Graphics.Rendering.Atlas;

namespace FactoryEngine.Graphics.Rendering;

public struct SpriteRenderer : IComponentData
{
    public TextureRegion Region;
    public float2 Size;
    public float4 Tint;
}