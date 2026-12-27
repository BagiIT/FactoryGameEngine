using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Brutal.ImGuiApi;
using FactoryEngine;

namespace FactorySim.Editor;

internal sealed class DefinitionFields
{
    private readonly Dictionary<FieldInfo, InspectorField> _drawers = new();

    private readonly StringDrawer _name = new();
    private readonly StringDrawer _icon = new();
    private readonly IconPicker _picker = new();

    public bool Draw(EditorContext context, JsonObject root, ComponentCatalog catalog)
    {
        EditorProject project = context.Project!;
        string key = root["Type"]!.GetValue<string>();
        if (!catalog.Definitions.TryGetValue(key, out Type? type))
        {
            ImGui.Text("Unknown definition. Build game and rescan."u8);
            return false;
        }

        JsonObject data = root["Data"]!.AsObject();
        
        ImGui.Text($"Type: {key}");
        ImGui.Text($"GUID: {root["Id"]}");
        
        ImGui.Separator();

        bool changed = _name.Draw("Name", root);

        foreach (FieldInfo field in PrefabSerialization.GetFields(type))
        {
            if(field.IsDefined(typeof(JsonIgnoreAttribute)))
                continue;
            string name = field.Name;

            ImGui.PushID(name);

            try
            {
                if (name == "Icon" &&
                    field.FieldType == typeof(string))
                {
                    changed |= _icon.Draw(name, data);

                    changed |= _picker.Draw(
                        project.Assets,
                        data);

                    ImGui.SameLine();

                    if (ImGui.Button("Clear icon"u8))
                    {
                        data[name] = "";

                        changed = true;
                    }
                }
                else if (name == "PlacePrefab" &&
                         field.FieldType == typeof(Guid?))
                {
                    changed |= DrawPrefab(project, data);
                }
                else if (field.FieldType == typeof(uint))
                {
                    changed |= DrawId(data, name);
                }
                else if (field.FieldType.IsArray &&
                         field.FieldType.GetElementType()?.Name
                         == "Ingredient")
                {
                    changed |= DrawIngredients(data, name);
                }
                else
                {
                    if (!_drawers.TryGetValue(field, out var drawer))
                    {
                        drawer = new InspectorField(field);

                        _drawers[field] = drawer;
                    }

                    changed |= drawer.Draw(name, data);
                }
            }
            catch (Exception exception)
            {
                ImGui.Text(exception.Message);
            }
            finally
            {
                ImGui.PopID();
            }
        }

        return changed;
    }
    
    private static bool DrawId(
        JsonObject data,
        string name)
    {
        int value = data[name]?.GetValue<int>() ?? 0;

        if (!ImGui.InputInt(name, ref value))
            return false;

        data[name] = Math.Clamp(value, 1, 1_000_000);

        return true;
    }

    private static bool DrawIngredients(
        JsonObject data,
        string name)
    {
        ImGui.Separator();

        ImGui.Text(name);

        JsonArray rows =
            data[name] as JsonArray ?? new JsonArray();

        bool changed = false;

        for (int i = 0; i < rows.Count; i++)
        {
            JsonObject row = rows[i]!.AsObject();

            ImGui.PushID(i);

            bool remove;

            try
            {
                ImGui.Text($"Ingredient {i + 1}");

                changed |= DrawId(row, "ItemId");

                int amount =
                    row["Amount"]?.GetValue<int>() ?? 1;

                if (ImGui.InputInt("Amount"u8, ref amount))
                {
                    row["Amount"] = Math.Max(1, amount);

                    changed = true;
                }

                remove = ImGui.Button("Remove"u8);
            }
            finally
            {
                ImGui.PopID();
            }

            if (remove)
            {
                rows.RemoveAt(i);

                changed = true;

                break;
            }
        }

        if (ImGui.Button("Add ingredient"u8))
        {
            if (rows.Parent == null)
                data[name] = rows;

            rows.Add(new JsonObject
            {
                ["ItemId"] = 1,
                ["Amount"] = 1
            });

            changed = true;
        }

        return changed;
    }

    private static bool DrawPrefab(
        EditorProject project,
        JsonObject data)
    {
        string current =
            data["PlacePrefab"]?.ToString() ?? "None";

        if (!ImGui.BeginCombo("PlacePrefab"u8, current))
            return false;

        try
        {
            if (ImGui.Selectable("None"u8))
            {
                data["PlacePrefab"] = null;

                return true;
            }

            foreach (string file in project.Prefabs.Files)
            {
                string label = Path.GetRelativePath(
                    project.Assets,
                    file);

                if (!ImGui.Selectable(label))
                    continue;

                JsonObject prefab = project.Prefabs
                    .Open(file)
                    .Parse();

                Guid id = Guid.Parse(
                    prefab["Id"]!.ToString());

                data["PlacePrefab"] = id.ToString();

                return true;
            }

            return false;
        }
        finally
        {
            ImGui.EndCombo();
        }
    }
    
}