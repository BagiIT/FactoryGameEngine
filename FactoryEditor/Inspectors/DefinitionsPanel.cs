using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Brutal.ImGuiApi;

namespace FactorySim.Editor;

internal sealed class DefinitionsPanel : IEditorPanel
{
    public string Title => "Definitions";
    public bool Visible { get; set; } = true;

    private readonly ComponentCatalog _catalog = new();
    private readonly ImInputString _name = new(256);
    private EditorProject? _project;
    private string[] _files = [];
    private string _key = "item";

    private void Refresh(EditorProject project)
    {
        _catalog.Scan(project.Root);
        _files = project.Prefabs.Definitions(project.Assets).ToArray();
    }
    
    public void Draw(EditorContext context)
    {
        if (context.Project is not { } project)
            return;

        if (_project != project)
        {
            _project = project;

            context.Execute(() => Refresh(project));
        }

        if (ImGui.Button("Rescan"u8))
        {
            context.Execute(() => Refresh(project));
        }

        ImGui.Text(_catalog.Status);

        ImGui.Separator();

        ImGui.InputText("Name"u8, _name);

        if (ImGui.BeginCombo("Type"u8, _key))
        {
            foreach (string key in _catalog.Definitions.Keys)
            {
                if (ImGui.Selectable(key))
                    _key = key;
            }

            ImGui.EndCombo();
        }

        if (ImGui.Button("Create definition"u8))
        {
            context.Execute(() => Create(context, project));
        }

        ImGui.Separator();

        foreach (string path in _files)
        {
            string label = Path.GetRelativePath(
                project.Assets,
                path);

            if (project.Prefabs.IsDirty(path))
                label += " *";

            if (ImGui.Selectable(label))
            {
                context.Execute(() =>
                {
                    context.Selected = project.Prefabs.Open(path);
                });
            }
        }
    }
    
    private void Create(
        EditorContext context,
        EditorProject project)
    {
        string name = _name.ToString().Trim();

        if (name.Length == 0 ||
            name is "." or ".." ||
            name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            throw new InvalidDataException(
                "Enter a valid filename.");
        }

        if (!_catalog.Definitions.TryGetValue(
                _key,
                out Type? type))
        {
            throw new InvalidDataException(
                "Build the game and rescan.");
        }

        string folder = _key switch
        {
            "item" => "Items",
            "recipe" => "Recipes",
            _ => "Definitions"
        };

        string path = Path.Combine(
            project.Assets,
            folder,
            name + ".asset.json");

        var options = new JsonSerializerOptions
        {
            IncludeFields = true,

            Converters =
            {
                new JsonStringEnumConverter()
            }
        };

        object? instance = Activator.CreateInstance(type);

        JsonObject data = JsonSerializer.SerializeToNode(
            instance,
            type,
            options)!.AsObject();

        if (_key == "recipe")
        {
            data["Inputs"] = new JsonArray();
            data["Outputs"] = new JsonArray();
            data["Seconds"] = 1f;
        }

        var root = new JsonObject
        {
            ["Id"] = Guid.NewGuid().ToString(),

            ["Name"] = name,

            ["Type"] = _key,

            ["Data"] = data
        };

        context.Selected = project.Prefabs.CreateDefinition(
            path,
            root);

        _files = project.Prefabs
            .Definitions(project.Assets)
            .ToArray();

        _name.Clear();
    }
}