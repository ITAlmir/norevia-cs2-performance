using System;
using CS2PerformanceSystem.Logging;

namespace CS2PerformanceSystem
{
    public partial class App : System.Windows.Application
    {
        protected override void OnStartup(System.Windows.StartupEventArgs e)
        {
            AppDomain.CurrentDomain.UnhandledException += (_, ex) =>
            {
                AppLogger.Error("UnhandledException: " + ex.ExceptionObject);
            };

            this.DispatcherUnhandledException += (_, ex) =>
            {
                AppLogger.Error("DispatcherUnhandledException: " + ex.Exception);
                ex.Handled = true;

                System.Windows.MessageBox.Show(
                    "Unexpected error occurred. A log was saved to app.log in AppData.",
                    "Error",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Error);
            };

            AppLogger.Info("App started.");
            base.OnStartup(e);
        }
    }
}