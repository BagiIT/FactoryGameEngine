using FactoryEngine;

namespace FactorySim;
/*
public sealed class BlockDefinition
{
    public BuildingTextureId Texture { get; }
    public int Width { get; }
    public int Height { get; }
    public Action<EntityWorld, EntityId> AddComponents { get; }

    public BlockDefinition(
        BuildingTextureId texture,
        int width,
        int height,
        Action<EntityWorld, EntityId> addComponents)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        
        Texture = texture;
        Width = width;
        Height = height;
        AddComponents = addComponents;
    }
}

public static class BlockDefinitions
{
    private static readonly Dictionary<BlockId, BlockDefinition> Definitions = new()
    {
        [BlockId.Smelter] = new(
            BuildingTextureId.Smelter, 1, 1, static (world, entity) => world.Set(entity, new SmelterState())),
        [BlockId.Crafter] = new(
            BuildingTextureId.Crafter, 1, 1, static (world, entity) => world.Set(entity, new CraftingStationTag()))
    };

    public static BlockDefinition Get(BlockId id) => Definitions[id];
}*/


public struct BlockDefinition : IComponentData
{
    public BlockId Id;
    public BuildingTextureId TextureId;
    [Range(1, 128)] public int Width;
    [Range(1, 128)] public int Height;
}