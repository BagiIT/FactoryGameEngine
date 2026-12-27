using System.Text.Json;
using System.Text.Json.Nodes;

namespace FactorySim.Editor;

internal sealed class PrefabDraft
{
    public string Path { get; }
    
    public string? Original { get; private set; }
    
    public string Text { get; set; }

    public bool Dirty => Original != Text;
    
    public bool IsDefinition => Path.EndsWith(".asset.json", StringComparison.OrdinalIgnoreCase);

    public PrefabDraft(string path, string? original)
    {
        Path = path;
        Original = original;

        Text = original ?? new JsonObject()
        {
            ["Id"] = Guid.NewGuid().ToString(),
            ["Name"] = PrefabDatabase.Label(path),
            ["Components"] = new JsonArray()
        }.ToJsonString(new JsonSerializerOptions
        {
            WriteIndented = true
        });
    }

    public JsonObject Parse()
    {
        var root = JsonNode.Parse(Text) as JsonObject ?? throw new InvalidDataException("Expected a JSON object.");

        if (string.IsNullOrWhiteSpace(root["Name"]?.GetValue<string>()))
        {
            throw new InvalidDataException("A prefab needs a Name.");
        }
        
        if (IsDefinition)
        {
            if (!Guid.TryParse(root["Id"]?.GetValue<string>(), out var id)
                || id == Guid.Empty)
            {
                throw new InvalidDataException(
                    "A definition requires a valid GUID.");
            }

            if (string.IsNullOrWhiteSpace(
                    root["Type"]?.GetValue<string>()))
            {
                throw new InvalidDataException(
                    "A definition requires a Type.");
            }

            if (root["Data"] is not JsonObject)
            {
                throw new InvalidDataException(
                    "A definition requires a Data object.");
            }

            return root;
        }

        if (root["Components"] is not JsonArray components)
        {
            throw new InvalidDataException("A prefab needs a Component array.");
        }

        var seen = new HashSet<string>();
        foreach (var item in components)
        {
            string? type = item?["Type"]?.GetValue<string>();
            if (string.IsNullOrWhiteSpace(type) || item?["Data"] is not JsonObject)
                throw new InvalidDataException("Each component needs a Type and a Data object.");
            if (!seen.Add(type))
            {
                throw new InvalidDataException($"Duplicate component {type}.");
            }
        }

        return root;
    }

    public void Save()
    {
        if(!Dirty)
            return;

        Validate();

        string folder = System.IO.Path.GetDirectoryName(Path)!;
        
        Directory.CreateDirectory(folder);

        string temp = System.IO.Path.Combine(folder, $"{Guid.NewGuid():N}.tmp");

        try
        {
            File.WriteAllText(temp, Text);
            if (Original != null && File.ReadAllText(Path) != Original)
                throw new IOException($"File changed outside the editor: {Path}." + "Realod before saving");
            File.Move(temp, Path, overwrite: Original != null);
            Original = Text;
        }
        finally
        {
            if(File.Exists(temp))
                File.Delete(temp);
        }
    }
    
    public void Validate()
    {
        JsonObject root = Parse();

        if (!IsDefinition)
            return;

        JsonObject data = root["Data"]!.AsObject();

        static void ValidateId(JsonNode? node)
        {
            if (node?.GetValue<int>() is not (>= 1 and <= 1_000_000))
            {
                throw new InvalidDataException(
                    "IDs must be between 1 and 1,000,000.");
            }
        }

        switch (root["Type"]!.ToString())
        {
            case "item":
            {
                ValidateId(data["ItemId"]);

                if ((data["MaxStack"]?.GetValue<int>() ?? 100) < 1)
                {
                    throw new InvalidDataException(
                        "MaxStack must be positive.");
                }

                if (data["PlacePrefab"] is { } prefab &&
                    !Guid.TryParse(prefab.ToString(), out _))
                {
                    throw new InvalidDataException(
                        "Invalid placement prefab GUID.");
                }

                break;
            }

            case "recipe":
            {
                ValidateId(data["RecipeId"]);

                if (!(data["Seconds"]?.GetValue<float>() > 0))
                {
                    throw new InvalidDataException(
                        "Recipe duration must be positive.");
                }

                if (data["Inputs"] is not JsonArray inputs ||
                    data["Outputs"] is not JsonArray { Count: > 0 } outputs)
                {
                    throw new InvalidDataException(
                        "A recipe requires inputs and at least one output.");
                }

                foreach (var row in inputs.Concat(outputs))
                {
                    ValidateId(row?["ItemId"]);

                    if (!(row?["Amount"]?.GetValue<int>() > 0))
                    {
                        throw new InvalidDataException(
                            "Ingredient amount must be positive.");
                    }
                }

                break;
            }
        }
    }
}

internal sealed class PrefabDatabase
{
    private readonly string _folder;

    private readonly Dictionary<string, PrefabDraft> _open = new(StringComparer.OrdinalIgnoreCase);

    public string[] Files { get; private set; } = [];

    public bool Dirty => _open.Values.Any(draft => draft.Dirty);
    
    public PrefabDatabase(string folder)
    {
        _folder = folder;
        Refresh();
    }

    public static string Label(string path)
    {
        return Path.GetFileNameWithoutExtension(Path.GetFileNameWithoutExtension(path));
    }

    public void Refresh()
    {
        string[] disk = Directory.Exists(_folder) ? Directory.GetFiles( _folder, "*.prefab.json", SearchOption.AllDirectories) : [];

        Files = disk.Union(_open.Keys.Where(path => path.EndsWith(".prefab.json", StringComparison.OrdinalIgnoreCase)), StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public bool IsDirty(string path)
    {
        return _open.TryGetValue(path, out var draft) && draft.Dirty;
    }

    public PrefabDraft Open(string path, bool reload = false)
    {
        if (!reload && _open.TryGetValue(path, out var cached))
        {
            return cached;
        }

        var draft = new PrefabDraft(path, File.ReadAllText(path));

        _open[path] = draft;

        return draft;
    }

    public PrefabDraft Create(string name)
    {
        name = name.Trim();
        if (name.Length == 0 || name is "." or ".." || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new InvalidDataException("Enter a valid prefab name.");
        string path = Path.Combine(_folder, name + ".prefab.json");

        if (File.Exists(path) || _open.ContainsKey(path))
            throw new IOException("That prefab already exists.");

        var draft = new PrefabDraft(path, null);
        
        _open.Add(path,draft);
        Refresh();

        return draft;
    }

    public void SaveAll()
    {
        foreach (var draft in _open.Values.Where(draft => draft.Dirty))
        {
            draft.Validate();
        }

        foreach (var draft in _open.Values)
        {
            draft.Save();
        }

        Refresh();
    }
    
    public IEnumerable<string> Definitions(string assets)
    {
        return Directory
            .EnumerateFiles(
                assets,
                "*.asset.json",
                SearchOption.AllDirectories)
            .Union(_open.Keys.Where(path =>
                path.EndsWith(
                    ".asset.json",
                    StringComparison.OrdinalIgnoreCase)))
            .Order();
    }
    
    public PrefabDraft CreateDefinition(
        string path,
        JsonObject root)
    {
        if (_open.ContainsKey(path) || File.Exists(path))
        {
            throw new IOException(
                "An asset with this name already exists.");
        }

        var draft = new PrefabDraft(path, null)
        {
            Text = root.ToJsonString(
                new JsonSerializerOptions
                {
                    WriteIndented = true
                })
        };

        _open.Add(path, draft);

        return draft;
    }
}