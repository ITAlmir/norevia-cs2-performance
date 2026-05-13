using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using CS2PerformanceSystem.Models;

namespace CS2PerformanceSystem.Helpers
{
    public class ToastTypeToBackgroundConverter : IValueConverter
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
                ToastType.Success => BrushFrom(0x10, 0x1F, 0x16),
                ToastType.Warning => BrushFrom(0x24, 0x1C, 0x10),
                ToastType.Error => BrushFrom(0x24, 0x10, 0x10),
                _ => BrushFrom(0x12, 0x18, 0x26),
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}