namespace FactoryEngine.ECS;

public sealed partial class EntityWorld
{
    public bool ContainsEntity(EntityId entity)
    {
        return _locations.ContainsKey(entity);
    }

    public bool TryGetComponentSnapshot(EntityId entityId, out object[] components)
    {
        if (!_locations.TryGetValue(entityId, out var location))
        {
            components = Array.Empty<object>();
            return false;
        }

        var columns = location.Archetype.Columns;
        components = new object[columns.Count];

        int inde = 0;
        foreach (var column in columns.Values)
        {
            components[inde++] = column.GetBoxedValue(location.Row);
        }

        return true;
    }
}