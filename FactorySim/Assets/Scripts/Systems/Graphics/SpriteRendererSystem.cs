using FactoryEngine;
using FactoryEngine.Components;
using FactoryEngine.Graphics.Rendering;

namespace FactorySim;

[UpdateInGroup(typeof(PresentationSystemGroup))]
public readonly partial struct SpriteRendererSystem : ISystem
{
    private readonly HashSet<EntityId> _submitted;

    public SpriteRendererSystem()
    {
        _submitted = new HashSet<EntityId>();
    }
    public void OnUpdate(ref SystemState state)
    {
        GraphicsSystem graphics = state.GetSystem<PresentationSystemGroup, GraphicsSystem>();

        Renderer2D renderer = graphics.Renderer;
        TileWorld tiles = graphics.Tiles;
        var visible = graphics.VisibleBounds;
        
        int minX = (int)Math.Clamp(MathF.Floor(visible.Min.X), tiles.MinX, tiles.MaxXExclusive);
        int minY = (int)Math.Clamp(MathF.Floor(visible.Min.Y), tiles.MinY, tiles.MaxYExclusive);
        int maxX = (int)Math.Clamp(MathF.Ceiling(visible.Max.X), tiles.MinX, tiles.MaxXExclusive);
        int maxY = (int)Math.Clamp(MathF.Ceiling(visible.Max.Y), tiles.MinY, tiles.MaxYExclusive);

        _submitted.Clear();

        for (int y = minY; y < maxY; y++)
        {
            for (int x = minX; x < maxX; x++)
            {
                if (!tiles.TryGetTile(x, y, out var tile))
                    continue;

                var entity = new EntityId(tile.OccupantId);

                if (entity.IsNone || !_submitted.Add(entity))
                    continue;

                if (!state.World.TryGet<Transform2D>(entity, out var transform) ||
                    !state.World.TryGet<SpriteRenderer>(entity, out var sprite))
                {
                    continue;
                }

                var position = transform.Position;
                var size = sprite.Size;

                if (position.X + size.X <= visible.Min.X ||
                    position.X >= visible.Max.X ||
                    position.Y + size.Y <= visible.Min.Y ||
                    position.Y >= visible.Max.Y)
                {
                    continue;
                }

                renderer.DrawSprite(sprite.Region, position, size, sprite.Tint);
            }
        }
        
        
    }
}