namespace PianoTiles.App;

internal static class Program
{
    /// <summary>Composition root: ghép Core + Data + giao diện WinForms.</summary>
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using AppServices services = AppServices.Create(AppContext.BaseDirectory);
        Application.Run(new FrmMain(services));
    }
}
