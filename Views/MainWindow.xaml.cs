using System;
using System.ComponentModel;
using System.Windows;
using CS2PerformanceSystem.Services;
using CS2PerformanceSystem.ViewModels;

namespace CS2PerformanceSystem.Views
{
    public partial class MainWindow : Window
    {
        private readonly TrayService _tray = new TrayService();
        private Cs2Watcher? _watcher;

        private bool _forceExit = false;

        public MainWindow()
        {
            InitializeComponent();

            if (StatusText != null)
                StatusText.Text = "…";

            _tray.Init(this);
            InitWatcher();
        }

        // TrayService će pozvati ovo kad user klikne Exit iz tray menija
        public void RequestExit()
        {
            _forceExit = true;
            try { _watcher?.Stop(); } catch { }
            System.Windows.Application.Current.Shutdown();
        }

        private void InitWatcher()
        {
            _watcher = new Cs2Watcher();

            _watcher.OnCs2Detected += () =>
            {
                Dispatcher.Invoke(() =>
                {
                    if (FindName("StatusText") is System.Windows.Controls.TextBlock tb)
                        tb.Text = "CS2 detected – applying optimizations...";

                    // Auto-apply radi MainViewModel timer (ne iz MainWindow)
                });
            };

            _watcher.Start();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            // Minimize-to-tray ako nije force exit
            if (!_forceExit &&
                DataContext is MainViewModel vm &&
                vm.Settings?.MinimizeToTray == true)
            {
                e.Cancel = true;
                Hide();
                return;
            }

            base.OnClosing(e);
        }

        protected override void OnClosed(EventArgs e)
        {
            try { _watcher?.Stop(); } catch { }
            _watcher = null;

            _tray.Dispose();

            base.OnClosed(e);
        }

        private void Button_Click(object sender, RoutedEventArgs e) { }
        private void Button_Click_1(object sender, RoutedEventArgs e) { }
    }
}