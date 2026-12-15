
using FactorySim.Editor;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var editor = new EditorApplication();

        editor.Run(args.FirstOrDefault());
    }
}