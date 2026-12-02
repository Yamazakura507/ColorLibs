using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;

namespace IKP.ThemeLibs.ColorPicker.Controls.Components;

/// <summary>
/// A full-surface icon toggle. The icon, caption and surrounding area all activate the same state.
/// </summary>
public partial class IconToggleView : ContentView
{
    /// <summary>
    /// Raised after the toggle changes.
    /// </summary>
    public event Action<bool>? CheckedChanged;

    /// <summary>
    /// Gets or sets the Russian caption.
    /// </summary>
    public string Caption
    {
        get => (string)GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    /// <summary>
    /// Gets or sets the packaged icon source.
    /// </summary>
    public ImageSource? IconSource
    {
        get => (ImageSource?)GetValue(IconSourceProperty);
        set => SetValue(IconSourceProperty, value);
    }

    /// <summary>
    /// Gets or sets whether the control is checked.
    /// </summary>
    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <summary>
    /// Identifies the toggle caption.
    /// </summary>
    public static readonly BindableProperty CaptionProperty = BindableProperty.Create(
        nameof(Caption), typeof(string), typeof(IconToggleView), "Переключатель",
        propertyChanged: OnCaptionChanged);

    /// <summary>
    /// Identifies the icon source.
    /// </summary>
    public static readonly BindableProperty IconSourceProperty = BindableProperty.Create(nameof(IconSource), typeof(ImageSource), typeof(IconToggleView));

    /// <summary>
    /// Identifies the checked state.
    /// </summary>
    public static readonly BindableProperty IsCheckedProperty = BindableProperty.Create(
        nameof(IsChecked), typeof(bool), typeof(IconToggleView), false,
        propertyChanged: OnCheckedChanged);

    /// <summary>
    /// Creates the toggle.
    /// </summary>
    public IconToggleView()
    {
        InitializeComponent();

        UpdateVisuals();
    }

    private static void OnCaptionChanged(BindableObject bindable, object oldValue, object newValue) => ((IconToggleView)bindable).ToggleLabel.Text = (string)newValue;

    private static void OnCheckedChanged(BindableObject bindable, object oldValue, object newValue) => ((IconToggleView)bindable).UpdateVisuals();

    private void OnToggleTapped(object? sender, TappedEventArgs e)
    {
        IsChecked = !IsChecked;

        CheckedChanged?.Invoke(IsChecked);
    }

    private void UpdateVisuals()
    {
        if (ToggleBorder is null) return;

        Color? accent = ColorPickerColors.Get(ColorPickerColorKeys.Accent);

        if (IsChecked)
        {
            ToggleBorder.BackgroundColor = ColorPickerColors.ForTheme(ColorPickerColorKeys.AccentSoftLight, ColorPickerColorKeys.AccentSoftDark);
            ToggleBorder.Stroke = new SolidColorBrush(accent);
            ToggleLabel.TextColor = accent;
        }
        else
        {
            ToggleBorder.BackgroundColor = Colors.Transparent;
            ToggleBorder.Stroke = new SolidColorBrush(ColorPickerColors.ForTheme(ColorPickerColorKeys.BorderLight, ColorPickerColorKeys.BorderDark));
            ToggleLabel.TextColor = ColorPickerColors.ForTheme(ColorPickerColorKeys.TextLight, ColorPickerColorKeys.TextDark);
        }
    }
}
