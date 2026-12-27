using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace FactoryEngine;

public sealed class PrefabRegistry : IDisposable
{
    private readonly EntityWorld _world;
    private readonly Dictionary<Guid, Entity> _templates = new();
    
    public IReadOnlyDictionary<Guid, Entity> Templates => _templates;

    public Entity Instantiate(Guid id)
    {
        return _world.Instantiate(_templates[id]);
    }

    public PrefabRegistry(EntityWorld world, Assembly game, string folder)
    {
        _world = world;
        var baker = new PrefabBaker(game);
        string current = folder;
        try
        {
            foreach (var file in Directory.EnumerateFiles(folder, "*.prefab.json", SearchOption.AllDirectories))
            {
                current = file;
                var root = JsonNode.Parse(File.ReadAllText(file),
                    documentOptions: new JsonDocumentOptions { AllowDuplicateProperties = false })?.AsObject();
                if (!Guid.TryParse(root?["Id"]?.GetValue<string>(), out Guid id) || id == Guid.Empty ||
                    _templates.ContainsKey(id))
                    throw new InvalidDataException($"Invalid or duplicate prefab ID {id}.");
                if (string.IsNullOrWhiteSpace(root?["Name"]?.GetValue<string>()) ||
                    root["Components"] is not JsonArray components)
                    throw new InvalidDataException($"Excepted Name or Components.");
                Entity template = baker.Bake(world, components);
                _templates.Add(id, template);
            }
        }
        catch (Exception e)
        {
            Dispose();
            throw new InvalidDataException($"Cannot load {current}. {e.Message}", e);
        }
    }

    public Entity GetPrefab(Guid id)
    {
        return _templates[id];
    }

    public bool TryGetPrefab(Guid id, out Entity prefab)
    {
        return _templates.TryGetValue(id, out prefab);
    }
    
    
    public void Dispose()
    {
        foreach (Entity templatesValue in _templates.Values)
        {
            _world.Destroy(templatesValue.Id);
        }
        
        _templates.Clear();
    }
}