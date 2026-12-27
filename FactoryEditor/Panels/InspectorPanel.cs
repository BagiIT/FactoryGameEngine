using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using FactoryEngine;

namespace FactorySim.Editor;

internal sealed class InspectorPanel : IEditorPanel
{
    public string Title => "Inspector";
    public bool Visible { get; set; } = true;
    private readonly ComponentCatalog _catalog = new();
    private readonly ImInputString _search = new(256);
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private EditorProject? _project;
    private PrefabDraft? _draft;
    private JsonObject? _root;
    private ImInputString _text = new(1);
    private DefinitionFields _fields = new();

    private void EditJson(PrefabDraft draft)
    {
        _root = null;
        _text = new ImInputString(Encoding.UTF8.GetByteCount(draft.Text) + 65536);
        _text.SetValue(draft.Text.AsSpan());
    }

    public void Draw(EditorContext context)
    {
        if (context.Selected is not { } draft || context.Project is not { } project)
        {
            _draft = null;
            ImGui.Text("Select a prefab or definition."u8);
            return;
        }
        if (_project != project)
        {
            _project = project;
            _catalog.Scan(project.Root);
        }
        if (_draft != draft)
        {
            _draft = draft;

            _fields = new DefinitionFields();

            _search.Clear();

            try
            {
                _root = draft.Parse();
            }
            catch (Exception)
            {
                EditJson(draft);
            }
        }
        ImGui.Text(Path.GetRelativePath(project.Root, draft.Path));
        ImGui.Text(draft.Dirty ? "Unsaved changes" : "Saved");
        if (ImGui.Button("Save"u8)) context.Execute(context.Save);
        ImGui.SameLine();
        if (ImGui.Button("Save All"u8)) context.Execute(context.SaveAll);
        if (draft.Original != null)
        {
            ImGui.SameLine();
            if (ImGui.Button("Reload"u8))
            {
                context.Execute(context.ReloadSelected);
                return;
            }
        }
        if (ImGui.Button("Rescan"u8))
        {
            _catalog.Scan(project.Root);

            _fields = new DefinitionFields();
        }
        ImGui.Text(_catalog.Status);
        ImGui.PushID(draft.Path);
        if (_root == null)
        {
            if (ImGui.Button("Show fields"u8))
                context.Execute(() => _root = draft.Parse());
            else if (ImGui.InputTextMultiline("##json"u8, _text, new float2(-1, -1)))
                draft.Text = _text.ToString();
        }
        else if (ImGui.Button("Edit JSON"u8))
        {
            EditJson(draft);
        }
        else if (draft.IsDefinition)
        {
            bool changed = _fields.Draw(
                context,
                _root,
                _catalog);

            if (changed)
            {
                draft.Text = _root.ToJsonString(Options);
            }
        }
        else
        {
            ImGui.SameLine();

            var components = _root["Components"]!.AsArray();
            bool changed = false;
            if (ImGui.Button("Add Missing Fields"u8))
            {
                foreach (var component in components)
                {
                    string type = component!["Type"]!.GetValue<string>();
                    if (_catalog.Defaults.TryGetValue(type, out var defaults))
                        changed |= PrefabSerialization.AddMissingFields(
                            component["Data"]!.AsObject(), defaults);
                }
            }

            changed |= DrawFields(components);
            if (changed) draft.Text = _root.ToJsonString(Options);
        }
        ImGui.PopID();
    }

    private bool DrawFields(JsonArray components)
    {
        bool changed = false;
        int remove = -1;
        for (int i = 0; i < components.Count; i++)
        {
            var item = components[i]!;
            string name = item["Type"]!.GetValue<string>();
            var data = item["Data"]!.AsObject();
            ImGui.PushID(name);
            if (ImGui.CollapsingHeader(name))
            {
                if (!_catalog.Types.TryGetValue(name, out var fields))
                    ImGui.Text("Unknown component. JSON preserved."u8);
                else
                {
                    bool visible = false;
                    foreach (var (key, field) in fields)
                    {
                        if (field?.Drawer == null || field.Error != null || field.Hidden) continue;
                        visible = true;
                        changed |= field.Draw(key, data);
                    }
                    if (!visible) ImGui.Text("No visible fields."u8);
                }
                if (ImGui.Button("Remove Component"u8)) remove = i;
            }
            ImGui.PopID();
        }
        if (remove >= 0)
        {
            components.RemoveAt(remove);
            changed = true;
        }

        ImGui.Separator();
        ImGui.InputText("Search"u8, _search);
        if (ImGui.BeginCombo("Add Component"u8, "Select a type"u8))
        {
            string filter = _search.ToString();
            foreach (string name in _catalog.Types.Keys)
            {
                if (!name.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                    components.Any(c => c!["Type"]!.GetValue<string>() == name)) continue;
                if (!ImGui.Selectable(name)) continue;
                var data = _catalog.Defaults[name].DeepClone();
                components.Add(new JsonObject { ["Type"] = name, ["Data"] = data });
                changed = true;
                _search.Clear();
                break;
            }
            ImGui.EndCombo();
        }
        return changed;
    }
}
