using System.Reflection;

namespace FactoryEngine.ECS.Systems;

public class SystemGroup
{
    private interface IUpdateEntry
    {
        Type EntryType { get; }

        void Create(ref SystemState state);
        void Update(ref SystemState state);
        void Destroy(ref SystemState state);
    }
    private sealed class SystemEntry<T> : IUpdateEntry where T : ISystem
    {
        public T System;
        private bool _created;

        public Type EntryType => typeof(T);

        public SystemEntry(T system)
        {
            System = system;
        }

        public void Create(ref SystemState state)
        {
            if(_created)
                return;
            
            System.OnCreate(ref state);
            _created = true;
        }

        public void Update(ref SystemState state)
        {
            System.OnUpdate(ref state);
        }

        public void Destroy(ref SystemState state)
        {
            if(!_created)
                return;

            _created = false;
            System.OnDestroy(ref state);
        }
    }
    
    private sealed class GroupEntry : IUpdateEntry
    {
        public SystemGroup Group { get; }

        public Type EntryType => Group.GetType();
        
        public GroupEntry(SystemGroup group)
        {
            Group = group;
        }

        public void Create(ref SystemState state)
        {
            Group.Initialize(ref state);
        }

        public void Update(ref SystemState state)
        {
            Group.Update(ref state);
        }

        public void Destroy(ref SystemState state)
        {
            Group.Shutdown(ref state);
        }
    }
    
    private readonly List<IUpdateEntry> _registered = new();
    private readonly Dictionary<Type, int> _indices = new();
    private IUpdateEntry[] _ordered = Array.Empty<IUpdateEntry>();
    private bool _needsSort;
    private bool _isUpdating;

    public void Add<T>(T system) where T : ISystem
    {
        Register(new SystemEntry<T>(system));
    }
    public void Discover<TDefaultGroup>(Assembly assembly)
        where TDefaultGroup : SystemGroup
    {
        if (_isUpdating)
            throw new InvalidOperationException("Discover systems outside group updates.");

        Type[] candidates = assembly.GetTypes()
            .Where(type =>
                !type.IsAbstract &&
                !type.IsInterface &&
                !type.ContainsGenericParameters)
            .OrderBy(type => type.FullName, StringComparer.Ordinal)
            .ToArray();

        foreach (Type type in candidates)
        {
            if (type == typeof(SystemGroup) ||
                !typeof(SystemGroup).IsAssignableFrom(type) ||
                _indices.ContainsKey(type))
            {
                continue;
            }
            
            Register(new GroupEntry((SystemGroup)CreateInstance(type)));
        }

        foreach (Type type in candidates)
        {
            if (!typeof(ISystem).IsAssignableFrom(type) ||
                typeof(SystemGroup).IsAssignableFrom(type))
            {
                continue;
            }

            Type groupType = type.GetCustomAttribute<UpdateInGroupAttribute>()?.GroupType
                             ?? typeof(TDefaultGroup);

            if (!_indices.TryGetValue(groupType, out int index) ||
                _registered[index] is not GroupEntry entry)
            {
                throw new InvalidOperationException(
                    $"Cannot register {type.Name}. Group {groupType.Name} was not discovered.");
            }
            if(entry.Group._indices.ContainsKey(type))
                continue;
            
            object system = CreateInstance(type);
            Type entryType = typeof(SystemEntry<>).MakeGenericType(type);

            var systemEntry = (IUpdateEntry)Activator.CreateInstance(
                entryType, new[] { system })!;

            entry.Group.Register(systemEntry);
        }
    }
    
    public ref T Get<T>() where T : ISystem
    {
        if(!_indices.TryGetValue(typeof(T),out int index) || _registered[index] is not SystemEntry<T> entry)
            throw new InvalidOperationException($"{typeof(T).Name} is not registered.");
        
        return ref entry.System;
    }
    
    public TGroup GetGroup<TGroup>() where TGroup : SystemGroup
    {
        if(!_indices.TryGetValue(typeof(TGroup), out int index)|| _registered[index] is not GroupEntry entry)
            throw new InvalidOperationException($"Group {typeof(TGroup).Name} is not registered.");

        return (TGroup)entry.Group;
    }

    private bool _initialized;

    public void Initialize(ref SystemState state)
    {
        if(_initialized)
            return;
        
        if(_needsSort)
            Sort();

        _isUpdating = true;

        try
        {
            foreach (IUpdateEntry entry in _ordered)
            {
                entry.Create(ref state);
            }

            _initialized = true;
        }
        finally
        {
            _isUpdating = false;
        }
    }


    public virtual void Update(ref SystemState state)
    {
        if(_isUpdating)
            throw new InvalidOperationException($"This system group is already updating.");

        Initialize(ref state);
        
        _isUpdating = true;

        try
        {
            foreach (IUpdateEntry entry in _ordered)
            {
                entry.Update(ref state);
            }
        }
        finally
        {
            _isUpdating = false;
        }
    }


    public void Shutdown(ref SystemState state)
    {
        if (_isUpdating)
        {
            throw new InvalidOperationException($"Shut down groups outside group updates.");
        }

        for (int i = _ordered.Length; i >= 0; i--)
        {
            _ordered[i].Destroy(ref state);

            _initialized = false;
        }
    }
    
    private void Register(IUpdateEntry entry)
    {
        if (_isUpdating)
            throw new InvalidOperationException("Register system outside system updates.");
        
        Type type = entry.EntryType;
        if (_indices.ContainsKey(type))
            throw new InvalidOperationException($"{type.Name} is already in this group.");
        
        _registered.EnsureCapacity(_registered.Count + 1);
        _indices.Add(type, _registered.Count);
        _registered.Add(entry);
        _needsSort = true;
    }

    /*
    private static object CreateInstance(Type type, object[] services)
    {
        ConstructorInfo[] constructors = type.GetConstructors();
        
        if(type.IsValueType && constructors.Length == 0)
            return Activator.CreateInstance(type)!;

        if (constructors.Length != 1)
            throw new InvalidOperationException( $"{type.Name} must have exactly one public constructor for automatic discovery.");

        ConstructorInfo constructor = constructors[0];
        ParameterInfo[] parameters = constructor.GetParameters();
        var arguments = new object[parameters.Length];

        for (int i = 0; i < parameters.Length; i++)
        {
            Type parameterType = parameters[i].ParameterType;
            object? match = null;

            foreach (object service in services)
            {
                if(!parameterType.IsInstanceOfType(service))
                    continue;

                if (match is not null)
                {
                    throw new InvalidOperationException(
                        $"Multiple services match {parameterType.Name} for {type.Name}.");
                }

                match = service;
            }

            arguments[i] = match ?? throw new InvalidOperationException(
                               $"No service for {parameterType.Name} was supplied for {type.Name}.");
        }
        return constructor.Invoke(arguments);
    }*/

    private static object CreateInstance(Type type)
    {
        try
        {
            return Activator.CreateInstance(type, nonPublic: true)
                   ?? throw new InvalidOperationException($"Could not create {type.FullName}");
        }
        catch(MissingMethodException exception)
        {
            throw new InvalidOperationException($"{type.FullName} needs a parameterless constructor for discovery",
                exception);
        }
    }

    private void Sort()
    {
        int count = _registered.Count;
        var priority = new int[count];
        var dependents = new List<int>[count];
        var dependecies = new int[count];

        for (int i = 0; i < count; i++)
        {
            Type type = _registered[i].EntryType;
            var order = type.GetCustomAttribute<UpdateOrderAttribute>();

            bool first = order?.OrderFirst == true;
            bool last = order?.OrderLast == true;

            if (first && last)
            {
                throw new InvalidOperationException($"{type.Name} cannot use both OrderFirst and OrderLast.");
            }

            priority[i] = first ? 0 : last ? 2 : 1;
            dependents[i] = new List<int>();
        }

        void AddDependency(int before, int after)
        {
            if (priority[before] > priority[after])
            {
                throw new InvalidOperationException($"This rule placing {_registered[before].EntryType.Name} before " +
                                                    $"{_registered[after].EntryType.Name} conflicts with orderfirst or OrderLast");
            }
            
            dependents[before].Add(after);
            dependecies[after]++;
        }

        for (int i = 0; i < count; i++)
        {
            Type type = _registered[i].EntryType;

            foreach (var attribute in type.GetCustomAttributes<UpdateBeforeAttribute>())
            {
                if(_indices.TryGetValue(attribute.Target, out int target))
                    AddDependency(i,target);
            }

            foreach (var attribute in type.GetCustomAttributes<UpdateAfterAttribute>())
            {
                if(_indices.TryGetValue(attribute.Target, out int target))
                    AddDependency(target,i);
            }
        }

        var ready = new PriorityQueue<int, (int Priority, int RegisterationIndex)>();
        for (int i = 0; i < count; i++)
        {
            if(dependecies[i]==0)
                ready.Enqueue(i,(priority[i],i));
        }

        var ordered = new IUpdateEntry[count];
        int written = 0;

        while (ready.TryDequeue(out int index, out _))
        {
            ordered[written++] = _registered[index];

            foreach (int dependent in dependents[index])
            {
                dependecies[dependent]--;
                
                if(dependecies[dependent] == 0)
                    ready.Enqueue(dependent,(priority[dependent],dependent));
            }
        }

        if (written != count)
            throw new InvalidOperationException("System update order contains a cycle.");
        
        _ordered = ordered;
        _needsSort = false;
    }
    
}