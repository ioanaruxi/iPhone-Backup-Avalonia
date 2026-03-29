using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace MyBackupApp.Converters
{
    public class BoolToVisibleConverter : IValueConverter
    {   
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is bool isVisible) return isVisible;
            return false;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotImplementedException();
    }
}