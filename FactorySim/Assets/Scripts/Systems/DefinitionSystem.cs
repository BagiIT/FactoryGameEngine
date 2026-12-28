using FactoryEngine;

namespace FactorySim;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateOrder(OrderFirst = true)]
[UpdateBefore(typeof(ConstructionSystem))]
public sealed class DefinitionSystem : SystemBase
{
    public AssetRegistry Assets { get; private set; } = null!;

    private ItemDefinition?[] _items = [];
    private RecipeDefinition?[] _recipes = [];

    public ItemDefinition Item(uint id)
    {
        return Find(_items, id);
    }
    
    public bool TryGetItem(uint id, out ItemDefinition item)
    {
        if (id > 0 &&
            id < _items.Length &&
            _items[id] is { } definition)
        {
            item = definition;
            return true;
        }

        item = null!;
        return false;
    }

    public RecipeDefinition Recipe(uint id)
    {
        return Find(_recipes, id);
    }

    private static T Find<T>(T?[] table, uint id) where T : DataAsset
    {
        if (id < table.Length && table[id] is T value)
        {
            return value;
        }

        throw new InvalidDataException($"Unknown {typeof(T).Name} ID {id}.");
    }

    private T?[] Index<T>(Func<T, uint> key) where T : DataAsset
    {
        var entries = Assets.GetAll<T>().ToArray();

        uint max = entries.Select(key).DefaultIfEmpty(0u).Max();

        if (max > 1_000_000)
        {
            throw new InvalidDataException($"Use small numeric IDs for {typeof(T).Name}");
        }

        var table = new T?[max + 1];
        foreach (var entry in entries)
        {
            uint id = key(entry);
            if (id == 0 || table[id] != null)
                throw new InvalidDataException($"Invalid or duplicate ID {id} on {entry.Name}");

            table[id] = entry;
        }

        return table;
    }

    public override void OnCreate(ref SystemState state)
    {
        EntityWorld world = state.World;
        var templates = state.RootSystems.Get<PrefabBakingSystem>().Registry.Templates;
        string folder = Path.Combine(AppContext.BaseDirectory, "Assets");
        Assets = new AssetRegistry(folder, typeof(Game).Assembly);

        _items = Index<ItemDefinition>(asset => asset.ItemId);
        _recipes = Index<RecipeDefinition>(asset => asset.RecipeId);
        foreach (var recipe in Assets.GetAll<RecipeDefinition>())
        {
            if (recipe.Seconds <= 0 ||
                !float.IsFinite(recipe.Seconds) ||
                recipe.Inputs == null ||
                recipe.Outputs == null ||
                recipe.Outputs.Length == 0)
            {
                throw new InvalidDataException(
                    $"Invalid recipe {recipe.Name}.");
            }

            foreach (var ingredient in recipe.Inputs.Concat(recipe.Outputs))
            {
                _ = Item(ingredient.ItemId);
                if (ingredient.Amount <= 0)
                    throw new InvalidDataException($"Invalid quanitty in {recipe.Name}");
            }
        }

        foreach (var prefab in templates.Values)
        {
            if (world.TryGet<ItemData>(prefab.Id, out _))
                throw new InvalidDataException($"ItemData is generated. Remove it from prefab JSON");

            if (!world.TryGet<Recipes>(prefab.Id, out var list))
            {
                continue;
            }

            if (list.RecipeIds.IsDefault || list.Unlocked > 1)
            {
                throw new InvalidDataException($"Invalid Recipes on {prefab.Id}");
            }

            foreach (uint recipeId in list.RecipeIds)
            {
                _ = Recipe(recipeId);
            }
        }

        var used = new HashSet<Guid>();

        foreach (var item in Assets.GetAll<ItemDefinition>())
        {
            if (item.MaxStack <= 0)
                throw new InvalidDataException($"Invalid stack size on {item.Name}");
            
            if(item.PlacePrefab is not Guid guid)
                continue;

            if (!templates.TryGetValue(guid, out var prefab) || !used.Add(guid))
                throw new InvalidDataException($"Missing or reused prefab {guid} on {item.Name}");

            item.PrefabEntity = prefab;
        }

        // Apply the resolved item identity to the templates.
        foreach (var item in Assets.GetAll<ItemDefinition>())
        {
            if (item.PrefabEntity.IsNone)
                continue;

            world.Set(item.PrefabEntity.Id, new ItemData
            {
                ItemId = item.ItemId
            });
        }
    }


    public override void OnUpdate(ref SystemState state)
    {
        
    }
}