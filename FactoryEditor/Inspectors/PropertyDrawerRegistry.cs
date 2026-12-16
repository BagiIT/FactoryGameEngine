using System.Reflection;

namespace FactorySim.Editor;

internal static class PropertyDrawerRegistry
{
    private static readonly Dictionary<Type, Type> Map = new();

    static PropertyDrawerRegistry()
    {
        foreach (var type in typeof(PropertyDrawer).Assembly.GetTypes())
        {
            if (type.IsAbstract || type.ContainsGenericParameters ||
                !typeof(PropertyDrawer).IsAssignableFrom(type)) continue;

            foreach (var attr in type.GetCustomAttributes<CustomPropertyDrawerAttribute>())
            {
                if (!Map.TryAdd(attr.Target, type))
                    throw new InvalidOperationException($"Duplicate drawer for {attr.Target}");
            }
        }
    }

    public static PropertyDrawer? Create(Type type)
    {
        if (!Map.TryGetValue(type, out var drawerType) &&
            !(type.IsEnum && Map.TryGetValue(typeof(Enum), out drawerType)))
            return null;
        
        var drawer = (PropertyDrawer)Activator.CreateInstance(drawerType)!;
        drawer.Configure(type);
        return  drawer;
    }
}