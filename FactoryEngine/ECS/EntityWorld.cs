namespace FactoryEngine;

public sealed partial class EntityWorld
{
    private readonly record struct Location(Archetype Archetype, int Row);
    private readonly record struct Transition(Archetype Source, Type Type, bool Add);

    private readonly Archetype _empty = new(new Dictionary<Type, IColumn>());
    private readonly List<Archetype> _archetypes;
    private readonly Dictionary<EntityId, Location> _locations = new();
    private readonly Dictionary<Transition,Archetype> _transitions = new();

    private uint _nextId;
    private int _activeQueries;

    public int EntityCount => _locations.Count;
    
    public EntityWorld()
    {
        _archetypes = new List<Archetype>
        {
            _empty
        };
    }

    public Entity CreateEntity() => new Entity(Create());

    public EntityId Create()
    {
        RequireNoActiveQuery();
        
        var entity = new EntityId(checked(_nextId + 1));
        int row = _empty.Count;

        _empty.Entities.EnsureCapacity(checked(row + 1));
        _locations.Add(entity, new Location(_empty,row));
        _empty.Entities.Add(entity);

        _nextId = entity.Value;
        return entity;
    }


    public bool TryGetEntity(uint rawId, out EntityId entity)
    {
        var candidate = new EntityId(rawId);

        if (_locations.ContainsKey(candidate))
        {
            entity = candidate;
            return true;
        }

        entity = EntityId.None;
        return false;
    }

    public void Set<T>(EntityId entity, T value) where T : struct, IComponentData
    {
        if (!_locations.TryGetValue(entity, out Location location))
            throw new ArgumentException("Entity does not exist", nameof(entity));
        
        if (!location.Archetype.Columns.ContainsKey(typeof(T)))
        {
            RequireNoActiveQuery();
            
            var destination = GetDestination<T>(location.Archetype, add: true);
            location = Move(entity, location, destination);
        }

        location.Archetype.GetColumn<T>().At(location.Row) = value;
    }

    public bool TryGet<T>(EntityId entity, out T value) where T : struct, IComponentData
    {
        if (TryFindColumn<T>(entity, out var column, out int row))
        {
            value = column!.At(row);
            return true;
        }

        value = default;
        return false;
    }

    public ref T GetRef<T>(EntityId entity) where T : struct, IComponentData
    {
        if (TryFindColumn<T>(entity, out var column, out int row))
            return ref column!.At(row);

        throw new KeyNotFoundException($"Entity {entity} has no {typeof(T).Name}");
    }

    public bool Remove<T>(EntityId entity) where T : struct, IComponentData
    {
        if (!_locations.TryGetValue(entity, out Location location) ||
            !location.Archetype.Columns.ContainsKey(typeof(T)))
        {
            return false;
        }
        
        RequireNoActiveQuery();

        var destination = GetDestination<T>(location.Archetype, add: false);
        Move(entity, location, destination);
        return true;
    }
    
    public bool Destroy(EntityId entity)
    {
        if (!_locations.TryGetValue(entity, out Location location))
            return false;
        
        RequireNoActiveQuery();
        
        RemoveRow(location);
        _locations.Remove(entity);
        return true;
    }

    private bool TryFindColumn<T>(EntityId entity, out Column<T>? column, out int row) where T : struct, IComponentData
    {
        if (_locations.TryGetValue(entity, out Location location) &&
            location.Archetype.Columns.TryGetValue(typeof(T), out var found))
        {
            column = (Column<T>)found;
            row = location.Row;
            return true;
        }
        
        column = null;
        row = 0;
        return false;
    }

    private Archetype GetDestination<T>(Archetype source, bool add) where T : struct, IComponentData
    {
        Type componentType = typeof(T);
        var transition = new Transition(source, componentType, add);
        if (_transitions.TryGetValue(transition, out var know))
            return know;

        var columns = new Dictionary<Type, IColumn>();

        foreach (var pair in source.Columns)
        {
            if(pair.Key != componentType)
                columns.Add(pair.Key, pair.Value.CreateEmpty());
        }
        
        if(add)
            columns.Add(componentType, new Column<T>());

        foreach (var archetype in _archetypes)
        {
            if(archetype.Columns.Count != columns.Count)
                continue;

            bool sameTypes = true;

            foreach (var type in columns.Keys)
            {
                if(archetype.Columns.ContainsKey(type))
                    continue;
                
                sameTypes = false;
                break;
            }

            if (sameTypes)
            {
                _transitions.Add(transition, archetype);
                return archetype;
            }
        }

        var created = new Archetype(columns);
        _archetypes.Add(created);
        _transitions.Add(transition, created);
        return created;
    }

    private Location Move(EntityId entity, Location source, Archetype destination)
    {
        int row = destination.Count;
        destination.AppendFrom(entity, source.Archetype, source.Row);
        RemoveRow(source);
        
        var location = new Location(destination, row);
        _locations[entity] = location;
        return location;
    }

    private void RemoveRow(Location location)
    {
        EntityId moved = location.Archetype.SwapRemove(location.Row);

        if (!moved.IsNone)
            _locations[moved] = location;
    }

    private void RequireNoActiveQuery()
    {
        if (_activeQueries != 0)
        {
            throw new InvalidOperationException(
                "Creat, destroy, and component change must run outside query iteration");
        }
    }
    
}