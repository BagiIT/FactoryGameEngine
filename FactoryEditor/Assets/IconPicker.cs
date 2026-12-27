using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using Brutal.ImGuiApi;
using Brutal.Numerics;

namespace FactorySim.Editor;

internal sealed class IconPicker
{
    private ImInputString _path = new(4096);

    private string _folder = "";
    private string _error = "";

    private string[] _folders = [];
    private string[] _images = [];

    private string? _selectedPath;
    private string? _lastClickedPath;

    private long _lastClickTime;

    private const double DoubleClickSeconds = 0.35;

    private void Navigate(string path)
    {
        try
        {
            string full = Path.GetFullPath(path);

            var folders = Directory.GetDirectories(full)
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var images = Directory.EnumerateFiles(full)
                .Where(IsImage)
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            _folders = folders;
            _images = images;
            _folder = full;

            _selectedPath = null;
            _lastClickedPath = null;

            _path = new ImInputString(
                Encoding.UTF8.GetByteCount(full) + 4096);

            _path.SetValue(full.AsSpan());

            _error = "";
        }
        catch (Exception exception)
        {
            _error = exception.Message;
        }
    }

    private static bool IsImage(string path)
    {
        return Path.GetExtension(path).ToLowerInvariant()
            is ".png"
            or ".jpg"
            or ".jpeg"
            or ".bmp"
            or ".tga";
    }

    private bool RegisterClick(string path)
    {
        long now = Stopwatch.GetTimestamp();

        bool doubleClick =
            _lastClickedPath == path &&
            Stopwatch.GetElapsedTime(
                _lastClickTime,
                now).TotalSeconds <= DoubleClickSeconds;

        _selectedPath = path;

        _lastClickedPath = doubleClick ? null : path;
        _lastClickTime = now;

        return doubleClick;
    }

    public bool Draw(string assets, JsonObject data)
    {
        string texturesFolder = Path.Combine(
            assets,
            "Textures");

        if (ImGui.Button("Choose image..."u8))
        {
            Navigate(
                Directory.Exists(texturesFolder)
                    ? texturesFolder
                    : assets);

            ImGui.OpenPopup("Select icon"u8);
        }

        ImGui.SetNextWindowSize(
            new float2(700, 500),
            ImGuiCond.Appearing);

        if (!ImGui.BeginPopupModal("Select icon"u8))
            return false;

        try
        {
            DrawNavigation(assets, texturesFolder);

            ImGui.Separator();

            if (_error.Length > 0)
                ImGui.Text(_error);

            // Current selection
            ImGui.Text(
                $"Selected: {Path.GetFileName(_selectedPath) ?? "None"}");

            if (ImGui.Button("Open"u8))
            {
                if (_selectedPath != null)
                {
                    if (Directory.Exists(_selectedPath))
                    {
                        Navigate(_selectedPath);
                    }
                    else
                    {
                        return SelectImage(
                            assets,
                            _selectedPath,
                            data);
                    }
                }
            }

            ImGui.SameLine();

            if (ImGui.Button("Cancel"u8))
            {
                ImGui.CloseCurrentPopup();
                return false;
            }

            ImGui.Separator();

            // Directories
            foreach (string directory in _folders)
            {
                string name = Path.GetFileName(directory);

                bool selected = _selectedPath == directory;

                if (ImGui.Selectable(
                        "[Folder] " + name,
                        selected,
                        ImGuiSelectableFlags.NoAutoClosePopups))
                {
                    if (RegisterClick(directory))
                    {
                        Navigate(directory);
                        return false;
                    }
                }
            }

            // Images
            foreach (string file in _images)
            {
                string name = Path.GetFileName(file);

                bool selected = _selectedPath == file;

                if (ImGui.Selectable(
                        name,
                        selected,
                        ImGuiSelectableFlags.NoAutoClosePopups))
                {
                    if (RegisterClick(file))
                    {
                        return SelectImage(
                            assets,
                            file,
                            data);
                    }
                }
            }
        }
        catch (Exception exception)
        {
            _error = exception.Message;
        }
        finally
        {
            ImGui.EndPopup();
        }

        return false;
    }

    private void DrawNavigation(
        string assets,
        string texturesFolder)
    {
        if (ImGui.Button("Up"u8) && _folder.Length > 0)
        {
            Navigate(
                Path.GetDirectoryName(_folder) ?? _folder);
        }

        ImGui.SameLine();

        if (ImGui.Button("Textures"u8))
        {
            Navigate(texturesFolder);
        }

        ImGui.SameLine();

        if (ImGui.Button("Assets"u8))
        {
            Navigate(assets);
        }

        ImGui.SameLine();

        if (ImGui.Button("Home"u8))
        {
            Navigate(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.UserProfile));
        }

        ImGui.SameLine();

        if (ImGui.Button("Refresh"u8))
        {
            Navigate(_folder);
        }

        ImGui.InputText("##folder"u8, _path);

        ImGui.SameLine();

        if (ImGui.Button("Go"u8))
        {
            Navigate(_path.ToString());
        }
    }

    private static bool SelectImage(
        string assets,
        string file,
        JsonObject data)
    {
        if (!File.Exists(file) || !IsImage(file))
            return false;

        data["Icon"] = Import(assets, file);

        ImGui.CloseCurrentPopup();

        return true;
    }

    internal static string Import(
        string assets,
        string path)
    {
        if (!File.Exists(path) || !IsImage(path))
        {
            throw new InvalidDataException(
                "Choose a PNG, JPEG, BMP or TGA file.");
        }

        string relative = Path.GetRelativePath(
            assets,
            path);

        bool outsideProject =
            Path.IsPathRooted(relative) ||
            relative.StartsWith(
                ".." + Path.DirectorySeparatorChar);

        if (outsideProject)
        {
            string folder = Path.Combine(
                assets,
                "Textures",
                "Items");

            Directory.CreateDirectory(folder);

            string destination = Path.Combine(
                folder,
                Path.GetFileName(path));

            if (File.Exists(destination))
            {
                destination = Path.Combine(
                    folder,
                    $"{Guid.NewGuid():N}{Path.GetExtension(path)}");
            }

            File.Copy(path, destination);

            relative = Path.GetRelativePath(
                assets,
                destination);
        }

        return relative.Replace('\\', '/');
    }
}