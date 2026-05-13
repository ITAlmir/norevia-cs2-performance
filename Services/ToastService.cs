using CS2PerformanceSystem.Models;
using System;
using System.Collections.ObjectModel;
using System.DirectoryServices.ActiveDirectory;
using System.Linq;
using System.Windows;
using System.Windows.Threading;

namespace CS2PerformanceSystem.Services
{
    public class ToastService
    {
        public ObservableCollection<ToastMessage> Items { get; } = new();

        public void Show(string message, string title = "CS2 Performance System", ToastType type = ToastType.Info, int durationMs = 3500)
        {
            if (type == ToastType.Warning || type == ToastType.Error)
                durationMs = Math.Max(durationMs, 6500);
            // uvijek na UI thread
            if (!System.Windows.Application.Current.Dispatcher.CheckAccess())
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() => Show(message, title, type, durationMs));
                return;
            }

            var toast = new ToastMessage
            {
                Title = title ?? "",
                Message = message ?? "",
                Type = type
            };

            Items.Add(toast);

            // držimo max 4 da se ne nagomila
            while (Items.Count > 4)
                Items.RemoveAt(0);

            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(durationMs) };
            timer.Tick += (_, __) =>
            {
                timer.Stop();
                var existing = Items.FirstOrDefault(x => x.Id == toast.Id);
                if (existing != null) Items.Remove(existing);
            };
            timer.Start();
        }
    }
}