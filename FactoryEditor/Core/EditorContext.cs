using Brutal.ImGuiApi;

namespace FactorySim.Editor;

internal sealed class EditorContext
{
    private readonly ImInputString _projectPath = new(4096);
    private bool _showOpenProject;
    private Action? _confirmedAction;
    private bool _offerSAve;
    private string _confirmationText = "";
    
    public EditorProject? Project { get; private set; }
    public PrefabDraft? Selected { get; set; }
    public string Status { get; private set; } = "Open a game project";

    public void Execute(Action action)
    {
        try
        {
            action();
        }
        catch (Exception e)
        {
            Status = e.Message;
            Console.Error.WriteLine(e);
        }
    }

    public void Log(string text)
    {
        Status = text;
        Console.WriteLine(text);
    }

    public void Open(string? directory = null)
    {
        if (directory == null)
        {
            string initialPath = Project?.Root ?? Directory.GetCurrentDirectory();
            _projectPath.SetValue(initialPath.AsSpan());
            _showOpenProject = true;
            return;
        }

        var next = EditorProject.Open(directory);
        Close(() =>
        {
            Project = next;
            Log($"Opened {next.Name}");
        });
    }

    public void Save()
    {
        if (Selected == null)
            return;
        
        Selected.Save();
        Log($"Saved {PrefabDatabase.Label(Selected.Path)}");
    }

    public void SaveAll()
    {
        Project?.Prefabs.SaveAll();
        Log("All prefabs saved;");
    }

    public void Close(Action? afterCLose =null)
    {
        void CloseProject()
        {
            Project = null;
            Selected = null;
            Log("Project closed");
            afterCLose?.Invoke();
        }
        if (Project?.Prefabs.Dirty == true)
            Confirm("Save changes before closing the project?", CloseProject, offerSave: true);
        else
            CloseProject();
    }

    public void ReloadSelected()
    {
        if (Project is not { } project || Selected is not { Original: not null } draft)
        {
            return;
        }

        void Reload() => Selected = project.Prefabs.Open(draft.Path, reload: true);
        if (draft.Dirty)
            Confirm("Discard local changes and reload this prefab?",Reload);
        else
            Reload();
    }

    public void Confirm(string text, Action action, bool offerSave = false)
    {
        if(_confirmedAction != null)return;

        _confirmationText = text;
        _offerSAve = offerSave;
        _confirmedAction = action;
    }

    public void DrawDialogs()
    {
        if (_showOpenProject)
        {
            ImGui.OpenPopup("Open Project"u8);
            _showOpenProject = false;
        }

        if (ImGui.BeginPopupModal("Open Project"u8))
        {
            ImGui.Text("Enter the folder containing the .project file"u8);
            ImGui.InputText("Folder"u8, _projectPath);
            
            if (ImGui.Button("Open"u8))
            {
                ImGui.CloseCurrentPopup();
                Execute(() => Open(_projectPath.ToString().Trim().Trim('"')));
            }

            ImGui.SameLine();
            if (ImGui.Button("Cancel"u8))
                ImGui.CloseCurrentPopup();

            ImGui.EndPopup();
        }
        
        if(_confirmedAction == null)return;
        
        if(!ImGui.IsPopupOpen("Unsaved Changes"u8))
            ImGui.OpenPopup("Unsaved Changes"u8);
        
        if(!ImGui.BeginPopupModal("Unsaved Changes"u8))return;
        
        ImGui.Text(_confirmationText);
        if (_offerSAve)
        {
            if (ImGui.Button("Save"u8))
                CompleteConfirmation(save: true);
            
            ImGui.SameLine();
        }

        if (ImGui.Button("Discard"u8))
        {
            CompleteConfirmation(save: false);
        }
        
        ImGui.SameLine();
        if (ImGui.Button("Cancle"u8))
        {
            _confirmedAction = null;
            ImGui.CloseCurrentPopup();
        }
        
        ImGui.EndPopup();
    }

    private void CompleteConfirmation(bool save)
    {
        var action = _confirmedAction;
        _confirmedAction = null;
        ImGui.CloseCurrentPopup();
        Execute(() =>
        {
            if(save)SaveAll();
            action();
        });
    }
}