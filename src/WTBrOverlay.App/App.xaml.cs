using System.Windows;
using WTBrOverlay.Core.Logging;

namespace WTBrOverlay.App;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += (_, args) =>
        {
            Log.Error("Exception non gérée (UI)", args.Exception);
            System.Windows.MessageBox.Show(
                $"Erreur : {args.Exception.Message}\n\nDétails : {Log.FilePath}",
                "WT BR Overlay");
            args.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            Log.Error("Exception non gérée (domaine)", args.ExceptionObject as Exception);

        Log.Info("Démarrage de l'application");
        base.OnStartup(e);
    }
}
