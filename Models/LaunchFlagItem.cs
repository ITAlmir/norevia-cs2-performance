using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace CS2PerformanceSystem.Models
{
    public class LaunchFlagItem : INotifyPropertyChanged
    {
        public string Flag { get; }
        public string Description { get; }

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; OnPropertyChanged(); }
        }

        public LaunchFlagItem(string flag, string description, bool selected)
        {
            Flag = flag;
            Description = description;
            _isSelected = selected;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}