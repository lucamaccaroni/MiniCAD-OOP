namespace MiniCAD_OOP.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var controller = EditorComposition.CreaController();

        Application.Run(new MainForm(controller));
    }
}
