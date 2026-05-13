using System;
using System.Windows;
using Forms = System.Windows.Forms;

namespace CS2PerformanceSystem.Services
{
    public class TrayService : IDisposable
    {
        private Forms.NotifyIcon? trayIcon;

        public void Init(Window window)
        {
            // Load icon from WPF Resource (pack URI)
            var uri = new Uri("pack://application:,,,/Assets/Icons/app.ico", UriKind.Absolute);
            using var stream = System.Windows.Application.GetResourceStream(uri)!.Stream;
            var icon = new System.Drawing.Icon(stream);

            trayIcon = new Forms.NotifyIcon
            {
                Text = "CS2 Performance System",
                Visible = true,
                Icon = icon
            };

            var menu = new Forms.ContextMenuStrip();

            menu.Items.Add("Open", null, (_, __) =>
            {
                window.Dispatcher.Invoke(() =>
                {
                    window.Show();
                    window.WindowState = WindowState.Normal;
                    window.Activate();
                });
            });

            menu.Items.Add("Exit", null, (_, __) =>
            {
                window.Dispatcher.Invoke(() =>
                {
                    if (window is CS2PerformanceSystem.Views.MainWindow mw)
                        mw.RequestExit();
                    else
                        System.Windows.Application.Current.Shutdown();
                });
            });

            trayIcon.ContextMenuStrip = menu;

            trayIcon.DoubleClick += (_, __) =>
            {
                window.Dispatcher.Invoke(() =>
                {
                    window.Show();
                    window.WindowState = WindowState.Normal;
                    window.Activate();
                });
            };
        }

        public void Dispose()
        {
            if (trayIcon != null)
            {
                trayIcon.Visible = false;
                trayIcon.Dispose();
                trayIcon = null;
            }
        }
    }
}