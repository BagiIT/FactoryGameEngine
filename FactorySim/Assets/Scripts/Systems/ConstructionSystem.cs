using Brutal.Numerics;
using FactoryEngine;
using FactoryEngine.Components;

namespace FactorySim;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(DefinitionSystem))]
[UpdateBefore(typeof(SmelterSystem))]
public sealed class ConstructionSystem : SystemBase
{
    private EntityWorld _entities = null!;
    private TileWorld _tiles = null!;

    private DefinitionSystem _definitions = null!;

    private readonly HashSet<ChunkPosition>
        _debugFilledChunks = new();

    public override void OnCreate(ref SystemState state)
    {
        _entities = state.World;

        _definitions = state.GetSystem<
            SimulationSystemGroup,
            DefinitionSystem>();

        if (!SystemAPI.TryGetSingleton<TileMap>(
                ref state,
                out var map))
        {
            throw new InvalidOperationException(
                "Create one TileMap before starting construction.");
        }

        _tiles = map.World;

        _debugFilledChunks.Clear();
    }

    public override void OnUpdate(ref SystemState state)
    {
        if (!SystemAPI.TryGetSingleton<BuildRequests>(
                ref state,
                out var requests) ||
            requests.Pending == null ||
            requests.Pending.Count == 0)
        {
            return;
        }

        bool hasInventory = TryGetPlayerInventory(
            ref state,
            out Inventory inventory);

        while (requests.Pending.TryDequeue(out var request))
        {
            switch (request.Action)
            {
                case ConstructionAction.Place:
                {
                    if (hasInventory)
                    {
                        TryPlaceFromInventory(
                            request,
                            inventory);
                    }

                    break;
                }

                case ConstructionAction.Remove:
                {
                    TryRemoveBlock(
                        request.X,
                        request.Y);

                    break;
                }

                case ConstructionAction.FillWorld:
                case ConstructionAction.FillChunk:
                {
                    if (!TryResolve(
                            request.ItemId,
                            out var prefab,
                            out var block))
                    {
                        break;
                    }

                    DebugFill(
                        prefab,
                        block,
                        request.Action ==
                        ConstructionAction.FillChunk);

                    break;
                }
            }
        }
    }

    private static bool TryGetPlayerInventory(
        ref SystemState state,
        out Inventory inventory)
    {
        foreach (var (playerInventory, _) in
                 SystemAPI.Query<
                     RefRO<Inventory>,
                     RefRO<PlayerState>>(ref state))
        {
            inventory = playerInventory.ValueRO;

            return true;
        }

        inventory = default;

        return false;
    }

    private bool TryResolve(
        uint itemId,
        out Entity prefab,
        out PlacedBlock block)
    {
        prefab = Entity.None;
        block = default;

        if (!_definitions.TryGetItem(
                itemId,
                out var definition))
        {
            return false;
        }

        prefab = definition.PrefabEntity;

        if (prefab.IsNone)
            return false;

        if (!_entities.TryGet<PlacedBlock>(
                prefab.Id,
                out block))
        {
            return false;
        }

        if (block.Width <= 0 ||
            block.Height <= 0)
        {
            return false;
        }

        if (!_entities.TryGet<GridPosition>(
                prefab.Id,
                out _))
        {
            return false;
        }

        return true;
    }

    private bool TryPlaceFromInventory(
        BuildRequest request,
        in Inventory inventory)
    {
        if (!InventoryOperations.IsValidSlot(
                inventory,
                request.InventorySlot))
        {
            return false;
        }

        ref ItemStack stack =
            ref inventory.Slots[request.InventorySlot];

        if (stack.IsEmpty ||
            stack.ItemId != request.ItemId ||
            stack.Amount < 1)
        {
            return false;
        }

        if (!TryResolve(
                request.ItemId,
                out var prefab,
                out var block))
        {
            return false;
        }

        if (!TryPlaceBlock(
                request.X,
                request.Y,
                prefab,
                block))
        {
            return false;
        }

        // Consume one item after successful placement.
        stack.Amount--;

        if (stack.Amount == 0)
            stack = default;

        return true;
    }

    public bool CanPlaceBlock(
        int x,
        int y,
        uint itemId)
    {
        if (!TryResolve(
                itemId,
                out _,
                out var block))
        {
            return false;
        }

        return Matches(x, y, block, 0);
    }

    public bool TryPlaceBlock(
        int x,
        int y,
        Entity prefab,
        PlacedBlock block)
    {
        if (!Matches(x, y, block, 0))
            return false;

        EntityId id =
            _entities.Instantiate(prefab).Id;

        ref var position =
            ref _entities.GetRef<GridPosition>(id);

        position.X = x;
        position.Y = y;

        if (_entities.TryGet<Transform2D>(
                id,
                out _))
        {
            _entities.GetRef<Transform2D>(id).Position =
                new float2(x, y);
        }

        SetFootprint(
            x,
            y,
            block,
            id.Value);

        return true;
    }

    public bool TryRemoveBlock(int x, int y)
    {
        if (!_tiles.TryGetTile(
                x,
                y,
                out var tile) ||
            tile.OccupantId == 0)
        {
            return false;
        }

        var id = new EntityId(tile.OccupantId);

        if (!_entities.TryGet<PlacedBlock>(
                id,
                out var block) ||
            !_entities.TryGet<GridPosition>(
                id,
                out var anchor) ||
            _entities.TryGet<PrefabTag>(
                id,
                out _))
        {
            return false;
        }

        if ((long)x - anchor.X < 0 ||
            (long)x - anchor.X >= block.Width ||
            (long)y - anchor.Y < 0 ||
            (long)y - anchor.Y >= block.Height)
        {
            return false;
        }

        if (!Matches(
                anchor.X,
                anchor.Y,
                block,
                id.Value))
        {
            return false;
        }

        if (!_entities.Destroy(id))
            return false;

        SetFootprint(
            anchor.X,
            anchor.Y,
            block,
            0);

        return true;
    }

    private void SetFootprint(
        int x,
        int y,
        PlacedBlock block,
        uint occupant)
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

    private bool Matches(
        int x,
        int y,
        PlacedBlock block,
        uint expected)
    {
        if (block.Width <= 0 ||
            block.Height <= 0 ||
            (long)x + block.Width >
                _tiles.MaxXExclusive ||
            (long)y + block.Height >
                _tiles.MaxYExclusive)
        {
            return false;
        }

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

    private void DebugFill(
        Entity prefab,
        PlacedBlock block,
        bool oneChunk)
    {
        int size = _tiles.ChunkSize;

        int placed = 0;

        int maxX = oneChunk
            ? size - block.Width
            : size - 1;

        int maxY = oneChunk
            ? size - block.Height
            : size - 1;

        if (maxX < 0 || maxY < 0)
            return;

        foreach (var (position, _) in _tiles.LoadedChunks)
        {
            if (oneChunk &&
                !_debugFilledChunks.Add(position))
            {
                continue;
            }

            int worldX = position.X * size;
            int worldY = position.Y * size;

            for (int y = 0; y <= maxY; y++)
            {
                for (int x = 0; x <= maxX; x++)
                {
                    if (TryPlaceBlock(
                            worldX + x,
                            worldY + y,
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