namespace FactorySim;

internal sealed class Chunk
{
    public int Size { get; }
    private readonly Tile[] _terrain;
    public uint TerrainRevision { get; private set; }

    public Chunk(int size)
    {
        Size = size;
        _terrain = new Tile[checked(size * size)];
    }

    public ref Tile GetTileRef(int localX, int loaclY)
    {
        return ref _terrain[loaclY * Size + localX];
    }

    public void SetTerrain(int localX, int localY, TerrainId terrain)
    {
        ref Tile tile = ref GetTileRef(localX, localY);
        if(tile.Terrain == terrain)
            return;

        tile.Terrain = terrain;
        TerrainRevision = unchecked(TerrainRevision + 1);
    }
}