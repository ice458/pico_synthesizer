using System.Windows;

namespace PicoStudio;

public partial class App : Application
{
    public static string DataDir { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PicoStudio");
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Directory.CreateDirectory(DataDir);
        DispatcherUnhandledException += (_, x) =>
        {
            try { File.AppendAllText(Path.Combine(DataDir, "error.log"), $"{DateTime.Now:s} {x.Exception}\n\n"); } catch (IOException) { }
            (MainWindow as MainWindow)?.Fail(x.Exception); x.Handled = MainWindow is MainWindow { IsLoaded: true };
        };
        int si = Array.IndexOf(e.Args, "--script"); MyPatterns.File = si >= 0 ? e.Args[si + 1] + ".patterns.json" : Path.Combine(DataDir, "patterns.json"); // a check never touches the user's own
        var w = new MainWindow(e.Args); MainWindow = w; w.Show();
    }
}
