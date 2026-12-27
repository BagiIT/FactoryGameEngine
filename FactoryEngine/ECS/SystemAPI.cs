namespace FactoryEngine;

public struct SystemState
{
    public EntityWorld World { get; }
    public SystemGroup RootSystems { get; }
    
    public float DeltaTime { get; set;}
    
    public SystemState(EntityWorld world, SystemGroup rootSystems, float deltaTime  =0f)
    {
        World = world;
        RootSystems = rootSystems;
        DeltaTime = deltaTime;
    }

    public ref TSystem GetSystem<TGroup, TSystem>() where TGroup : SystemGroup
        where TSystem
        : ISystem
    {
        return ref RootSystems.GetGroup<TGroup>().Get<TSystem>();
    }

    public ref TSystem GetSystem<TSystem>() where TSystem : ISystem
    {
        return ref RootSystems.Get<TSystem>();
    }
}


public static class SystemAPI
{
    public static ComponentQuery<T1, ComponentRow<T1>> Query<T1>(ref SystemState state)
        where T1 : struct, IQueryAccess<T1> =>
        state.World.QueryAccess<T1>();

    public static ComponentQuery<(T1, T2), ComponentRow<T1, T2>>
        Query<T1, T2>(ref SystemState state)
        where T1 : struct, IQueryAccess<T1>
        where T2 : struct, IQueryAccess<T2> =>
        state.World.QueryAccess<T1, T2>();

    public static ComponentQuery<(T1, T2, T3), ComponentRow<T1, T2, T3>>
        Query<T1, T2, T3>(ref SystemState state)
        where T1 : struct, IQueryAccess<T1>
        where T2 : struct, IQueryAccess<T2>
        where T3 : struct, IQueryAccess<T3> =>
        state.World.QueryAccess<T1, T2, T3>();

    public static ComponentQuery<(T1, T2, T3, T4), ComponentRow<T1, T2, T3, T4>>
        Query<T1, T2, T3, T4>(ref SystemState state)
        where T1 : struct, IQueryAccess<T1>
        where T2 : struct, IQueryAccess<T2>
        where T3 : struct, IQueryAccess<T3>
        where T4 : struct, IQueryAccess<T4> =>
        state.World.QueryAccess<T1, T2, T3, T4>();

    public static ComponentQuery<(T1, T2, T3, T4, T5), ComponentRow<T1, T2, T3, T4, T5>>
        Query<T1, T2, T3, T4, T5>(ref SystemState state)
        where T1 : struct, IQueryAccess<T1>
        where T2 : struct, IQueryAccess<T2>
        where T3 : struct, IQueryAccess<T3>
        where T4 : struct, IQueryAccess<T4>
        where T5 : struct, IQueryAccess<T5> =>
        state.World.QueryAccess<T1, T2, T3, T4, T5>();

    public static bool TryGetSingleton<T>(ref SystemState state, out T value) where T : struct, IComponentData
    {
        using var matches = state.World.Query<T>().GetEnumerator();

        if (matches.MoveNext())
        {
            EntityId entity = matches.Current;
            if (!matches.MoveNext())
                return state.World.TryGet<T>(entity, out value);
        }

        value = default;
        return false;
    }
}