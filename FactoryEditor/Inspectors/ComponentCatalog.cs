using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json.Nodes;
using FactoryEngine;

namespace FactorySim.Editor;

internal sealed class ComponentCatalog
{
    public Dictionary<string, Dictionary<string, InspectorField?>> Types { get; } = new();
    public Dictionary<string, Type> Definitions { get; } = new();
    
    
    public Dictionary<string, JsonObject> Defaults { get; } = new();
    public string Status { get; private set; } = "";

    public void Scan(string root)
    {
        Types.Clear();
        Defaults.Clear();
        Definitions.Clear();
        
        var context = new AssemblyLoadContext("Inspection", isCollectible: true);
        try
        {
            var engine = typeof(IComponentData).Assembly;
            context.Resolving += (_, name) => name.Name == engine.GetName().Name ? engine : null;
            var project = Directory.GetFiles(root, "*.csproj").Single();
            var file = Path.GetFileNameWithoutExtension(project) + ".dll";
            var dll = new[] { "Debug", "Release" }
                .Select(c => Path.Combine(root, "bin", c, "net10.0", file))
                .Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if (dll == null) { Status = $"Build {file} and rescan."; return; }

            using var stream = File.OpenRead(dll);
            var game = context.LoadFromStream(stream);
            foreach (var type in game.GetExportedTypes())
            {
                if(type.IsAbstract || type.ContainsGenericParameters)
                    continue;
                
                if(!typeof(DataAsset).IsAssignableFrom(type))
                    continue;

                var attribute = type.GetCustomAttribute<AssetTypeAttribute>();

                if (attribute == null)
                    continue;

                Definitions.Add(attribute.Key, type);
            }
            var groups = engine.GetExportedTypes()
                .Concat(game.GetExportedTypes())
                .Where(PrefabBaker.CanBake)
                .GroupBy(t => t.Name)
                .OrderBy(g => g.Key);

            foreach (var group in groups)
            {
                if (group.Count() != 1)
                {
                    Console.WriteLine($"Skipping ambiguous name {group.Key}");
                    continue;
                }

                var type = group.Single();
                var fields = PrefabSerialization.GetFields(type).ToDictionary(field => field.Name,
                    field => (InspectorField)new InspectorField(field));
                Types.Add(type.Name, fields);
                Defaults.Add(type.Name,PrefabSerialization.CreateComponentData(type));
            }
            Status = $"{Types.Count} components | " +
                     $"{Definitions.Count} definitions";
        }
        catch (Exception ex)
        {
            Types.Clear();
            Defaults.Clear();
            Definitions.Clear();
            
            Status = "Discovery failed. See console.";
            Console.Error.WriteLine(ex);
        }
        finally { context.Unload(); }
    }
}