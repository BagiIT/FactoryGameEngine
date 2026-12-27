using System.Reflection;
using System.Text.Json.Nodes;
using Brutal.Numerics;

namespace FactoryEngine;

public static class PrefabSerialization
{
    private const int MaxNesting = 12;

    public static IEnumerable<FieldInfo> GetFields(Type type) =>
        type.GetFields(BindingFlags.Instance | BindingFlags.Public).Where(field =>
            !field.IsInitOnly && !field.IsDefined(typeof(NonSerializedAttribute), false));
    
    public static bool IsNestedType(Type type) =>
    !type.IsPrimitive && !type.IsEnum && !type.IsArray && !type.IsAbstract && !type.IsGenericType && !type.IsByRefLike
    && type.Assembly != typeof(object).Assembly && !typeof(Delegate).IsAssignableFrom(type)&&
    type.IsDefined(typeof(SerializableAttribute), false);

    public static JsonObject CreateComponentData(Type componentType)
    {
        if(!componentType.IsValueType || componentType.ContainsGenericParameters || !typeof(IComponentData).IsAssignableFrom(componentType))
        {
            throw new ArgumentException("Expected a concrete ECS component struct.", nameof(componentType));
        }

        return CreateObject(componentType, new HashSet<Type>());
    }
    
    public static JsonObject? CreateNestedData(Type type) =>
        IsNestedType(type) ? CreateObject(type, new HashSet<Type>()) : null;
    
    // Keep existing keys, including unknown keys and explicit nulls.
    public static bool AddMissingFields(JsonObject data, JsonObject defaults)
    {
        bool changed = false;
        foreach (var (name, value) in defaults)
        {
            if (!data.TryGetPropertyValue(name, out var existing))
            {
                data[name] = value?.DeepClone();
                changed = true;
            }
            else if (existing is JsonObject child && value is JsonObject childDefaults)
            {
                changed |= AddMissingFields(child, childDefaults);
            }
        }
        return changed;
    }
    
    private static JsonObject CreateObject(Type type, HashSet<Type> path)
    {
        var data = new JsonObject();
        path.Add(type);
        try
        {
            foreach (var field in GetFields(type))
            {
                var value = CreateFieldDefault(field, path);
                if (value != null)
                    data[field.Name] = value;
            }
        }
        finally
        {
            path.Remove(type);
        }

        return data;
    }
    
    private static JsonNode? CreateFieldDefault(FieldInfo field, HashSet<Type> path)
    {
        Type type = field.FieldType;
        var range = field.GetCustomAttribute<RangeAttribute>();
        double min = range?.Min ?? 0;
        double max = range?.Max ?? 0;

        if (type == typeof(float))
        {
            float lower = (float)min;
            float upper = (float)max;
            bool valid = min >= float.MinValue / 2 && max <= float.MaxValue / 2 && lower < upper;
            return JsonValue.Create(valid ? Math.Clamp(0f, lower, upper) : 0f);
        }

        if (type == typeof(int) || type == typeof(byte))
        {
            double lowerLimit = type == typeof(byte) ? 0 : int.MinValue / 2;
            double upperLimit = type == typeof(byte) ? byte.MaxValue : int.MaxValue / 2;
            bool valid = min < max && min >= lowerLimit && max <= upperLimit &&
                         Math.Truncate(min) == min && Math.Truncate(max) == max;
            int value = valid ? Math.Clamp(0, (int)min, (int)max) : 0;
            return type == typeof(byte) ? JsonValue.Create((byte)value) : JsonValue.Create(value);
        }

        if (type == typeof(
                System.Collections.Immutable.ImmutableArray<uint>))
        {
            return new JsonArray();
        }

        
        if (type == typeof(uint)) return JsonValue.Create(0u);
        if (type == typeof(double)) return JsonValue.Create(0d);
        if (type == typeof(bool)) return JsonValue.Create(false);
        if (type == typeof(string)) return JsonValue.Create(string.Empty);
        if (type.IsEnum) return JsonValue.Create(Enum.GetNames(type).FirstOrDefault() ?? string.Empty);
        if (type == typeof(int2)) return new JsonObject { ["X"] = 0, ["Y"] = 0 };
        if (type == typeof(float2) || type == typeof(float3) || type == typeof(float4))
        {
            var vector = new JsonObject { ["X"] = 0f, ["Y"] = 0f };
            if (type != typeof(float2)) vector["Z"] = 0f;
            if (type == typeof(float4)) vector["W"] = 0f;
            return vector;
        }

        if (!IsNestedType(type) || path.Count > MaxNesting || path.Contains(type)) return null;

        var nested = CreateObject(type, path);
        return nested.Count == 0 ? null : nested;
    }
}