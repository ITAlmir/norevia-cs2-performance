using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using CS2PerformanceSystem.Models;

namespace CS2PerformanceSystem.Helpers
{
    public class ToastTypeToBrushConverter : IValueConverter
    {
        private static SolidColorBrush BrushFrom(byte r, byte g, byte b)
        {
            var br = new SolidColorBrush(System.Windows.Media.Color.FromRgb(r, g, b));
            br.Freeze();
            return br;
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var t = value is ToastType tt ? tt : ToastType.Info;

            return t switch
            {
                ToastType.Success => BrushFrom(0x66, 0xFF, 0x7A), // green
                ToastType.Warning => BrushFrom(0xFF, 0xD1, 0x66), // yellow
                ToastType.Error => BrushFrom(0xFF, 0x5C, 0x5C), // red
                _ => BrushFrom(0x8A, 0xB4, 0xFF), // blue
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}