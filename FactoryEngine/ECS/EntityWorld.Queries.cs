using System.Collections;

namespace FactoryEngine;

public sealed partial class EntityWorld
{
    private readonly record struct QueryKey(
        Type First,
        Type? Second = null,
        Type? Third = null,
        Type? Fourth = null,
        Type? Fifth = null);

    private sealed class QueryCacheEntry
    {
        public readonly List<Archetype> Matches = new();
        public int ScannedCount;
    }

    private readonly Dictionary<QueryKey, QueryCacheEntry> _queryCache = new();

    public IEnumerable<EntityId> Query<T>() where T : struct, IComponentData
    {
        foreach (Archetype archetype in Match(new QueryKey(typeof(T))))
        {
            foreach (EntityId entity in archetype.Entities)
                yield return entity;
        }
    }

    public ComponentQuery<ComponentRef<T1>, ComponentRow<ComponentRef<T1>>>
        QueryComponents<T1>()
        where T1 : struct, IComponentData =>
        QueryAccess<ComponentRef<T1>>();

    public ComponentQuery<
        (ComponentRef<T1>, ComponentRef<T2>),
        ComponentRow<ComponentRef<T1>, ComponentRef<T2>>>
        QueryComponents<T1, T2>()
        where T1 : struct, IComponentData
        where T2 : struct, IComponentData =>
        QueryAccess<ComponentRef<T1>, ComponentRef<T2>>();

    public ComponentQuery<
        (ComponentRef<T1>, ComponentRef<T2>, ComponentRef<T3>),
        ComponentRow<ComponentRef<T1>, ComponentRef<T2>, ComponentRef<T3>>>
        QueryComponents<T1, T2, T3>()
        where T1 : struct, IComponentData
        where T2 : struct, IComponentData
        where T3 : struct, IComponentData =>
        QueryAccess<ComponentRef<T1>, ComponentRef<T2>, ComponentRef<T3>>();

    public ComponentQuery<
        (ComponentRef<T1>, ComponentRef<T2>, ComponentRef<T3>, ComponentRef<T4>),
        ComponentRow<ComponentRef<T1>, ComponentRef<T2>, ComponentRef<T3>, ComponentRef<T4>>>
        QueryComponents<T1, T2, T3, T4>()
        where T1 : struct, IComponentData
        where T2 : struct, IComponentData
        where T3 : struct, IComponentData
        where T4 : struct, IComponentData =>
        QueryAccess<ComponentRef<T1>, ComponentRef<T2>, ComponentRef<T3>, ComponentRef<T4>>();

    public ComponentQuery<
        (ComponentRef<T1>, ComponentRef<T2>, ComponentRef<T3>, ComponentRef<T4>, ComponentRef<T5>),
        ComponentRow<
            ComponentRef<T1>, ComponentRef<T2>, ComponentRef<T3>,
            ComponentRef<T4>, ComponentRef<T5>>>
        QueryComponents<T1, T2, T3, T4, T5>()
        where T1 : struct, IComponentData
        where T2 : struct, IComponentData
        where T3 : struct, IComponentData
        where T4 : struct, IComponentData
        where T5 : struct, IComponentData =>
        QueryAccess<
            ComponentRef<T1>, ComponentRef<T2>, ComponentRef<T3>,
            ComponentRef<T4>, ComponentRef<T5>>();

    public ComponentQuery<T1, ComponentRow<T1>> QueryAccess<T1>()
        where T1 : struct, IQueryAccess<T1> =>
        new(GetBatches(new QueryKey(T1.ComponentType)));

    public ComponentQuery<(T1, T2), ComponentRow<T1, T2>> QueryAccess<T1, T2>()
        where T1 : struct, IQueryAccess<T1>
        where T2 : struct, IQueryAccess<T2> =>
        new(GetBatches(new QueryKey(T1.ComponentType, T2.ComponentType)));

    public ComponentQuery<(T1, T2, T3), ComponentRow<T1, T2, T3>>
        QueryAccess<T1, T2, T3>()
        where T1 : struct, IQueryAccess<T1>
        where T2 : struct, IQueryAccess<T2>
        where T3 : struct, IQueryAccess<T3> =>
        new(GetBatches(new QueryKey(
            T1.ComponentType, T2.ComponentType, T3.ComponentType)));

    public ComponentQuery<(T1, T2, T3, T4), ComponentRow<T1, T2, T3, T4>>
        QueryAccess<T1, T2, T3, T4>()
        where T1 : struct, IQueryAccess<T1>
        where T2 : struct, IQueryAccess<T2>
        where T3 : struct, IQueryAccess<T3>
        where T4 : struct, IQueryAccess<T4> =>
        new(GetBatches(new QueryKey(
            T1.ComponentType, T2.ComponentType, T3.ComponentType, T4.ComponentType)));

    public ComponentQuery<(T1, T2, T3, T4, T5), ComponentRow<T1, T2, T3, T4, T5>>
        QueryAccess<T1, T2, T3, T4, T5>()
        where T1 : struct, IQueryAccess<T1>
        where T2 : struct, IQueryAccess<T2>
        where T3 : struct, IQueryAccess<T3>
        where T4 : struct, IQueryAccess<T4>
        where T5 : struct, IQueryAccess<T5> =>
        new(GetBatches(new QueryKey(
            T1.ComponentType, T2.ComponentType, T3.ComponentType,
            T4.ComponentType, T5.ComponentType)));

    private IEnumerable<ComponentQueryBatch> GetBatches(QueryKey key)
    {
        foreach (Archetype archetype in Match(key))
        {
            var columns = archetype.Columns;

            yield return new ComponentQueryBatch(
                archetype.Count,
                columns[key.First].Values,
                key.Second is Type second ? columns[second].Values : null,
                key.Third is Type third ? columns[third].Values : null,
                key.Fourth is Type fourth ? columns[fourth].Values : null,
                key.Fifth is Type fifth ? columns[fifth].Values : null);
        }
    }

    private IEnumerable<Archetype> Match(QueryKey key)
    {
        _activeQueries++;

        try
        {
            if (!_queryCache.TryGetValue(key, out var entry))
            {
                entry = new QueryCacheEntry();
                _queryCache.Add(key, entry);
            }

            // Existing archetypes keep their component sets.
            for (int i = entry.ScannedCount; i < _archetypes.Count; i++)
            {
                Archetype archetype = _archetypes[i];
                var columns = archetype.Columns;

                if (!columns.ContainsKey(typeof(PrefabTag)) &&
                    columns.ContainsKey(key.First) &&
                    (key.Second is null || columns.ContainsKey(key.Second)) &&
                    (key.Third is null || columns.ContainsKey(key.Third)) &&
                    (key.Fourth is null || columns.ContainsKey(key.Fourth)) &&
                    (key.Fifth is null || columns.ContainsKey(key.Fifth)))
                {
                    entry.Matches.Add(archetype);
                }

                entry.ScannedCount = i + 1;
            }

            // Cache empty matches too. They can gain entities later.
            foreach (Archetype archetype in entry.Matches)
            {
                if (archetype.Count > 0)
                    yield return archetype;
            }
        }
        finally
        {
            _activeQueries--;
        }
    }

    public void ForEachComponentBatch<T, TArg>(
        TArg argument,
        ComponentBatchAction<T, TArg> action)
        where T : struct, IComponentData
    {
        foreach (Archetype archetype in Match(new QueryKey(typeof(T))))
        {
            Span<T> components = archetype.GetColumn<T>().AsSpan();
            action(components, argument);
        }
    }
}

public delegate void ComponentBatchAction<T, TArg>(
    Span<T> components,
    TArg argument)
    where T : struct, IComponentData;

public readonly record struct ComponentQueryBatch(
    int Count,
    object First,
    object? Second,
    object? Third,
    object? Fourth,
    object? Fifth);

public interface IComponentRow<TResult> where TResult : struct
{
    static abstract TResult Read(in ComponentQueryBatch batch, int row);
}

public readonly struct ComponentQuery<TResult, TRow> : IEnumerable<TResult>
    where TResult : struct
    where TRow : struct, IComponentRow<TResult>
{
    private readonly IEnumerable<ComponentQueryBatch> _batches;

    internal ComponentQuery(IEnumerable<ComponentQueryBatch> batches)
    {
        _batches = batches;
    }

    public Enumerator GetEnumerator() => new(_batches.GetEnumerator());

    IEnumerator<TResult> IEnumerable<TResult>.GetEnumerator() => GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public struct Enumerator : IEnumerator<TResult>
    {
        private readonly IEnumerator<ComponentQueryBatch> _batches;
        private ComponentQueryBatch _batch;
        private int _row;

        internal Enumerator(IEnumerator<ComponentQueryBatch> batches)
        {
            _batches = batches;
            _batch = default;
            _row = -1;
        }

        public TResult Current => TRow.Read(in _batch, _row);

        object IEnumerator.Current => Current;

        public bool MoveNext()
        {
            if (++_row < _batch.Count)
                return true;

            if (!_batches.MoveNext())
                return false;

            _batch = _batches.Current;
            _row = 0;
            return true;
        }

        public void Dispose() => _batches.Dispose();

        public void Reset() => throw new NotSupportedException();
    }
}

public readonly struct ComponentRow<T1> : IComponentRow<T1>
    where T1 : struct, IQueryAccess<T1>
{
    public static T1 Read(in ComponentQueryBatch batch, int row) =>
        T1.FromColumn(batch.First, row);
}

public readonly struct ComponentRow<T1, T2> : IComponentRow<(T1, T2)>
    where T1 : struct, IQueryAccess<T1>
    where T2 : struct, IQueryAccess<T2>
{
    public static (T1, T2) Read(in ComponentQueryBatch batch, int row) =>
        (T1.FromColumn(batch.First, row),
         T2.FromColumn(batch.Second!, row));
}

public readonly struct ComponentRow<T1, T2, T3> : IComponentRow<(T1, T2, T3)>
    where T1 : struct, IQueryAccess<T1>
    where T2 : struct, IQueryAccess<T2>
    where T3 : struct, IQueryAccess<T3>
{
    public static (T1, T2, T3) Read(in ComponentQueryBatch batch, int row) =>
        (T1.FromColumn(batch.First, row),
         T2.FromColumn(batch.Second!, row),
         T3.FromColumn(batch.Third!, row));
}

public readonly struct ComponentRow<T1, T2, T3, T4> : IComponentRow<(T1, T2, T3, T4)>
    where T1 : struct, IQueryAccess<T1>
    where T2 : struct, IQueryAccess<T2>
    where T3 : struct, IQueryAccess<T3>
    where T4 : struct, IQueryAccess<T4>
{
    public static (T1, T2, T3, T4) Read(in ComponentQueryBatch batch, int row) =>
        (T1.FromColumn(batch.First, row),
         T2.FromColumn(batch.Second!, row),
         T3.FromColumn(batch.Third!, row),
         T4.FromColumn(batch.Fourth!, row));
}

public readonly struct ComponentRow<T1, T2, T3, T4, T5>
    : IComponentRow<(T1, T2, T3, T4, T5)>
    where T1 : struct, IQueryAccess<T1>
    where T2 : struct, IQueryAccess<T2>
    where T3 : struct, IQueryAccess<T3>
    where T4 : struct, IQueryAccess<T4>
    where T5 : struct, IQueryAccess<T5>
{
    public static (T1, T2, T3, T4, T5) Read(in ComponentQueryBatch batch, int row) =>
        (T1.FromColumn(batch.First, row),
         T2.FromColumn(batch.Second!, row),
         T3.FromColumn(batch.Third!, row),
         T4.FromColumn(batch.Fourth!, row),
         T5.FromColumn(batch.Fifth!, row));
}