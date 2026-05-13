using System;
using System.Drawing;
using System.Windows;

namespace CS2PerformanceSystem.Services
{
    public class TrayIconService : IDisposable
    {
        private readonly System.Windows.Forms.NotifyIcon _icon;

        public TrayIconService()
        {
            _icon = new System.Windows.Forms.NotifyIcon
            {
                Visible = true,
                Text = "CS2 Performance System"
            };

            // Load icon from WPF resource (pack URI)
            var uri = new Uri("pack://application:,,,/Assets/Icons/app.ico", UriKind.Absolute);
            using var stream = System.Windows.Application.GetResourceStream(uri)!.Stream;
            _icon.Icon = new Icon(stream);

            // Optional: left click -> show window
            _icon.MouseClick += (_, e) =>
            {
                if (e.Button == System.Windows.Forms.MouseButtons.Left)
                {
                    System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    {
                        var w = System.Windows.Application.Current.MainWindow;
                        if (w == null) return;
                        w.Show();
                        w.WindowState = System.Windows.WindowState.Normal;
                        w.Activate();
                    });
                }
            };

            // Optional: right click menu
            var menu = new System.Windows.Forms.ContextMenuStrip();
            menu.Items.Add("Open", null, (_, __) =>
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    var w = System.Windows.Application.Current.MainWindow;
                    if (w == null) return;
                    w.Show();
                    w.WindowState = System.Windows.WindowState.Normal;
                    w.Activate();
                });
            });
            menu.Items.Add("Exit", null, (_, __) =>
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() => System.Windows.Application.Current.Shutdown());
            });

            _icon.ContextMenuStrip = menu;
        }

        public void Dispose()
        {
            _icon.Visible = false;
            _icon.Dispose();
        }
    }
}