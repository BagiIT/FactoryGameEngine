namespace FactoryEngine;

public struct PrefabTag : IComponentData
{
}

public sealed partial class EntityWorld
{
    public Entity Instantiate(Entity template)
    {
        RequireNoActiveQuery();

        if (!_locations.TryGetValue(template.Id, out Location source))
        {
            throw new ArgumentException("The template entity does not exist in this world.", nameof(template));
        }

        if (!source.Archetype.Columns.ContainsKey(typeof(PrefabTag)))
        {
            throw new ArgumentException("The template entity requires PrefabTAG.", nameof(template));
        }

        var id = new EntityId(checked(_nextId + 1));
        var destination = GetDestination<PrefabTag>(source.Archetype, add: false);
        int row = destination.Count;

        _locations.EnsureCapacity(checked(_locations.Count + 1));
        destination.AppendFrom(id, source.Archetype, source.Row);
        _locations.Add(id,new Location(destination,row));
        _nextId = id.Value;

        return new Entity(id);
    }
}