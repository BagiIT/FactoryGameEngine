namespace FactorySim;

public readonly record struct ChunkPosition(int X, int Y);

public sealed class TileWorld
{
    private readonly Dictionary<ChunkPosition, Chunk> _chunks =
        new();

    private readonly WorldGenerator _generator;

    public int ChunkSize { get; }

    public int Seed => _generator.Seed;

    public int MinX { get; private set; }
    public int MinY { get; private set; }

    public int MaxXExclusive { get; private set; }
    public int MaxYExclusive { get; private set; }

    public int Width => MaxXExclusive - MinX;
    public int Height => MaxYExclusive - MinY;

    public int LoadedChunkCount => _chunks.Count;

    internal IEnumerable<KeyValuePair<ChunkPosition, Chunk>>
        LoadedChunks => _chunks;

    public TileWorld(
        int chunkSize,
        WorldGenerationSettings? settings = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
            chunkSize);

        ChunkSize = chunkSize;

        _generator = new WorldGenerator(
            settings ?? new WorldGenerationSettings());
    }

    public void LoadChunk(int chunkX, int chunkY)
    {
        var position = new ChunkPosition(chunkX, chunkY);

        if (_chunks.ContainsKey(position))
            return;

        int minX = checked(chunkX * ChunkSize);
        int minY = checked(chunkY * ChunkSize);

        int maxX = checked(minX + ChunkSize);
        int maxY = checked(minY + ChunkSize);

        bool firstChunk = _chunks.Count == 0;

        // Allocate tile storage.
        var chunk = new Chunk(ChunkSize);

        // Generate terrain using global coordinates.
        _generator.GenerateChunk(chunk, position);

        // Register the fully generated chunk.
        _chunks.Add(position, chunk);

        MinX = firstChunk
            ? minX
            : Math.Min(MinX, minX);

        MinY = firstChunk
            ? minY
            : Math.Min(MinY, minY);

        MaxXExclusive = firstChunk
            ? maxX
            : Math.Max(MaxXExclusive, maxX);

        MaxYExclusive = firstChunk
            ? maxY
            : Math.Max(MaxYExclusive, maxY);
    }

    public bool IsChunkLoaded(int chunkX, int chunkY)
    {
        return _chunks.ContainsKey(
            new ChunkPosition(chunkX, chunkY));
    }

    public (ChunkPosition Chunk, int LocalX, int LocalY)
        GetTileAddress(int x, int y)
    {
        var (chunkX, localX) = SplitAxis(x);
        var (chunkY, localY) = SplitAxis(y);

        return (
            new ChunkPosition(chunkX, chunkY),
            localX,
            localY);
    }

    public bool TryGetTile(int x, int y, out Tile tile)
    {
        var (position, localX, localY) =
            GetTileAddress(x, y);

        if (_chunks.TryGetValue(position, out var chunk))
        {
            tile = chunk.GetTileRef(localX, localY);

            return true;
        }

        tile = default;

        return false;
    }

    public ref Tile GetTileRef(int x, int y)
    {
        var (position, localX, localY) =
            GetTileAddress(x, y);

        if (!_chunks.TryGetValue(position, out var chunk))
        {
            throw new KeyNotFoundException(
                $"Tile ({x},{y}) is in unloaded chunk " +
                $"({position.X}, {position.Y}).");
        }

        return ref chunk.GetTileRef(localX, localY);
    }

    public TerrainId GetTerrain(int x, int y)
    {
        return GetTileRef(x, y).Terrain;
    }

    public void SetTerrain(
        int x,
        int y,
        TerrainId terrain)
    {
        var (position, localX, localY) =
            GetTileAddress(x, y);

        _chunks[position].SetTerrain(
            localX,
            localY,
            terrain);
    }

    public uint GetOccupantId(int x, int y)
    {
        return GetTileRef(x, y).OccupantId;
    }

    public void SetOccupantId(
        int x,
        int y,
        uint occupantId)
    {
        GetTileRef(x, y).OccupantId = occupantId;
    }

    public float GetTerrainNoise(int x, int y)
    {
        return _generator.GetTerrainNoise(x, y);
    }

    public TerrainId GetGeneratedTerrain(int x, int y)
    {
        return _generator.GetTerrain(x, y);
    }

    private (int Chunk, int Local) SplitAxis(
        int worldCoordinate)
    {
        int chunk = Math.DivRem(
            worldCoordinate,
            ChunkSize,
            out var local);

        if (local < 0)
        {
            chunk--;
            local += ChunkSize;
        }

        return (chunk, local);
    }
}