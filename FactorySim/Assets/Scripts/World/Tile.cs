namespace FactorySim;

public struct Tile
{
    public TerrainId Terrain;
    public uint OccupantId; //later for EntityID or BuildingId

    public bool IsOccupied => OccupantId != 0; // to run a quick simple check if anything is in the tile.
}