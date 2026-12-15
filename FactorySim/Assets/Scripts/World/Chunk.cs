namespace FactorySim;

internal sealed class Chunk
{
    private readonly int _size;
    private readonly Tile[] _terrain;
    public uint TerrainRevision { get; private set; }

    public Chunk(int size)
    {
        _size = size;
        _terrain = new Tile[checked(size * size)];

        var terrainTypes = Enum.GetValues<TerrainId>();

        for (int i = 0; i < _terrain.Length; i++)
        {
            _terrain[i].Terrain = terrainTypes[Random.Shared.Next(terrainTypes.Length)];
        }
    }

    public ref Tile GetTileRef(int localX, int loaclY)
    {
        return ref _terrain[loaclY * _size + localX];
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