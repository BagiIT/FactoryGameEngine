using System.Reflection;

namespace FactoryEngine;


[UpdateOrder(OrderFirst =  true)]
public sealed class PrefabBakingSystem : SystemBase
{
    private readonly Assembly _assembly;
    private readonly string _folder;

    private PrefabRegistry _registry = null!;
    public PrefabRegistry Registry => _registry;

    public PrefabBakingSystem(Assembly assembly, string folder)
    {
        _assembly = assembly;
        _folder = folder;
    }

    public override void OnCreate(ref SystemState state)
    {
        _registry = new PrefabRegistry(state.World, _assembly, _folder);
        Console.WriteLine($"Baked {_registry.Templates.Count} prefabs");
    }


    public override void OnUpdate(ref SystemState state)
    {
        
    }

    public override void OnDestroy(ref SystemState state)
    {
        _registry?.Dispose();
    }

    public Entity GetPrefab(Guid id)
    {
        return _registry.Templates[id];
    }

    public Entity Instantiate(Guid id)
    {
        return _registry.Instantiate(id);
    }
}