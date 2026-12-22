
using FactorySim.Editor;

internal static class Program
{
    private static void Main(string[] args)
    {
        var editor = new EditorApplication();

        editor.Run(args.FirstOrDefault());
    }
}