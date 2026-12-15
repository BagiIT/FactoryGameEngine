using Brutal.ImGuiApi;
using Brutal.Numerics;

namespace FactorySim.Editor;

internal sealed class PrefabBrowserPanel : IEditorPanel
{
    public string Title => "Prefabs";
    public bool Visible { get; set; } = true;

    private readonly ImInputString _name = new(256);
    
    public void Draw(EditorContext context)
    {
        if (context.Project is not { } project)
        {
            ImGui.Text(
                "Choose the game folder containing a .project file."u8);

            if (ImGui.Button("Open Project"u8))
            {
                context.Execute(() => context.Open());
            }

            return;
        }

        var database = project.Prefabs;

        ImGui.Text(
            $"{project.Name}    /    Prefabs    ({database.Files.Length})");

        ImGui.Separator();

        ImGui.InputText("Name"u8, _name);

        if (ImGui.Button("Create Prefab"u8))
        {
            context.Execute(() =>
            {
                context.Selected =
                    database.Create(_name.ToString());

                _name.Clear();

                context.Log("New draft");
            });
        }

        ImGui.SameLine();

        if (ImGui.Button("Refresh"u8))
        {
            context.Execute(database.Refresh);
        }

        ImGui.SameLine();

        if (ImGui.Button("Deselect"u8))
        {
            context.Selected = null;
        }

        ImGui.Separator();

        if (database.Files.Length == 0)
        {
            ImGui.Text(
                "Create your first prefab above."u8);
        }

        int columns = Math.Max(
            1,
            (int)(ImGui.GetContentRegionAvail().X / 138f));

        for (int i = 0; i < database.Files.Length; i++)
        {
            string path = database.Files[i];

            if (i % columns != 0)
                ImGui.SameLine();

            ImGui.PushID(i);

            string label = PrefabDatabase.Label(path);

            if (label.Length > 15)
                label = label[..12] + "...";

            if (database.IsDirty(path))
                label += " *";

            if (ImGui.Button(
                    $"\n\n{label}",
                    new float2(128, 84)))
            {
                context.Execute(() =>
                    context.Selected = database.Open(path));
            }

            var p = ImGui.GetItemRectMin();

            var draw = ImGui.GetWindowDrawList();

            bool selected =
                context.Selected?.Path == path;

            uint color = selected
                ? 0xFF80DE94u
                : 0xFFF7A763u;

            draw.AddRectFilled(
                p + new float2(49, 9),
                p + new float2(79, 37),
                color);

            draw.AddRectFilled(
                p + new float2(58, 9),
                p + new float2(70, 19),
                0xFF413A31u);

            if (selected)
            {
                draw.AddRectFilled(
                    p + new float2(0, 81),
                    p + new float2(128, 84),
                    color);
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(
                    Path.GetRelativePath(
                        project.Root,
                        path));
            }

            ImGui.PopID();
        }
    }
}