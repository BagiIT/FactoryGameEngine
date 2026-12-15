namespace FactorySim.Editor;

internal sealed class EditorContext
{
    public EditorProject? Project { get; private set; }
    
    public PrefabDraft? Selected { get; set; }

    public string Status { get; private set; } = "Open a game project";

    public void Execute(Action action)
    {
        try
        {
            action();
        }catch(Exception e)
        {
            Status = "Action failed";
            
            Console.Error.WriteLine(e);

            MessageBox.Show(e.Message, "Factory Editor", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
            using var dialog = new FolderBrowserDialog
            {
                Description = "Select the folder containing FactorySim.project",
                UseDescriptionForTitle = true,
                ShowNewFolderButton = false
            };
            if(dialog.ShowDialog() != DialogResult.OK)
                return;

            directory = dialog.SelectedPath;
        }

        var next = EditorProject.Open(directory);
        
        if(!Close())
            return;
        
        next.Prefabs.Refresh();
        Project = next;
        Log($"Opened {next.Name}");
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

    public bool Close()
    {
        if (Project == null)
            return true;

        if (Project.Prefabs.Dirty)
        {
            var choice = MessageBox.Show("Save all changes before closing?", Project.Name,
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
            if (choice == DialogResult.Cancel)
                return false;
            if(choice == DialogResult.Yes)
                SaveAll();
        }

        Selected = null;
        Project = null;
        Log("Project cclosed");
        return true;
    }
}