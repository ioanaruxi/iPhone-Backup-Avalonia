using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace MyBackupApp.Converters
{
    public class StatusToColorConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            string status = value as string ?? "";
            return status switch
            {
                "SUCCESS" => SolidColorBrush.Parse("#198754"),   // Verde (Succes curat)
                "RENAMED" => SolidColorBrush.Parse("#0dcaf0"),   // Cyan/Albastru deschis (Atenție, renumit)
                "SKIPPED" => SolidColorBrush.Parse("#ffc107"),   // Galben/Portocaliu (Duplicat)
                "FAIL" => SolidColorBrush.Parse("#dc3545"),      // Roșu (Eroare)
                "Transferring..." => SolidColorBrush.Parse("#0d6efd"), // Albastru (În curs)
                "Checking..." => SolidColorBrush.Parse("#6c757d"),     // Gri (Verificare)
                _ => SolidColorBrush.Parse("#6c757d")            // Implicit Gri
            };
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotImplementedException();
    }

}