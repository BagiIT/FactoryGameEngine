using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace FactoryEngine;

public sealed class PrefabBaker
{
    private readonly Dictionary<string, Type> _types;

    public PrefabBaker(Assembly assembly)
    {
        _types = typeof(IComponentData).Assembly.GetExportedTypes()
            .Concat(assembly.GetExportedTypes())
            .Distinct()
            .Where(CanBake)
            .GroupBy(t => t.Name)
            .Where(g => g.Count() == 1)
            .ToDictionary(g => g.Key, g => g.Single());
    }

    public static bool CanBake(Type t)
    {
        return t.IsValueType && !t.ContainsGenericParameters && !t.IsByRefLike &&
               t != typeof(PrefabTag) &&
               typeof(IComponentData).IsAssignableFrom(t) &&
               CanCopy(t);
    }

    private static bool CanCopy(Type t)
    {
        if (t == typeof(System.Collections.Immutable.ImmutableArray<uint>))
        {
            return true;
        }
        
        if (t == typeof(IntPtr) || t == typeof(UIntPtr))
            return false;

        if (t == typeof(string) || t.IsPrimitive || t.IsEnum)
            return true;

        return t.IsValueType && t != typeof(Entity) &&
               t != typeof(EntityId) &&
               t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                   .All(field => CanCopy(field.FieldType));
    }

    public Entity Bake(EntityWorld world, JsonArray components)
    {
        var seen = new HashSet<string>();

        Entity template = world.CreateEntity();

        try
        {
            world.Set(template.Id, new PrefabTag());
            foreach (var item in components)
            {
                if (item?["Type"]?.GetValue<string>() is not string name || item["Data"] is not JsonObject data)
                {
                    throw new InvalidDataException("Expected Type and Data.");
                }

                if (!seen.Add(name))
                    throw new InvalidDataException($"Duplicate component {name}.");
                if (!_types.TryGetValue(name, out Type? type))
                    throw new InvalidDataException($"Unknown, ambiguos or runtime-only component {name}.");

                object value = Activator.CreateInstance(type);

                Apply(value, data, PrefabSerialization.CreateComponentData(type), name);

                typeof(EntityWorld).GetMethod(nameof(EntityWorld.Set))!.MakeGenericMethod(type)
                    .Invoke(world, [template.Id, value]);
            }

            return template;
        }
        catch
        {
            world.Destroy(template.Id);
            throw;
        }
    }

    private static void Apply(object target, JsonObject data, JsonObject schema, string path)
    {
        foreach (var (key,node) in data)
        {
            string fieldPath = $"{path}.{key}";

            FieldInfo? field = target.GetType().GetField(key, BindingFlags.Instance | BindingFlags.Public);

            if (field == null || !schema.ContainsKey(key) || node == null)
                throw new InvalidDataException($"Invalid field or null value at {fieldPath}.");

            Type type = field.FieldType;

            object value;

            if (schema[key] is JsonObject nested)
            {
                value = field.GetValue(target)!;
                Apply(value,node.AsObject(), nested, fieldPath);
            }else if (type.IsEnum)
            {
                string name = node.GetValue<string>();
                if(!Enum.IsDefined(type,name))
                    throw new InvalidDataException($"Invalid {fieldPath} value {name}.");
                
                value = Enum.Parse(type,name);
            }
            else
            {
                value = node.Deserialize(type)!;
            }
            
            field.SetValue(target,value);
        }
    }
}