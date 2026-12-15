using System.Runtime.InteropServices;

namespace FactoryEngine.ECS;

public interface IComponentData
{
    
}

public interface IQueryAccess<TSelf> where TSelf : struct, IQueryAccess<TSelf>
{
    static abstract Type ComponentType { get; }
    static abstract TSelf FromColumn(object column, int row);
}

public readonly struct ComponentRef<T> : IQueryAccess<ComponentRef<T>> where T : struct, IComponentData
{
    private readonly List<T> _values;
    private readonly int _row;

    public ComponentRef(List<T> values, int row)
    {
        _values = values;
        _row = row;
    }

    public ref readonly T ValueRO => ref CollectionsMarshal.AsSpan(_values)[_row];
    public ref T ValueRW => ref CollectionsMarshal.AsSpan(_values)[_row];


    static Type IQueryAccess<ComponentRef<T>>.ComponentType => typeof(T);

    static ComponentRef<T> IQueryAccess<ComponentRef<T>>.FromColumn(object column, int row) =>
        new((List<T>)column, row);
}

public readonly struct RefRO<T> : IQueryAccess<RefRO<T>> where T : struct, IComponentData
{
    private readonly List<T> _values;
    private readonly int _row;

    private RefRO(List<T> values, int row)
    {
        _values = values;
        _row = row;
    }

    public ref readonly T ValueRO => ref CollectionsMarshal.AsSpan(_values)[_row];

    static Type IQueryAccess<RefRO<T>>.ComponentType => typeof(T);

    static RefRO<T> IQueryAccess<RefRO<T>>.FromColumn(object column, int row) => new((List<T>)column, row);
}

public readonly struct RefRW<T> : IQueryAccess<RefRW<T>> where T : struct, IComponentData
{
    private readonly List<T> _values;
    private readonly int _row;

    private RefRW(List<T> values, int row)
    {
        _values = values;
        _row = row;
    }

    public ref readonly T ValueRO => ref CollectionsMarshal.AsSpan(_values)[_row];
    public ref T ValueRW => ref CollectionsMarshal.AsSpan(_values)[_row];

    static Type IQueryAccess<RefRW<T>>.ComponentType => typeof(T);

    static RefRW<T> IQueryAccess<RefRW<T>>.FromColumn(object column, int row) => new((List<T>)column, row);
}