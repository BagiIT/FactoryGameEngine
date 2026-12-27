using System.Text.Json;

namespace FactorySim.Editor;

internal sealed class EditorProject
{
    public string Name { get; }
    public string Root { get; }
    public string Assets { get; }
    
    public PrefabDatabase Prefabs { get; }
    
    private EditorProject(string name, string root, string assets, string folder)
    {
        Name = name;
        Root = root;
        Assets = assets;
        Prefabs = new PrefabDatabase(folder);
    }

    public static EditorProject Open(string director)
    {
        string root = Path.GetFullPath(director);
        var files = Directory.GetFiles(root, "*.project");

        if (files.Length != 1)
            throw new InvalidDataException("Chose the game folder contating one .project file");

        using var document = JsonDocument.Parse(File.ReadAllText(files[0]));
        var settings = document.RootElement;

        string Read(string key)
        {
            string? value = settings.GetProperty(key).GetString();

            return !string.IsNullOrWhiteSpace(value) ? value : throw new InvalidDataException($"Missing {key}.");
        }

        string Resolve(string key)
        {
            string path = Read(key);

            if (Path.IsPathRooted(path))
                throw new InvalidDataException($"{key} must be relative.");
            
            string full = Path.GetFullPath(path,root);
            RequireChild(root, full);
            return full;
        }

        if (settings.GetProperty("FormatVersion"u8).GetInt32() != 1)
            throw new InvalidDataException("Unsuppoerted project format.");

        string assets = Resolve("AssetsDirectory");
        string prefabs = Resolve("PrefabDirectory");

        RequireChild(assets, prefabs);
        if (!File.Exists(Resolve("GameProject")) || !Directory.Exists(assets))
            throw new InvalidDataException("Missing game project or Assets directory");

        return new EditorProject(Read("Name"), root,assets, prefabs);
    }

    private static void RequireChild(string parent, string path)
    {
        string relative = Path.GetRelativePath(parent, path);
        if (relative is "." or ".." || Path.IsPathRooted(relative) ||
            relative.StartsWith(".." + Path.DirectorySeparatorChar))
            throw new InvalidDataException($"Expected a path inside {parent}.");
    }
}