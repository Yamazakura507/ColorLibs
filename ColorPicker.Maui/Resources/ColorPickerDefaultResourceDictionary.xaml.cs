namespace IKP.ThemeLibs.ColorPicker.Resources;

/// <summary>
/// Built-in, application-overridable colors, icon names and converter resources for ColorPicker.Maui.
/// </summary>
public partial class ColorPickerDefaultResourceDictionary : ResourceDictionary
{
    private static readonly Lazy<ColorPickerDefaultResourceDictionary> instance =
        new(() => new ColorPickerDefaultResourceDictionary());

    /// <summary>
    /// Gets the lazily initialized default resource dictionary.
    /// </summary>
    public static ColorPickerDefaultResourceDictionary Instance => instance.Value;

    /// <summary>
    /// Loads the XAML-defined default resources.
    /// </summary>
    public ColorPickerDefaultResourceDictionary()
    {
        InitializeComponent();
    }
}
