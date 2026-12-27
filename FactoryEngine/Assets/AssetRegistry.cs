using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FactoryEngine;

public sealed class AssetRegistry
{
    private readonly Dictionary<Guid, DataAsset> _assets = new();

    private static readonly JsonSerializerOptions Options = new()
    {
        IncludeFields = true,
        AllowDuplicateProperties = false,

        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter() }
    };
    
    private sealed class Document
    {
        public required Guid Id { get; init; }
        public required string Name { get; init; }
        public required string Type { get; init; }
        public required JsonElement Data { get; init; }
    }

    public AssetRegistry(string folder, Assembly game)
    {
        var types = new Dictionary<string, Type>();

        var candidates = typeof(DataAsset)
            .Assembly.GetExportedTypes().Concat(game.GetExportedTypes()).Distinct();

        foreach (var type in candidates)
        {
            if(type.IsAbstract || type.ContainsGenericParameters || !typeof(DataAsset).IsAssignableFrom(type))
                continue;

            var key = type.GetCustomAttribute<AssetTypeAttribute>()?.Key;
            if (string.IsNullOrWhiteSpace(key) || !types.TryAdd(key, type))
                throw new InvalidDataException($"Missing or duplicate asset type on {type}");
            
        }

        foreach (var file in Directory.EnumerateFiles(folder, "*.asset.json", SearchOption.AllDirectories))
        {
            try
            {
                string json = File.ReadAllText(file);
                var document = JsonSerializer.Deserialize<Document>(json, Options);
                if (document == null || document.Id == Guid.Empty || string.IsNullOrWhiteSpace(document.Name) ||
                    document.Data.ValueKind != JsonValueKind.Object)
                    throw new InvalidDataException("Invalid asset header pr Data object");

                if (!types.TryGetValue(document.Type, out var type))
                    throw new InvalidDataException($"Unknown asset type {document.Type}.");

                var asset = (DataAsset)document.Data.Deserialize(type, options: Options)!;
                asset.Id = document.Id;
                asset.Name = document.Name;

                if (!_assets.TryAdd(asset.Id, asset))
                    throw new InvalidDataException($"Duplicate GUID {asset.Id}");
            }
            catch (Exception e)
            {
                throw new InvalidDataException($"{file} - {e.Message}.", e);
            }
        }
    }

    public IEnumerable<T> GetAll<T>() where T : DataAsset
    {
        return _assets.Values.OfType<T>();
    }

    public T Get<T>(Guid id) where T : DataAsset
    {
        if (_assets.TryGetValue(id, out var asset) && asset is T value)
            return value;
        throw new KeyNotFoundException($"Missing {typeof(T).Name} {id}.");
    }
}