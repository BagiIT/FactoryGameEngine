using System.Text.Json;
using System.Text.Json.Nodes;

namespace FactorySim.Editor;

internal sealed class PrefabDraft
{
    public string Path { get; }
    
    public string? Original { get; private set; }
    
    public string Text { get; set; }

    public bool Dirty => Original != Text;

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

        Parse();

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
        return Path.GetFileName(path)[..^".prefab.json".Length];
    }

    public void Refresh()
    {
        string[] disk = Directory.Exists(_folder)
            ? Directory.GetFiles(_folder, "*.prefab.json", SearchOption.AllDirectories)
            : [];
        Files = disk.Union(_open.Keys, StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)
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
            draft.Parse();
        }

        foreach (var draft in _open.Values)
        {
            draft.Save();
        }
    }
}