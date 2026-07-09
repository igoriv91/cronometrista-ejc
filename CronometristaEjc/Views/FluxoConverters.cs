using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using CronometristaEjc.ViewModels;
using Color = System.Windows.Media.Color;

namespace CronometristaEjc.Views;

/// <summary>bool → Visibility. ConverterParameter="inverso" inverte.</summary>
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var b = value is bool v && v;
        if (parameter is string s && s.Equals("inverso", StringComparison.OrdinalIgnoreCase)) b = !b;
        return b ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>bool concluído → glifo ✓ / ○.</summary>
public class BoolToCheckGlyphConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is bool v && v ? "✔" : "○";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>bool concluído → cor (verde feito / cinza pendente).</summary>
public class BoolToStatusBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is bool v && v ? Brushes.ForestGreen : new SolidColorBrush(Color.FromRgb(0xB0, 0xB0, 0xB0));

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>AppStep atual → cor do passo na trilha. ConverterParameter = nome do passo.</summary>
public class StepActiveBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var ativo = value is AppStep atual && parameter is string p
                    && atual.ToString().Equals(p, StringComparison.OrdinalIgnoreCase);
        return ativo ? new SolidColorBrush(Color.FromRgb(0xB2, 0x22, 0x22))
                     : new SolidColorBrush(Color.FromRgb(0xBB, 0xBB, 0xBB));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
