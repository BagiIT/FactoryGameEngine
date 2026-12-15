using Brutal.Numerics;
using FactoryEngine;
using FactoryEngine.Components;
using FactoryEngine.Graphics.Rendering;
using FactoryEngine.Graphics.Rendering.Atlas;

namespace FactorySim;

[UpdateBefore(typeof(SmelterSystem))]
public sealed class ConstructionSystem : SystemBase
{
    private const int SmelterSize = 1;

    private  EntityWorld _entities = null;
    private  TileWorld _tiles = null;
    
    private readonly HashSet<(int X, int Y)> _debugFilledChunks = new();

    public override void OnCreate(ref SystemState state)
    {
        _entities = state.World;

        if (!SystemAPI.TryGetSingleton<TileMap>(ref state, out var map))
            throw new InvalidOperationException("Create one TileMap before starting construction.");

        _tiles = map.World;
    }

    public override void OnUpdate(ref SystemState state)
    {
        if(!SystemAPI.TryGetSingleton<BuildRequests>(ref state, out var requests) || requests.Pending.Count == 0)
            return;

        var graphics = state.GetSystem<PresentationSystemGroup, GraphicsSystem>();
        
        while (requests.Pending.TryDequeue(out var request))
        {
            switch (request.Action)
            {
                case ConstructionAction.Place:
                {
                    var definition = BlockDefinitions.Get(request.Block);
                    var region = graphics.GetBuildingRegion(definition.Texture);
                    TryPlaceBlock(request.X, request.Y,request.Block, region);
                    break;
                }
                case ConstructionAction.Remove:
                    TryRemoveBlock(request.X, request.Y);
                    break;
                case ConstructionAction.FillWorld:
                case ConstructionAction.FillChunk:
                {
                    var definition = BlockDefinitions.Get(BlockId.Smelter);
                    var region = graphics.GetBuildingRegion(definition.Texture);

                    if (request.Action == ConstructionAction.FillWorld)
                        DebugFillWorldWithSmelters(region);
                    else
                        DebugFillNextChunkWithSmelters(region, definition.Width, definition.Height);

                    break;
                }
            }
        }
    }
    
    private void DebugFillWorldWithSmelters(TextureRegion smelterRegion)
    {
        int placed = 0;
        int size = _tiles.ChunkSize;

        foreach (var (position,_) in _tiles.LoadedChunks)
        {
            int worldX = position.X * size;
            int worldY = position.Y * size;
            
            for (int localY = 0; localY < size; localY++)
            {
                for (int localX = 0; localX < size; localX++)
                {
                    if (TryPlaceSmelter(worldX+localX, worldY+localY, smelterRegion))
                        placed++;
                }
            }
        }

        

        Console.WriteLine($"Debug fill placed {placed} smelters.");
    }
    private void DebugFillNextChunkWithSmelters(
        TextureRegion smelterRegion,
        int footprintWidth,
        int footprintHeight)
    {
        int size = _tiles.ChunkSize;

        foreach (var (position, _) in _tiles.LoadedChunks)
        {
            var chunk = (position.X, position.Y);

            if (_debugFilledChunks.Contains(chunk))
                continue;

            int worldX = position.X * size;
            int worldY = position.Y * size;
            int placed = 0;

            for (int localY = 0; localY <= size - footprintHeight; localY++)
            {
                for (int localX = 0; localX <= size - footprintWidth; localX++)
                {
                    if (TryPlaceSmelter(worldX + localX, worldY + localY, smelterRegion))
                        placed++;
                }
            }

            _debugFilledChunks.Add(chunk);
            Console.WriteLine($"Chunk ({chunk.X}, {chunk.Y}): placed {placed} smelters.");
            return;
        }

        Console.WriteLine("All loaded chunks have been processed.");
    }

    public bool CanPlaceSmelter(int x, int y)
    {
        if (x > int.MaxValue - (SmelterSize -1) || y > int.MaxValue - (SmelterSize -1))
        {
            return false;
        }

        for (int offsetY = 0; offsetY < SmelterSize; offsetY++)
        {
            for (int offsetX = 0; offsetX < SmelterSize; offsetX++)
            {
                if (!_tiles.TryGetTile(x + offsetX, y + offsetY, out var tile) || tile.OccupantId != 0)
                    return false;
            }
        }

        return true;
    }

    public bool TryPlaceSmelter(int x, int y, TextureRegion region)
    {
        return TryPlaceBlock(x, y, BlockId.Smelter, region);
        if (!CanPlaceSmelter(x, y))
            return false;

        var anchor = new GridPosition { X = x, Y = y};
        EntityId entity = _entities.Create();

        try
        {
            _entities.Set(entity, anchor);
            _entities.Set(entity, new SmelterState());
            _entities.Set(entity, new Transform2D { Position = new float2(x, y), Size = new float3(SmelterSize) });
            _entities.Set(entity, new SpriteRenderer
            {
                Region = region,
                Size = new float2(SmelterSize, SmelterSize),
                Tint = float4.One
            });
        }
        catch
        {
            _entities.Destroy(entity);
            throw;
        }

        SetFootprint(anchor, entity);
        return true;
    }

    public bool TryRemove(int x, int y)
    {
        if (!_tiles.TryGetTile(x, y, out var tile))
            return false;
        
        var entity = new EntityId(tile.OccupantId);
        
        if (entity.IsNone || !_entities.TryGet<SmelterState>(entity, out _) ||
            !_entities.TryGet<GridPosition>(entity, out var anchor))
        {
            return false;
        }

        if (!_entities.Destroy(entity))
            return false;

        SetFootprint(anchor, EntityId.None);
        return true;
    }

    private void SetFootprint(GridPosition anchor, EntityId entity)
    {
        for (int offsetY = 0; offsetY < SmelterSize; offsetY++)
        {
            for (int offsetX = 0; offsetX < SmelterSize; offsetX++)
            {
                _tiles.SetOccupantId(anchor.X + offsetX,anchor.Y+offsetY,entity.Value);
            }
        }
    }

    public bool TryPlaceBlock(int x, int y, BlockId id, TextureRegion region)
    {
        BlockDefinition definition = BlockDefinitions.Get(id);

        if (x > int.MaxValue - (definition.Width - 1) || y > int.MaxValue - (definition.Height - 1))
        {
            return false;
        }

        for (int dy = 0; dy < definition.Height; dy++)
        {
            for (int dx = 0; dx < definition.Width; dx++)
            {
                if (!_tiles.TryGetTile(x + dx, y + dy, out var tile) || tile.OccupantId != 0)
                    return false;
            }
        }

        EntityId entity = _entities.Create();
        try
        {
            _entities.Set(entity, new PlacedBlock
            {
                Id = id,
                Width = definition.Width,
                Height =  definition.Height,
            });
            
            _entities.Set(entity, new GridPosition
            {
                X = x,
                Y = y
            });
            _entities.Set(entity,new Transform2D{Position = new float2(x,y), Size = new float3(definition.Width,definition.Height,1f)});
            
            _entities.Set(entity, new SpriteRenderer
            {
                Region = region,
                Size = new float2(definition.Width,definition.Height),
                Tint = float4.One
            });

            definition.AddComponents(_entities, entity);
        }
        catch (Exception e)
        {
            _entities.Destroy(entity);
            throw;
        }

        for (int dy = 0; dy < definition.Height; dy++)
        {
            for (int dx = 0; dx < definition.Width; dx++)
            {
                _tiles.SetOccupantId(x+dx,y+dy, entity.Value);
            }
        }

        return true;
    }

    public bool TryRemoveBlock(int x, int y)
    {
        if (!_tiles.TryGetTile(x, y, out var clickedTile) || clickedTile.OccupantId == 0)
            return false;

        var entity = new EntityId(clickedTile.OccupantId);
        if (!_entities.TryGet<PlacedBlock>(entity, out var block) ||
            !_entities.TryGet<GridPosition>(entity, out var anchor))
            return false;

        for (int dy = 0; dy < block.Height; dy++)
        {
            for (int dx = 0; dx < block.Width; dx++)
            {
                if (!_tiles.TryGetTile(anchor.X + dx, anchor.Y + dy, out var tile) || tile.OccupantId != entity.Value)
                    return false;
            }
        }

        if (!_entities.Destroy(entity))
            return false;

        for (int dy = 0; dy < block.Height; dy++)
        {
            for (int dx = 0; dx < block.Width; dx++)
            {
                _tiles.SetOccupantId(anchor.X + dx, anchor.Y + dy, 0);
            }
        }

        return true;
    }
}