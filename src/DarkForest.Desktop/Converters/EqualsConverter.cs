using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;

namespace DarkForest.Desktop.Converters;

/// <summary>
/// Two-way "value equals parameter" converter for segmented radio buttons: a
/// segment is checked when the bound value matches its parameter, and checking
/// it writes the parameter back (parsed as int or enum). Unchecking writes
/// nothing — the newly checked segment does the writing.
/// </summary>
public sealed class EqualsConverter : IValueConverter
{
    public static readonly EqualsConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        string.Equals(value?.ToString(), parameter?.ToString(), StringComparison.Ordinal);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not true || parameter is null)
            return BindingOperations.DoNothing;

        var text = parameter.ToString()!;
        var type = Nullable.GetUnderlyingType(targetType) ?? targetType;

        if (type == typeof(int))
            return int.Parse(text, CultureInfo.InvariantCulture);
        if (type.IsEnum)
            return Enum.Parse(type, text);

        return BindingOperations.DoNothing;
    }
}
