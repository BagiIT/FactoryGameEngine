namespace FactorySim.Editor;

internal interface IEditorPanel
{
    string Title { get; }
    bool Visible { get; set; }
    void Draw(EditorContext context);
}