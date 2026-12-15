using System.Runtime.InteropServices;

namespace FactoryEngine.ECS;

public sealed partial class EntityWorld
{
    private interface IColumn
    {
        object Values { get; }
        object GetBoxedValue(int row);

        IColumn CreateEmpty();

        void EnsureCapacity(int capacity);

        void AppendDefault();

        void AppendFrom(IColumn source, int row);

        void SwapRemove(int row);
        
        
    }

    private sealed class Column<T> : IColumn where T : struct, IComponentData
    {
        private readonly List<T> _values = new();
        public object GetBoxedValue(int row) => At(row);
        public object Values => _values;
        
        public ref T At(int row) => ref CollectionsMarshal.AsSpan(_values)[row];

        public IColumn CreateEmpty() => new Column<T>();

        public void EnsureCapacity(int capacity)
        {
            _values.EnsureCapacity(capacity);
        }

        public void AppendDefault() => _values.Add(default);

        public void AppendFrom(IColumn source, int row)
        {
            _values.Add(((Column<T>)source)._values[row]);
        }

        public void SwapRemove(int row)
        {
            int last = _values.Count - 1;
            _values[row] = _values[last];
            _values.RemoveAt(last);
        }

        public Span<T> AsSpan()
        {
            return CollectionsMarshal.AsSpan(_values);
        }

    }

    private sealed class Archetype
    {
        public readonly List<EntityId> Entities = new();
        public readonly Dictionary<Type, IColumn> Columns;

        public int Count => Entities.Count;

        public Archetype(Dictionary<Type, IColumn> columns)
        {
            Columns = columns;
        }

        public Column<T> GetColumn<T>() where T : struct, IComponentData =>
            (Column<T>)Columns[typeof(T)];

        public void AppendFrom(EntityId entity, Archetype source, int sourceRow)
        {
            // Reserve space in every column before changing any row counts.
            int capacity = checked(Count + 1);
            Entities.EnsureCapacity(capacity);

            foreach (IColumn column in Columns.Values)
                column.EnsureCapacity(capacity);

            foreach (var pair in Columns)
            {
                if (source.Columns.TryGetValue(pair.Key, out var sourceColumn))
                    pair.Value.AppendFrom(sourceColumn, sourceRow);
                else
                    pair.Value.AppendDefault();
            }

            Entities.Add(entity);
        }

        // Returns the entity moved into the vacant row, or None for the last row.
        public EntityId SwapRemove(int row)
        {
            int last = Entities.Count - 1;
            EntityId moved = row == last ? EntityId.None : Entities[last];

            Entities[row] = Entities[last];
            Entities.RemoveAt(last);

            foreach (IColumn column in Columns.Values)
                column.SwapRemove(row);

            return moved;
        }
    }
}