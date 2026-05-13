using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace CS2PerformanceSystem.Helpers
{
    public sealed class BooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => (value is bool b && b) ? Visibility.Visible : Visibility.Collapsed;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => System.Windows.Data.Binding.DoNothing; // fully qualified (zbog WinForms Binding)
    }
}