namespace FactorySim;

public enum TerrainTextureId : uint
{
    Grass,
    Dirt,
    Stone
}

public enum BuildingTextureId : uint
{
    Smelter,
    Crafter
}

public enum ItemTextureId : uint
{
    IronOre,
    IronPlate,
    Smelter,
    Crafter,
}


public static class TextureRegistry
{
    public static IReadOnlyDictionary<TerrainTextureId, string> Terrain { get; } =
        new Dictionary<TerrainTextureId, string>
        {
            [TerrainTextureId.Grass] = "Textures/grass_block_top.png",
            [TerrainTextureId.Dirt] = "Textures/dirt.png",
            [TerrainTextureId.Stone] = "Textures/stone.png",
        };

    public static IReadOnlyDictionary<BuildingTextureId, string> Buildings { get; } = new Dictionary<BuildingTextureId, string>
    {
        [BuildingTextureId.Smelter] = "Textures/furnace_front.png",
        [BuildingTextureId.Crafter] = "Textures/crafting_table.png"
        
    };
}