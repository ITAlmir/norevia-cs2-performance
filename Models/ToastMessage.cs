using System;
using System.ComponentModel;
using System.DirectoryServices.ActiveDirectory;
using System.Runtime.CompilerServices;

namespace CS2PerformanceSystem.Models
{
    public class ToastMessage : INotifyPropertyChanged
    {
        public Guid Id { get; } = Guid.NewGuid();

        private string _title = "";
        public string Title { get => _title; set { _title = value ?? ""; OnPropertyChanged(); } }

        private string _message = "";
        public string Message { get => _message; set { _message = value ?? ""; OnPropertyChanged(); } }

        private ToastType _type = ToastType.Info;
        public ToastType Type { get => _type; set { _type = value; OnPropertyChanged(); } }

        public DateTime CreatedAtUtc { get; } = DateTime.UtcNow;

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}