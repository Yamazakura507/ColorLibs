namespace IKP.ThemeLibs.ColorPicker.Resources;

/// <summary>
/// Shared theme-aware XAML styles for the root picker, panels, inputs, dropdowns and swatches.
/// </summary>
public partial class ColorPickerStyles : ResourceDictionary
{
    private static readonly Lazy<ColorPickerStyles> instance = new(() => new ColorPickerStyles());

    /// <summary>
    /// Gets the lazily initialized shared style dictionary.
    /// </summary>
    public static ColorPickerStyles Instance => instance.Value;

    /// <summary>
    /// Loads the shared XAML style definitions.
    /// </summary>
    public ColorPickerStyles()
    {
        InitializeComponent();
    }
}
