using Brutal.Numerics;
using FactorySim.Engine.Graphics.OpenGL;

namespace FactorySim.Engine.Graphics.Rendering;

public sealed class TextureAtlas<TId> : IDisposable where TId : notnull
{
    private readonly Dictionary<TId, AtlasEntry> _entries;
    
    public Texture2D Texture { get; }
    public int Width => Texture.Width;
    public int Height => Texture.Height;

    internal TextureAtlas(Texture2D texture, Dictionary<TId, AtlasEntry> entries)
    {
        Texture = texture;
        _entries = entries;
    }

    public AtlasEntry GetEntry(TId id) => _entries[id];

    public TextureRegion GetRegion(TId id)
    {
        AtlasEntry entry = _entries[id];

        return new TextureRegion(
            Texture,
            new float2(entry.X / (float)Width, entry.Y / (float)Height),
            new float2(
                (entry.X + entry.Width) / (float)Width,
                (entry.Y + entry.Height) / (float)Height));
    }
    
    
    public void Dispose()
    {
        Texture.Dispose();    
    }
}