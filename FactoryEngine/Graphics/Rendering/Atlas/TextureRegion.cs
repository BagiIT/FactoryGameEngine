using Brutal.Numerics;
using FactorySim.Engine.Graphics.OpenGL;

namespace FactorySim.Engine.Graphics.Rendering;

public readonly record struct TextureRegion
(
    Texture2D Texture,
    float2 UVMin,
    float2 UVMax);