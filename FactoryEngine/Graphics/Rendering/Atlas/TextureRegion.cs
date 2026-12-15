using Brutal.Numerics;
using FactoryEngine.Graphics.OpenGL;

namespace FactoryEngine.Graphics.Rendering.Atlas;

public readonly record struct TextureRegion
(
    Texture2D Texture,
    float2 UVMin,
    float2 UVMax);