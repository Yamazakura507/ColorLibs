using ColorCoreLib.Enums;
using ColorCoreLib.Models;
using ColorCoreLib.Services;
using System.Collections.ObjectModel;
using ColorPicker.Maui.Interfaces;
using ColorPicker.Maui.Resources.ExtensionResources;
using ColorPicker.Maui.Services;
using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;
using ColorPicker.Maui.Models.Colors;

namespace IKP.ThemeLibs.ColorPicker.Controls.Panels;

/// <summary>
/// Reusable solid-color editor with an HSV field, hue strip, HEX input,
/// four channel ramps and a user-bounded FIFO saved-color collection.
/// </summary>
public partial class ColorPickerColorPanel : ContentView
{
    private bool isUpdating;
    private readonly List<ColorRgba> savedColors = [];
    private readonly ObservableCollection<ColorPickerPresetActionItem> presetActions = [];
    private readonly ObservableCollection<ColorSwatchItem> paletteSwatches = [];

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
    /// Gets or sets whether numeric RGBA channel entries are displayed.
    /// The channel sliders remain available when the entries are hidden.
    /// </summary>
    public bool ShowChannelEntries
    {
        get => (bool)GetValue(ShowChannelEntriesProperty);
        set => SetValue(ShowChannelEntriesProperty, value);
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
    /// Identifies the bindable property associated with ShowChannelEntries.
    /// </summary>
    public static readonly BindableProperty ShowChannelEntriesProperty = BindableProperty.Create(
        nameof(ShowChannelEntries), typeof(bool), typeof(ColorPickerColorPanel), true,
        propertyChanged: (bindable, _, _) =>
            ((ColorPickerColorPanel)bindable).ApplyChannelEntryVisibility());

    /// <summary>
    /// Creates the color editor and hooks up the four channel controls.
    /// </summary>
    public ColorPickerColorPanel()
    {
        InitializeComponent();

        BindableLayout.SetItemsSource(ColorPresetActions, presetActions);
        BindableLayout.SetItemsSource(SwatchLayout, paletteSwatches);

        ColorField.ColorChangedFromControl += OnChildColorChanged;
        HueStrip.ColorChangedFromControl += OnChildColorChanged;
        RedChannel.ColorChangedFromControl += OnChildColorChanged;
        GreenChannel.ColorChangedFromControl += OnChildColorChanged;
        BlueChannel.ColorChangedFromControl += OnChildColorChanged;
        AlphaChannel.ColorChangedFromControl += OnChildColorChanged;

        UpdateControls(SelectedColor);
        BuildPalette();
        BuildPresetActions();
        ApplyChannelEntryVisibility();
    }

    private void ApplyChannelEntryVisibility()
    {
        if (RedChannel is null) return;

        RedChannel.ShowValueEntry = ShowChannelEntries;
        GreenChannel.ShowValueEntry = ShowChannelEntries;
        BlueChannel.ShowValueEntry = ShowChannelEntries;
        AlphaChannel.ShowValueEntry = ShowChannelEntries;
    }

    private void BuildPresetActions()
    {
        presetActions.Clear();

        (string Key, string Description, ColorPreset Preset)[] presets =
        [
            (ColorPickerImageKeys.PresetWarm, "Тёплый оттенок", ColorPreset.Warm),
            (ColorPickerImageKeys.PresetVintage, "Винтаж", ColorPreset.Vintage),
            (ColorPickerImageKeys.PresetNeon, "Неон", ColorPreset.Neon),
            (ColorPickerImageKeys.PresetMonochrome, "Монохромный", ColorPreset.Monochrome),
            (ColorPickerImageKeys.PresetInvert, "Инверсия", ColorPreset.Invert)
        ];

        foreach ((string Key, string Description, ColorPreset Preset) preset in presets)
        {
            presetActions.Add(new ColorPickerPresetActionItem(
                preset.Key, preset.Description, ColorPickerImages.Get(preset.Key), preset.Preset));
        }

        presetActions.Add(new ColorPickerPresetActionItem(
            ColorPickerImageKeys.Random, 
            "Случайный цвет",
            ColorPickerImages.Get(ColorPickerImageKeys.Random), 
            null));
    }

    private void OnPresetActionClicked(object? sender, EventArgs e)
    {
        if (sender is not ImageButton { BindingContext: ColorPickerPresetActionItem item }) return;
        if (item.Preset is ColorPreset preset) PresetRequested?.Invoke(ColorEffects.Preset(preset));
        else GenerateRandomColor();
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

    private void OnChildColorChanged(ColorRgba color, BindableObject source) => SetColor(color, raiseEvent: true, source);

    private void OnHexChanged(object? sender, TextChangedEventArgs e)
    {
        if (isUpdating) return;

        bool isValid = ColorRgba.TryFromHex(e.NewTextValue, out ColorRgba color);

        VisualStateManager.GoToState(HexBorder, !isValid && !string.IsNullOrWhiteSpace(e.NewTextValue) ? "HexInvalid" : "HexValid");

        if (isValid) SetColor(color, raiseEvent: true);
    }

    private void SetColor(ColorRgba color, bool raiseEvent, BindableObject? source = null)
    {
        color = color.Clamp();
        isUpdating = true;

        try
        {
            SetValue(SelectedColorProperty, color);
            UpdateControls(color, source);
        }
        finally
        {
            isUpdating = false;
        }

        if (raiseEvent) ColorChanged?.Invoke(color);
    }

    private void UpdateControls(ColorRgba color, BindableObject? source = null)
    {
        if (HexEntry is null) return;

        isUpdating = true;

        try
        {
            if (!ReferenceEquals(source, ColorField)) ColorField.SelectedColor = color;
            if (!ReferenceEquals(source, HueStrip)) HueStrip.SelectedColor = color;
            if (!ReferenceEquals(source, RedChannel)) RedChannel.SelectedColor = color;
            if (!ReferenceEquals(source, GreenChannel)) GreenChannel.SelectedColor = color;
            if (!ReferenceEquals(source, BlueChannel)) BlueChannel.SelectedColor = color;
            if (!ReferenceEquals(source, AlphaChannel)) AlphaChannel.SelectedColor = color;

            string hex = color.ToHex(includeAlpha: false);

            if (HexEntry.Text != hex) HexEntry.Text = hex;

            VisualStateManager.GoToState(HexBorder, "HexValid");

            SelectedColorSwatch.BackgroundColor = new Color(color.R, color.G, color.B, color.A);
        }
        finally
        {
            isUpdating = false;
        }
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

        paletteSwatches.Clear();

        Color border = ColorPickerColors.ForTheme(ColorPickerColorKeys.BorderLight, ColorPickerColorKeys.BorderDark);
        Color savedAccent = ColorPickerColors.Get(ColorPickerColorKeys.Accent);

        foreach (ColorRgba color in ColorPickerColors.GetPaletteRgba())
            paletteSwatches.Add(CreateSwatchItem(color, isSaved: false, border, savedAccent));

        foreach (ColorRgba color in savedColors)
            paletteSwatches.Add(CreateSwatchItem(color, isSaved: true, border, savedAccent));

        SavedColorsTitle.Text = $"Сохранённые цвета · {savedColors.Count}/{SavedColorsLimit}";
    }

    private static ColorSwatchItem CreateSwatchItem(ColorRgba color, bool isSaved, Color border, Color savedAccent) => new(
        color,
        new Color(color.R, color.G, color.B, color.A),
        isSaved ? savedAccent : border,
        isSaved ? 2 : 1,
        color.ToHex(includeAlpha: true));

    private void OnPaletteSwatchClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: ColorRgba color }) SetColor(color, raiseEvent: true);
    }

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
