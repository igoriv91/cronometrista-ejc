using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace CronometristaEjc.Views;

/// <summary>AtrasoSegundos → cor: vermelho atrasado, verde adiantado, cinza no horário/nulo.</summary>
public class AtrasoToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not int s) return Brushes.Gray;
        return s > 0 ? Brushes.Firebrick
             : s < 0 ? Brushes.ForestGreen
             : Brushes.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
