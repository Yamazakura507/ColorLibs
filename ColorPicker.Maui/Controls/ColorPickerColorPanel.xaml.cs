using ColorCoreLib.Enums;
using ColorCoreLib.Models;
using ColorCoreLib.Services;
using ColorPicker.Maui.Interfaces;
using ColorPicker.Maui.Resources.ExtensionResources;
using ColorPicker.Maui.Services;
using IKP.ThemeLibs.ColorPicker.Resources;
using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;

namespace IKP.ThemeLibs.ColorPicker.Controls;

/// <summary>
/// Reusable solid-color editor with an HSV field, hue strip, HEX input,
/// four channel ramps and a user-bounded FIFO saved-color collection.
/// </summary>
public partial class ColorPickerColorPanel : ContentView
{
    private bool isUpdating;
    private readonly List<ColorRgba> savedColors = [];

    /// <summary>
    /// Raised whenever the selected color changes.
    /// </summary>
    public event Action<ColorRgba>? ColorChanged;

    /// <summary>
    /// Raised whenever the saved-color collection changes.
    /// </summary>
    public event Action<IReadOnlyList<ColorRgba>>? SavedColorsChanged;

    /// <summary>
    /// Raised when a user chooses one of the visual color presets.
    /// </summary>
    public event Action<ColorEffectSettings>? PresetRequested;

    /// <summary>
    /// Gets or sets the current RGBA color.
    /// </summary>
    public ColorRgba SelectedColor
    {
        get => (ColorRgba)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    /// <summary>
    /// Gets or sets the FIFO capacity of the saved-color collection.
    /// </summary>
    public int SavedColorsLimit
    {
        get => (int)GetValue(SavedColorsLimitProperty);
        set => SetValue(SavedColorsLimitProperty, value);
    }

    /// <summary>
    /// Gets or sets saved-color section visibility.
    /// </summary>
    public bool ShowSavedColors
    {
        get => (bool)GetValue(ShowSavedColorsProperty);
        set => SetValue(ShowSavedColorsProperty, value);
    }

    /// <summary>
    /// Gets the currently saved colors in oldest-to-newest order.
    /// </summary>
    public IReadOnlyList<ColorRgba> SavedColors => savedColors.AsReadOnly();

    /// <summary>
    /// Identifies the selected RGBA color.
    /// </summary>
    public static readonly BindableProperty SelectedColorProperty = BindableProperty.Create(
        nameof(SelectedColor), typeof(ColorRgba), typeof(ColorPickerColorPanel),
        ColorPickerColors.GetPaletteRgba(16)[10], propertyChanged: OnSelectedColorChanged);

    /// <summary>
    /// Identifies the maximum number of saved colors. The default is 20.
    /// </summary>
    public static readonly BindableProperty SavedColorsLimitProperty = BindableProperty.Create(
        nameof(SavedColorsLimit), typeof(int), typeof(ColorPickerColorPanel), 20,
        propertyChanged: OnSavedColorsLimitChanged,
        coerceValue: (_, value) => Math.Clamp((int)value, 0, 256));

    /// <summary>
    /// Identifies whether the saved-color section is visible.
    /// </summary>
    public static readonly BindableProperty ShowSavedColorsProperty = BindableProperty.Create(
        nameof(ShowSavedColors), typeof(bool), typeof(ColorPickerColorPanel), true,
        propertyChanged: (bindable, _, value) =>
        {
            ColorPickerColorPanel control = (ColorPickerColorPanel)bindable;

            if (control.SavedColorsSection is not null) control.SavedColorsSection.IsVisible = (bool)value;
        });

    /// <summary>
    /// Creates the color editor and hooks up the four channel controls.
    /// </summary>
    public ColorPickerColorPanel()
    {
        InitializeComponent();

        ColorField.ColorChanged += OnChildColorChanged;
        HueStrip.ColorChanged += OnChildColorChanged;
        RedChannel.ColorChanged += OnChildColorChanged;
        GreenChannel.ColorChanged += OnChildColorChanged;
        BlueChannel.ColorChanged += OnChildColorChanged;
        AlphaChannel.ColorChanged += OnChildColorChanged;

        UpdateControls(SelectedColor);
        BuildPalette();
        BuildPresetActions();
    }

    private void BuildPresetActions()
    {
        ColorPresetActions.Children.Clear();

        (string, string, ColorPreset)[] buttons =
        [
            (ColorPickerImageKeys.PresetWarm, "Тёплый оттенок", ColorPreset.Warm),
            (ColorPickerImageKeys.PresetVintage, "Винтаж", ColorPreset.Vintage),
            (ColorPickerImageKeys.PresetNeon, "Неон", ColorPreset.Neon),
            (ColorPickerImageKeys.PresetMonochrome, "Монохромный", ColorPreset.Monochrome),
            (ColorPickerImageKeys.PresetInvert, "Инверсия", ColorPreset.Invert)
        ];

        foreach ((string key, string title, ColorPreset preset) in buttons)
        {
            AddPresetAction(key, title, () => PresetRequested?.Invoke(ColorEffects.Preset(preset)));
        }

        AddPresetAction(ColorPickerImageKeys.Random, "Случайный цвет", GenerateRandomColor);
    }

    private void AddPresetAction(string key, string description, Action action)
    {
        ImageButton button = new ()
        {
            Source = ColorPickerImages.Get(key),
            WidthRequest = 34,
            HeightRequest = 32,
            MinimumWidthRequest = 34,
            MinimumHeightRequest = 32,
            Padding = 7,
            Margin = new Thickness(0, 0, 4, 0),
            CornerRadius = 8,
            BackgroundColor = Colors.Transparent,
            AutomationId = key
        };

        SemanticProperties.SetDescription(button, description);

        button.Clicked += (_, _) => action();

        ColorPresetActions.Children.Add(button);
    }

    private void GenerateRandomColor()
    {
        ColorRgba color = RandomColorGenerator.Generate(new ColorRandomCriteria
        {
            MinSaturation = 0.4f,
            MaxSaturation = 1f,
            MinValue = 0.5f,
            MaxValue = 1f
        });

        SetColor(color, raiseEvent: true);
    }

    private static void OnSelectedColorChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ColorPickerColorPanel control = (ColorPickerColorPanel)bindable;

        if (!control.isUpdating && newValue is ColorRgba color) control.UpdateControls(color);
    }

    private static void OnSavedColorsLimitChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ColorPickerColorPanel control = (ColorPickerColorPanel)bindable;

        int limit = (int)newValue;

        while (control.savedColors.Count > limit) control.savedColors.RemoveAt(0);

        control.BuildPalette();
        control.SavedColorsChanged?.Invoke(control.SavedColors);
    }

    private void OnChildColorChanged(ColorRgba color) => SetColor(color, raiseEvent: true);

    private void OnHexChanged(object? sender, TextChangedEventArgs e)
    {
        if (isUpdating || string.IsNullOrWhiteSpace(e.NewTextValue)) return;

        try 
        { 
            SetColor(ColorRgba.FromHex(e.NewTextValue), raiseEvent: true); 
        }
        catch (FormatException) { }
    }

    private void SetColor(ColorRgba color, bool raiseEvent)
    {
        color = color.Clamp();
        isUpdating = true;

        SetValue(SelectedColorProperty, color);
        UpdateControls(color);

        isUpdating = false;

        if (raiseEvent) ColorChanged?.Invoke(color);
    }

    private void UpdateControls(ColorRgba color)
    {
        if (HexEntry is null) return;

        isUpdating = true;
        ColorField.SelectedColor = color;
        HueStrip.SelectedColor = color;
        RedChannel.SelectedColor = color;
        GreenChannel.SelectedColor = color;
        BlueChannel.SelectedColor = color;
        AlphaChannel.SelectedColor = color;
        HexEntry.Text = color.ToHex(includeAlpha: false);
        SelectedColorSwatch.BackgroundColor = new Color(color.R, color.G, color.B, color.A);
        isUpdating = false;
    }

    /// <summary>
    /// Saves the selected color, evicting the oldest item when capacity is reached.
    /// </summary>
    public void SaveSelectedColor()
    {
        if (SavedColorsLimit <= 0) return;

        int existing = savedColors.FindIndex(color => color == SelectedColor);

        if (existing >= 0) savedColors.RemoveAt(existing);

        while (savedColors.Count >= SavedColorsLimit) savedColors.RemoveAt(0);

        savedColors.Add(SelectedColor);
        BuildPalette();
        SavedColorsChanged?.Invoke(SavedColors);
    }

    /// <summary>
    /// Replaces all saved colors and retains only the newest items fitting the current limit.
    /// </summary>
    public void SetSavedColors(IEnumerable<ColorRgba> colors)
    {
        ArgumentNullException.ThrowIfNull(colors);

        savedColors.Clear();

        foreach (ColorRgba color in colors)
        {
            if (SavedColorsLimit == 0) break;
            if (savedColors.Count == SavedColorsLimit) savedColors.RemoveAt(0);

            savedColors.Add(color.Clamp());
        }

        BuildPalette();
        SavedColorsChanged?.Invoke(SavedColors);
    }

    private void BuildPalette()
    {
        if (SwatchLayout is null) return;

        SwatchLayout.Children.Clear();

        foreach (ColorRgba color in ColorPickerColors.GetPaletteRgba())
        {
            Button swatch = CreateSwatch(color, isSaved: false);

            swatch.Clicked += (_, _) => SetColor(color, raiseEvent: true);
            SwatchLayout.Children.Add(swatch);
        }

        foreach (ColorRgba color in savedColors)
        {
            Button swatch = CreateSwatch(color, isSaved: true);

            swatch.Clicked += (_, _) => SetColor(color, raiseEvent: true);
            SwatchLayout.Children.Add(swatch);
        }

        SavedColorsTitle.Text = $"Сохранённые цвета · {savedColors.Count}/{SavedColorsLimit}";
    }

    private static Button CreateSwatch(ColorRgba color, bool isSaved) => new()
    {
        Style = ColorPickerStyles.Instance.TryGetValue("ColorPickerSwatchStyle", out object style) ? style as Style : null,
        BackgroundColor = new Color(color.R, color.G, color.B, color.A),
        BorderWidth = isSaved ? 2 : 1,
        BorderColor = isSaved
            ? ColorPickerColors.Get(ColorPickerColorKeys.Accent)
            : ColorPickerColors.ForTheme(ColorPickerColorKeys.BorderLight, ColorPickerColorKeys.BorderDark),
        AutomationId = color.ToHex(includeAlpha: true)
    };

    private void OnSaveColorClicked(object? sender, EventArgs e) => SaveSelectedColor();

    private async void OnEyedropperClicked(object? sender, EventArgs e)
    {
        Page? page = Application.Current?.Windows.FirstOrDefault()?.Page;

        if (page is null) return;

        IColorPickerEyedropperService eyedropper = ColorPickerEyedropper.Create();

        if (!eyedropper.IsSupported)
        {
            await page.DisplayAlertAsync("Пипетка недоступна", eyedropper.UnsupportedReason ?? "Пипетка не поддерживается текущей платформой.", "Понятно");
            
            return;
        }

        bool begin = await page.DisplayAlertAsync(
            "Пипетка",
            "Нажмите «Выбрать точку», затем щёлкните левой кнопкой мыши по любому пикселю рабочего стола. " +
            "Щелчок будет перехвачен и не активирует окно под ним. Нажмите Esc для отмены.",
            "Выбрать точку",
            "Отмена");

        if (!begin) return;

        try
        {
            ColorRgba? pickedColor = await eyedropper.PickColorAsync();

            if (pickedColor is ColorRgba color) SetColor(color, raiseEvent: true);
        }
        catch (OperationCanceledException)
        {
            // Cancellation is an expected user action.
        }
        catch (Exception exception)
        {
            await page.DisplayAlertAsync("Ошибка пипетки", exception.Message, "OK");
        }
    }
}
