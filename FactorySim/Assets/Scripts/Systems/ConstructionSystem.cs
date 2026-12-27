using Brutal.Numerics;
using FactoryEngine;
using FactoryEngine.Components;
using FactoryEngine.Graphics.Rendering;
using FactoryEngine.Graphics.Rendering.Atlas;

namespace FactorySim;

[UpdateBefore(typeof(SmelterSystem))]
public sealed class ConstructionSystem : SystemBase
{
    private  EntityWorld _entities = null;
    private TileWorld _tiles = null;
    private PrefabRegistry _prefabs = null!;
    
    private readonly HashSet<ChunkPosition> _debugFilledChunks = new();

    public override void OnCreate(ref SystemState state)
    {
        _entities = state.World;

        _prefabs = state.RootSystems.Get<PrefabBakingSystem>().Registry;

        if (!SystemAPI.TryGetSingleton<TileMap>(ref state, out var map))
            throw new InvalidOperationException("Create one TileMap before starting construction.");

        _tiles = map.World;
        _debugFilledChunks.Clear();
    }

    public override void OnUpdate(ref SystemState state)
    {
        if(!SystemAPI.TryGetSingleton<BuildRequests>(ref state, out var requests) || requests.Pending.Count == 0)
            return;
        
        while (requests.Pending.TryDequeue(out var request))
        {
            if (request.Action == ConstructionAction.Remove)
            {
                TryRemoveBlock(request.X, request.Y);
                continue;
            }

            if (!TryResolve(request.Block, out var prefab, out var block))
            {
                continue;
            }
            
            switch (request.Action)
            {
                case ConstructionAction.Place:
                {
                    TryPlaceBlock(request.X, request.Y,prefab,block);
                    break;
                }
                case ConstructionAction.FillWorld:
                case ConstructionAction.FillChunk:
                {
                    DebugFill(prefab, block, request.Action == ConstructionAction.FillChunk);
                    break;
                }
            }
        }
    }

    private bool TryResolve(BlockId id, out Entity prefab, out PlacedBlock block)
    {
        prefab = Entity.None;
        block = default;

        if (id == BlockId.None)
            return false;

        foreach (var template in _prefabs.Templates.Values)
        {
            if (!_entities.TryGet<PlacedBlock>(template.Id, out var candidate) || candidate.Id != id)
                continue;

            if (!prefab.IsNone || candidate.Width <= 0 || candidate.Height <= 0 ||
                !_entities.TryGet<GridPosition>(template.Id, out _))
                return false;

            prefab = template;
            block = candidate;
        }

        return !prefab.IsNone;
    }

    private void SetFootprint(int x, int y, PlacedBlock block, uint occupant)
    {
        for (int dy = 0; dy < block.Height; dy++)
        {
            for (int dx = 0; dx < block.Width; dx++)
            {
                _tiles.SetOccupantId(
                    x + dx,
                    y + dy,
                    occupant);
            }
        }
    }

    public bool TryPlaceBlock(int x, int y, Entity prefab, PlacedBlock block)
    {
        if (!Matches(x, y, block, 0))
            return false;

        EntityId id = _entities.Instantiate(prefab).Id;

        ref var pos = ref _entities.GetRef<GridPosition>(id);
        pos.X = x;
        pos.Y = y;

        if (_entities.TryGet<Transform2D>(id, out _))
        {
            _entities.GetRef<Transform2D>(id).Position = new float2(x, y);
        }

        SetFootprint(x, y, block, id.Value);
        return true;
    }

    public bool TryRemoveBlock(int x, int y)
    {
        if (!_tiles.TryGetTile(x, y, out var tile) || tile.OccupantId == 0)
            return false;

        var id = new EntityId(tile.OccupantId);
        
        if (!_entities.TryGet<PlacedBlock>(id, out var block) ||
            !_entities.TryGet<GridPosition>(id, out var anchor)||
            _entities.TryGet<PrefabTag>(id, out _))
            return false;
        
        if ((long)x - anchor.X < 0 ||
            (long)x - anchor.X >= block.Width ||
            (long)y - anchor.Y < 0 ||
            (long)y - anchor.Y >= block.Height)
        {
            return false;
        }
        

        if (!Matches(anchor.X, anchor.Y, block, id.Value))
        {
            return false;
        }

        if (!_entities.Destroy(id))
            return false;

        SetFootprint(anchor.X, anchor.Y, block, 0);

        return true;
    }

    private bool Matches(int x, int y, PlacedBlock block, uint expected)
    {
        if (block.Width <= 0 || block.Height <= 0 || (long)x + block.Width > _tiles.MaxXExclusive ||
            (long)y + block.Height > _tiles.MaxYExclusive)
            return false;

        for (int dy = 0; dy < block.Height; dy++)
        {
            for (int dx = 0; dx < block.Width; dx++)
            {
                if (!_tiles.TryGetTile(
                        x + dx,
                        y + dy,
                        out var tile) ||
                    tile.OccupantId != expected)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private void DebugFill(Entity prefab, PlacedBlock block, bool oneChunk)
    {
        int size = _tiles.ChunkSize;
        int placed = 0;

        int maxX = oneChunk ? size - block.Width : size - 1;
        
        int maxY = oneChunk ? size - block.Height : size - 1;
        
        if(maxX < 0 || maxY < 0)
            return;
        
        foreach (var (pos, _) in _tiles.LoadedChunks)
        {
            if (oneChunk && !_debugFilledChunks.Add(pos))
                continue;

            for (int y = 0; y <= maxY; y++)
            {
                for (int x = 0; x <= maxX; x++)
                {
                    if (TryPlaceBlock(
                            pos.X * size + x,
                            pos.Y * size + y,
                            prefab,
                            block))
                    {
                        placed++;
                    }
                }
            }

            if (oneChunk)
                break;
        }

        Console.WriteLine(
            $"Placed {placed:N0} instances of {block.Id}.");
    }
}