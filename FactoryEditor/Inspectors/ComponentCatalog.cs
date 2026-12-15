using System.Reflection;
using System.Runtime.Loader;
using FactoryEngine;

namespace FactorySim.Editor;

internal sealed class ComponentCatalog
{
    public Dictionary<string, Dictionary<string, Type>> Types { get; }
        = new();

    public string Status { get; private set; } = "";

    public void Scan(string root)
    {
        Types.Clear();

        var context = new AssemblyLoadContext(
            "Prefab inspection",
            isCollectible: true);

        try
        {
            Assembly engine = typeof(IComponentData).Assembly;

            context.Resolving += (_, name) =>
                name.Name == engine.GetName().Name
                    ? engine
                    : null;

            string project = Directory
                .GetFiles(root, "*.csproj")
                .Single();

            string file =
                Path.GetFileNameWithoutExtension(project) + ".dll";

            string? dll = new[] { "Debug", "Release" }
                .Select(configuration => Path.Combine(
                    root,
                    "bin",
                    configuration,
                    "net10.0",
                    file))
                .Where(File.Exists)
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault();

            if (dll == null)
            {
                Status = $"Build {file} and click Rescan.";
                return;
            }

            using var stream = File.OpenRead(dll);

            Assembly game = context.LoadFromStream(stream);

            Console.WriteLine("========== COMPONENT DISCOVERY ==========");

            int engineCount = ScanAssembly(engine);
            int gameCount = ScanAssembly(game);

            Status =
                $"{Types.Count} components | " +
                $"Engine: {engineCount} | Game: {gameCount}";

            Console.WriteLine(Status);
            Console.WriteLine("=========================================");
        }
        catch (Exception exception)
        {
            Types.Clear();

            Status = "Discovery failed. See console.";

            Console.Error.WriteLine(exception);
        }
        finally
        {
            context.Unload();
        }
    }

    private int ScanAssembly(Assembly assembly)
    {
        int count = 0;

        Console.WriteLine($"Scanning {assembly.GetName().Name}");

        foreach (Type type in assembly.GetExportedTypes())
        {
            if (!type.IsValueType)
                continue;

            if (type.IsEnum)
                continue;

            if (type.ContainsGenericParameters)
                continue;

            if (!typeof(IComponentData).IsAssignableFrom(type))
                continue;

            if (Types.ContainsKey(type.Name))
            {
                Console.WriteLine(
                    $"[Skipped] Duplicate component name: {type.FullName}");

                continue;
            }

            var fields = new Dictionary<string, Type>();

            FieldInfo[] componentFields = type.GetFields(
                BindingFlags.Public |
                BindingFlags.Instance);

            foreach (FieldInfo field in componentFields)
            {
                if (field.IsInitOnly)
                    continue;

                if (!IsSupportedField(field.FieldType))
                {
                    Console.WriteLine(
                        $"  [Unsupported field] " +
                        $"{type.Name}.{field.Name} " +
                        $"({field.FieldType.Name})");

                    continue;
                }

                fields.Add(field.Name, field.FieldType);
            }

            Types.Add(type.Name, fields);

            Console.WriteLine(
                $"[Registered] {type.FullName} " +
                $"({fields.Count} editable fields)");

            count++;
        }

        return count;
    }

    private static bool IsSupportedField(Type type)
    {
        return type == typeof(float)
            || type == typeof(int)
            || type == typeof(bool);
    }
}