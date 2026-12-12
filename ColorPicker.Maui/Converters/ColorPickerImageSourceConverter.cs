using ColorPicker.Maui.Services;
using ColorPicker.Maui.Resources.ExtensionResources;
using System.Globalization;

namespace ColorPicker.Maui.Converters;

/// <summary>
/// Converts semantic ColorPicker icon keys into platform-ready image sources.
/// </summary>
public sealed class ColorPickerImageSourceConverter : IValueConverter
{
    /// <summary>
    /// Resolves an application override or packaged SVG icon.
    /// </summary>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        string? key = parameter?.ToString() ?? value?.ToString();

        if (string.IsNullOrWhiteSpace(key)) return null;

        return ColorPickerImages.Get(key);
    }

    /// <summary>
    /// Reverse conversion is not supported.
    /// </summary>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
