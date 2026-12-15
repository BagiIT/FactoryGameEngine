using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Brutal.ImGuiApi;
using Brutal.Numerics;

namespace FactorySim.Editor;

internal sealed class InspectorPanel :IEditorPanel
{
    public string Title => "Inspector";

    public bool Visible { get; set; } = true;
    
    private readonly ComponentCatalog _catalog = new();

    private readonly ImInputString _search = new(128);

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true
    };

    private EditorProject? _project;

    private PrefabDraft? _draft;

    private JsonObject? _root;

    private ImInputString _text = new(1);

    private bool _raw;
    
    //private readonly ImInputString _component = new(256);

    private void Load(PrefabDraft draft)
    {
        _draft = draft;

        _text = new ImInputString(Encoding.UTF8.GetByteCount(draft.Text) + 65536);
        _text.SetValue(draft.Text.AsSpan());

        try
        {
            _root = draft.Parse();
        }
        catch (Exception e)
        {
            _root = null;
            Console.Error.WriteLine(e.Message);
        }

        _raw = _root == null;
    }
    
    public void Draw(EditorContext context)
    {
        if (context.Selected is not { } draft ||
            context.Project is not { } project)
        {
            _draft = null;
            _project = null;

            ImGui.Text( "Select a prefab."u8);

            return;
        }

        if (_project != project)
        {
            _project = project;
            _catalog.Scan(project.Root);
        }

        if (_draft != draft)
        {
            Load(draft);
        }
        
        ImGui.Text(Path.GetRelativePath(project.Root, draft.Path));

        ImGui.Text(draft.Dirty
                ? "Unsaved changes"
                : "Saved");

        if (ImGui.Button("Save"u8))
        {
            context.Execute(context.Save);
        }

        ImGui.SameLine();

        if (ImGui.Button("Save All"u8))
        {
            context.Execute(context.SaveAll);
        }

        if (draft.Original != null)
        {
            ImGui.SameLine();

            if (ImGui.Button("Reload"u8))
            {
                if (!draft.Dirty ||
                    MessageBox.Show(
                        "Discard local changes?",
                        "Reload",
                        MessageBoxButtons.YesNo)
                    == DialogResult.Yes)
                {
                    context.Execute(() =>
                        context.Selected =
                            project.Prefabs.Open(
                                draft.Path,
                                true));
                }

                return;
            }
        }

        ImGui.Separator();

        if (ImGui.Button("Rescan"u8))
        {
            _catalog.Scan(project.Root);
        }
        
        ImGui.SameLine();
        
        ImGui.Text(_catalog.Status);
        
        ImGui.Separator();

        if (_raw)
        {
            if (ImGui.Button("Show fields"u8))
            {
                context.Execute(() =>
                {
                    _root = draft.Parse();
                    _raw = false;
                });
            }

            var size = ImGui.GetContentRegionAvail();
            if (ImGui.InputTextMultiline($"##json{draft.Path}",
                    _text,
                    new float2(Math.Max(100, size.X - 4),
                        Math.Max(120, size.Y - 8))))
            {
                draft.Text = _text.ToString();
            }
            return;
        }

        if (ImGui.Button("Edit JSON"u8))
        {
            Load(draft);

            _raw = true;

            return;
        }

        ImGui.PushID(draft.Path);

        try
        {
            DrawFields(draft);
        }
        finally
        {
            ImGui.PopID();
        }
    }

    private void DrawFields(PrefabDraft draft)
    {
        var components =
            _root!["Components"]!.AsArray();

        bool changed = false;

        int remove = -1;

        for (int i = 0; i < components.Count; i++)
        {
            var item = components[i]!.AsObject();

            string name =
                item["Type"]!.GetValue<string>();

            var data = item["Data"]!.AsObject();

            ImGui.PushID(i);

            if (ImGui.CollapsingHeader(name))
            {
                if (_catalog.Types.TryGetValue(
                        name,
                        out var fields))
                {
                    if (fields.Count == 0)
                    {
                        ImGui.Text("Tag component"u8);
                    }

                    foreach (var (field, type) in fields)
                    {
                        changed |= DrawField(
                            data,
                            field,
                            type);
                    }
                }
                else
                {
                    ImGui.Text(
                        "Use Edit JSON for this component."u8);
                }

                if (ImGui.Button("Remove Component"u8))
                {
                    remove = i;
                }
            }

            ImGui.PopID();
        }

        // Remove after iteration.
        if (remove >= 0)
        {
            components.RemoveAt(remove);

            changed = true;
        }

        ImGui.Separator();

        ImGui.InputText("Search"u8, _search);

        if (ImGui.BeginCombo(
                "Add Component"u8,
                "Select a type"u8))
        {
            string filter = _search.ToString();

            foreach (var (name, fields) in _catalog.Types)
            {
                // Filter by search and prevent duplicates.
                if (!name.Contains(
                        filter,
                        StringComparison.OrdinalIgnoreCase) ||
                    components.Any(component =>
                        component!["Type"]!
                            .GetValue<string>() == name))
                {
                    continue;
                }

                if (!ImGui.Selectable(name))
                    continue;

                var data = new JsonObject();

                // Create initial component values.
                foreach (var (field, type) in fields)
                {
                    if (type == typeof(bool))
                    {
                        data[field] = false;
                    }
                    else if (type == typeof(float))
                    {
                        data[field] = 0f;
                    }
                    else
                    {
                        data[field] = 0;
                    }
                }

                components.Add(new JsonObject
                {
                    ["Type"] = name,
                    ["Data"] = data
                });

                changed = true;

                _search.Clear();

                break;
            }

            ImGui.EndCombo();
        }

        // Only serialize when something actually changes.
        if (changed)
        {
            draft.Text = _root.ToJsonString(Options);
        }
    }

    private static bool DrawField(
        JsonObject data,
        string name,
        Type type)
    {
        bool missing = !data.TryGetPropertyValue(
            name,
            out var node);

        var value = node as JsonValue;

        // Float fields.
        if (type == typeof(float))
        {
            float number = 0f;

            if (missing ||
                (value != null &&
                 value.TryGetValue(out number)))
            {
                if (!ImGui.DragFloat(
                        name,
                        ref number,
                        0.01f) ||
                    !float.IsFinite(number))
                {
                    return false;
                }

                data[name] = number;

                return true;
            }
        }

        // Integer fields.
        else if (type == typeof(int))
        {
            int number = 0;

            if (missing ||
                (value != null &&
                 value.TryGetValue(out number)))
            {
                if (!ImGui.InputInt(
                        name,
                        ref number))
                {
                    return false;
                }

                data[name] = number;

                return true;
            }
        }

        // Boolean fields.
        else if (type == typeof(bool))
        {
            bool flag = false;

            if (missing ||
                (value != null &&
                 value.TryGetValue(out flag)))
            {
                if (!ImGui.Checkbox(
                        name,
                        ref flag))
                {
                    return false;
                }

                data[name] = flag;

                return true;
            }
        }

        ImGui.Text(
            $"{name} has an incompatible value. Use Edit JSON.");

        return false;
    }

}