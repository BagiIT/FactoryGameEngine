using Brutal.Numerics;
using FactoryEngine.Graphics;
using FactoryEngine.Graphics.Rendering;
using FactoryEngine.Graphics.Rendering.Atlas;

namespace FactorySim;

internal sealed class TerrainRenderer : IDisposable
{
    private readonly record struct CachedMesh(SpriteMesh Mesh, uint Revision);
    
    private readonly TileWorld _world;
    private readonly TextureAtlas<TerrainTextureId> _atlas;
    private readonly Dictionary<ChunkPosition, CachedMesh> _meshes = new();
    
    public TerrainRenderer(TileWorld world, TextureAtlas<TerrainTextureId> atlas, int? sectionSize = null)
    {
        _world = world;
        _atlas = atlas;
    }

    public void Rebuild()
    {

        foreach (var cached in _meshes.Values)
        {
            cached.Mesh.Dispose();
        }
        _meshes.Clear();
    }

    public void Draw(Renderer2D renderer, Bounds2D visible)
    {
        int size = _world.ChunkSize;
        
        foreach (var (position,chunk) in _world.LoadedChunks)
        {
            int worldX = position.X * size;
            int worldY = position.Y * size;

            if (worldX + size <= visible.Min.X || worldX >= visible.Max.X || worldY + size <= visible.Min.Y || worldY >= visible.Max.Y)
                continue;

            bool hasCachedMesh = _meshes.TryGetValue(position, out var cached);
            if (!hasCachedMesh || cached.Revision != chunk.TerrainRevision)
            {
                SpriteMesh replacment = BuildMesh(chunk, worldX, worldY, size);
                if(hasCachedMesh)
                    cached.Mesh.Dispose();
                
                cached = new CachedMesh(replacment, chunk.TerrainRevision);
                _meshes[position] = cached;
            }
            
            renderer.DrawMesh(cached.Mesh);
        }
    }

    private SpriteMesh BuildMesh(Chunk chunk, int worldX, int worldY, int size)
    {
        var vertices = new SpriteVertex[checked(size * size * 4)];
        var greenTint = new float4(0f, 1f, 0f, 1f);
        int vertexIndex = 0;

        for (int localY = 0; localY < size; localY++)
        {
            for (int localX = 0; localX < size; localX++)
            {
                TerrainId terrain = chunk.GetTileRef(localX, localY).Terrain;
                TextureRegion region = _atlas.GetRegion((TerrainTextureId)terrain);
                float4 tint = terrain == 0 ? greenTint : float4.One;
                
                SpriteBatch.WriteQuad(vertices.AsSpan(vertexIndex,4),region,new float2(worldX+localX,worldY+localY),float2.One,tint);
                vertexIndex += 4;
            }
        }
        return new SpriteMesh(_atlas.Texture, vertices);
    }

    private SpriteMesh BuildSectionMesh(int minX, int minY, int maxX, int maxY)
    {
        int quadCount = checked((maxX - minX) * (maxY - minY));
        var vertices = new SpriteVertex[checked(quadCount * 4)];
        var greenTint = new float4(0f, 1f, 0f, 1f);
        int vertexIndex = 0;

        for (int y = minY; y < maxY; y++)
        {
            for (int x = minX; x < maxX; x++)
            {
                TerrainId terrain = _world.GetTerrain(x, y);
                TextureRegion region = _atlas.GetRegion((TerrainTextureId)terrain);
                float4 tint = terrain == 0 ? greenTint : float4.One;
                
                SpriteBatch.WriteQuad(vertices.AsSpan(vertexIndex,4),region,new float2(x,y),float2.One,tint);
                vertexIndex += 4;
            }
        }

        return new SpriteMesh(_atlas.Texture, vertices);
    }
    public void Dispose()
    {
        Rebuild();
    }
}