using ColorCoreLib.Enums;
using ColorCoreLib.Extensions;
using ColorCoreLib.Models;
using ColorCoreLib.Services;
using CoreGradientStop = ColorCoreLib.Models.GradientStop;
using IKP.ThemeLibs.ColorPicker.Resources;
using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;
using ColorPicker.Maui.Enums;
using System.Diagnostics;
using ColorPicker.Maui.Services.Drawables;

namespace IKP.ThemeLibs.ColorPicker.Controls;

/// <summary>
/// Compact designer-oriented color, gradient and harmony picker.
/// XAML owns the complete visual tree while child editors remain reusable controls.
/// </summary>
public partial class ColorPickerView : ContentView
{
    private readonly PickerPreviewDrawable previewDrawable = new();
    private bool isSynchronizing;
    private int gradientEffectRequestId;

    /// <summary>
    /// Raised when the selected solid color or active gradient stop changes.
    /// </summary>
    public event Action<ColorRgba>? SelectedColorChanged;

    /// <summary>
    /// Raised when gradient geometry, interpolation or stops change.
    /// </summary>
    public event Action<ColorGradient>? SelectedGradientChanged;

    /// <summary>
    /// Raised when the palette derived from the current harmony changes.
    /// </summary>
    public event Action<IReadOnlyList<ColorRgba>>? SelectedPaletteChanged;

    /// <summary>
    /// Raised after the saved-gradient collection changes.
    /// </summary>
    public event Action<IReadOnlyList<ColorGradient>>? SavedGradientsChanged;

    /// <summary>
    /// Gets or sets the currently selected editor mode.
    /// </summary>
    public ColorPickerMode Mode
    {
        get => (ColorPickerMode)GetValue(ModeProperty);
        set => SetValue(ModeProperty, value);
    }

    /// <summary>
    /// Gets or sets the selected color or active gradient-stop color.
    /// </summary>
    public ColorRgba SelectedColor
    {
        get => (ColorRgba)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    /// <summary>
    /// Gets or sets the active gradient model.
    /// </summary>
    public ColorGradient SelectedGradient
    {
        get => (ColorGradient)GetValue(SelectedGradientProperty);
        set => SetValue(SelectedGradientProperty, value);
    }

    /// <summary>
    /// Gets or sets the maximum number of stops in a gradient (2–32).
    /// </summary>
    public int MaxColorGradient
    {
        get => (int)GetValue(MaxColorGradientProperty);
        set => SetValue(MaxColorGradientProperty, value);
    }

    /// <summary>
    /// Gets or sets the FIFO capacity of the saved-gradient collection (0–256).
    /// </summary>
    public int MaxSaveGradient
    {
        get => (int)GetValue(MaxSaveGradientProperty);
        set => SetValue(MaxSaveGradientProperty, value);
    }

    /// <summary>
    /// Gets or sets the maximum number of saved colors.
    /// When full, the oldest saved color is evicted before the newest is appended.
    /// The default is 20.
    /// </summary>
    public int SavedColorsLimit
    {
        get => (int)GetValue(SavedColorsLimitProperty);
        set => SetValue(SavedColorsLimitProperty, value);
    }

    /// <summary>
    /// Gets the saved colors in oldest-to-newest order.
    /// </summary>
    public IReadOnlyList<ColorRgba> SavedColors => ColorPanel.SavedColors;

    /// <summary>
    /// Gets built-in gradient presets. They are separate from the user-saved gradient collection.
    /// </summary>
    public IReadOnlyList<ColorGradient> DefaultGradients => GradientPanel.DefaultGradients;

    /// <summary>
    /// Gets the saved gradients in oldest-to-newest order.
    /// </summary>
    public IReadOnlyList<ColorGradient> SavedGradients => GradientPanel.SavedGradients;

    /// <summary>
    /// Gets the currently selected harmony palette.
    /// </summary>
    public IReadOnlyList<ColorRgba> SelectedPalette => PalettePanel.CurrentPalette;

    /// <summary>
    /// Identifies the currently displayed editor mode.
    /// </summary>
    public static readonly BindableProperty ModeProperty = BindableProperty.Create(
        nameof(Mode), typeof(ColorPickerMode), typeof(ColorPickerView), ColorPickerMode.Color,
        propertyChanged: OnModeChanged);

    /// <summary>
    /// Identifies the currently selected RGBA color.
    /// </summary>
    public static readonly BindableProperty SelectedColorProperty = BindableProperty.Create(
        nameof(SelectedColor), typeof(ColorRgba), typeof(ColorPickerView),
        defaultValueCreator: _ => ColorPickerColors.GetPaletteRgba(16)[10],
        propertyChanged: OnSelectedColorChanged);

    /// <summary>
    /// Identifies the selected gradient model.
    /// </summary>
    public static readonly BindableProperty SelectedGradientProperty = BindableProperty.Create(
        nameof(SelectedGradient), typeof(ColorGradient), typeof(ColorPickerView),
        defaultValueCreator: _ => CreateDefaultGradient(),
        propertyChanged: OnSelectedGradientChanged);

    /// <summary>
    /// Maximum number of stops in the current gradient. Defaults to 10.
    /// </summary>
    public static readonly BindableProperty MaxColorGradientProperty = BindableProperty.Create(
        nameof(MaxColorGradient), typeof(int), typeof(ColorPickerView), 10,
        propertyChanged: OnMaxColorGradientChanged,
        coerceValue: (_, value) => Math.Clamp((int)value, 2, 32));

    /// <summary>
    /// Maximum number of saved gradients. Defaults to 20.
    /// </summary>
    public static readonly BindableProperty MaxSaveGradientProperty = BindableProperty.Create(
        nameof(MaxSaveGradient), typeof(int), typeof(ColorPickerView), 20,
        propertyChanged: OnMaxSaveGradientChanged,
        coerceValue: (_, value) => Math.Clamp((int)value, 0, 256));

    /// <summary>
    /// Identifies the saved-color limit forwarded to the color editor.
    /// </summary>
    public static readonly BindableProperty SavedColorsLimitProperty = BindableProperty.Create(
        nameof(SavedColorsLimit), typeof(int), typeof(ColorPickerView), 20,
        propertyChanged: OnSavedColorsLimitChanged,
        coerceValue: (_, value) => Math.Clamp((int)value, 0, 256));

    /// <summary>
    /// Creates the picker and wires its child controls.
    /// </summary>
    public ColorPickerView()
    {
        EnsureApplicationResources();
        InitializeComponent();

        GradientPreviewCanvas.Drawable = previewDrawable;

        ColorPanel.ColorChanged += OnColorPanelChanged;
        ColorPanel.SavedColorsChanged += _ => OnPropertyChanged(nameof(SavedColors));
        ColorPanel.SavedColorsLimit = SavedColorsLimit;
        ColorPanel.PresetRequested += OnColorPresetRequested;

        GradientPanel.MaxColorGradient = MaxColorGradient;
        GradientPanel.MaxSaveGradient = MaxSaveGradient;
        GradientPanel.SavedGradientsChanged += OnSavedGradientsChanged;
        GradientPanel.PresetRequested += OnGradientPresetRequested;
        GradientPanel.GradientChanged += OnGradientPanelChanged;
        GradientPanel.ActiveStopColorChanged += OnActiveStopColorChanged;

        PalettePanel.SelectedColorChanged += OnPaletteColorChanged;
        PalettePanel.PaletteChanged += OnPaletteChanged;
        PalettePanel.UseAsGradientRequested += OnPaletteUseAsGradient;

        isSynchronizing = true;
        ColorPanel.SelectedColor = SelectedColor;

        GradientPanel.SetGradient(SelectedGradient, raiseEvent: false);

        PalettePanel.SelectedColor = SelectedColor;
        isSynchronizing = false;

        UpdateModeVisuals();
        UpdatePreview();
    }

    private static ColorGradient CreateDefaultGradient() => new()
    {
        Stops = new CoreGradientStop[]
        {
            new(0, ColorPickerColors.GetColorRgba(ColorPickerColorKeys.DefaultGradientStart)),
            new(1, ColorPickerColors.GetColorRgba(ColorPickerColorKeys.DefaultGradientEnd))
        },
        Interpolation = ColorInterpolation.Oklab
    };

    private static void EnsureApplicationResources()
    {
        Application? application = Application.Current;

        if (application is null) return;

        ColorPickerStyles sharedStyles = ColorPickerStyles.Instance;

        if (!application.Resources.MergedDictionaries.Contains(sharedStyles)) application.Resources.MergedDictionaries.Add(sharedStyles);
    }

    private static void OnModeChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ColorPickerView control = (ColorPickerView)bindable;

        control.UpdateModeVisuals();
        control.UpdatePreview();
    }

    private static void OnSavedColorsLimitChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ColorPickerView control = (ColorPickerView)bindable;

        if (control.ColorPanel is not null) control.ColorPanel.SavedColorsLimit = (int)newValue;
    }

    private static void OnSelectedColorChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ColorPickerView control = (ColorPickerView)bindable;

        if (control.isSynchronizing || newValue is not ColorRgba color) return;

        control.isSynchronizing = true;
        control.ColorPanel.SelectedColor = color;
        control.PalettePanel.SelectedColor = color;

        if (control.Mode == ColorPickerMode.Gradient)
        {
            control.GradientPanel.SetActiveStopColor(color);
            control.SetValue(SelectedGradientProperty, control.GradientPanel.SelectedGradient);
        }

        control.isSynchronizing = false;

        control.UpdatePreview();
        control.SelectedColorChanged?.Invoke(color);

        if (control.Mode == ColorPickerMode.Gradient) control.SelectedGradientChanged?.Invoke(control.GradientPanel.SelectedGradient);
    }

    private static void OnMaxColorGradientChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ColorPickerView control = (ColorPickerView)bindable;

        if (control.GradientPanel is not null) control.GradientPanel.MaxColorGradient = (int)newValue;
    }

    private static void OnMaxSaveGradientChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ColorPickerView control = (ColorPickerView)bindable;

        if (control.GradientPanel is not null) control.GradientPanel.MaxSaveGradient = (int)newValue;
    }

    private static void OnSelectedGradientChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ColorPickerView control = (ColorPickerView)bindable;

        if (control.isSynchronizing || newValue is not ColorGradient gradient) return;

        Interlocked.Increment(ref control.gradientEffectRequestId);
        control.SynchronizeGradient(gradient, raiseEvents: true);
    }

    /// <summary>
    /// Applies a gradient as one synchronization transaction. Child panels are updated first;
    /// bindable properties are then mirrored while callbacks are suppressed to prevent
    /// re-entrant parent/child updates.
    /// </summary>
    private void SynchronizeGradient(ColorGradient gradient, bool raiseEvents)
    {
        ArgumentNullException.ThrowIfNull(gradient);

        ColorRgba activeColor;
        ColorGradient effectiveGradient;
        isSynchronizing = true;

        try
        {
            GradientPanel.SetGradient(gradient, raiseEvent: false);

            effectiveGradient = GradientPanel.SelectedGradient;
            activeColor = GradientPanel.ActiveStopColor;

            SetValue(SelectedGradientProperty, effectiveGradient);
            SetValue(SelectedColorProperty, activeColor);

            ColorPanel.SelectedColor = activeColor;
            PalettePanel.SelectedColor = activeColor;
        }
        finally
        {
            isSynchronizing = false;
        }

        UpdatePreview();

        if (raiseEvents)
        {
            SelectedGradientChanged?.Invoke(effectiveGradient);
            SelectedColorChanged?.Invoke(activeColor);
        }
    }

    /// <summary>
    /// Sets the selected solid color and switches to color mode.
    /// </summary>
    public void SetColor(ColorRgba color)
    {
        SelectedColor = color;
        Mode = ColorPickerMode.Color;
    }

    /// <summary>
    /// Sets a gradient and switches to gradient mode.
    /// </summary>
    public void SetGradient(ColorGradient gradient)
    {
        ArgumentNullException.ThrowIfNull(gradient);

        Interlocked.Increment(ref gradientEffectRequestId);
        SynchronizeGradient(gradient.Normalize(), raiseEvents: true);

        Mode = ColorPickerMode.Gradient;
    }

    /// <summary>
    /// Switches to the color-harmony palette editor.
    /// </summary>
    public void ShowPalette() => Mode = ColorPickerMode.Palette;

    /// <summary>
    /// Saves the currently selected color using the configured FIFO capacity.
    /// </summary>
    public void SaveSelectedColor() => ColorPanel.SaveSelectedColor();

    /// <summary>
    /// Replaces the saved-color list while preserving only the newest entries within capacity.
    /// </summary>
    public void SetSavedColors(IEnumerable<ColorRgba> colors) => ColorPanel.SetSavedColors(colors);

    /// <summary>
    /// Saves the currently selected gradient using the configured FIFO capacity.
    /// </summary>
    public void SaveSelectedGradient() => GradientPanel.SaveSelectedGradient();

    /// <summary>
    /// Replaces the saved-gradient list while retaining only the newest items fitting the capacity.
    /// </summary>
    public void SetSavedGradients(IEnumerable<ColorGradient> gradients) => GradientPanel.SetSavedGradients(gradients);

    private void OnColorModeClicked(object? sender, EventArgs e) => Mode = ColorPickerMode.Color;

    private void OnGradientModeClicked(object? sender, EventArgs e) => Mode = ColorPickerMode.Gradient;

    private void OnPaletteModeClicked(object? sender, EventArgs e) => Mode = ColorPickerMode.Palette;

    private void OnColorPanelChanged(ColorRgba color)
    {
        if (isSynchronizing) return;

        isSynchronizing = true;
        SetValue(SelectedColorProperty, color);
        PalettePanel.SelectedColor = color;

        if (Mode == ColorPickerMode.Gradient)
        {
            GradientPanel.SetActiveStopColor(color);
            SetValue(SelectedGradientProperty, GradientPanel.SelectedGradient);
        }

        isSynchronizing = false;

        UpdatePreview();
        SelectedColorChanged?.Invoke(color);

        if (Mode == ColorPickerMode.Gradient) SelectedGradientChanged?.Invoke(GradientPanel.SelectedGradient);
    }

    private void OnGradientPanelChanged(ColorGradient gradient)
    {
        if (isSynchronizing) return;

        Interlocked.Increment(ref gradientEffectRequestId);

        isSynchronizing = true;

        SetValue(SelectedGradientProperty, gradient);

        ColorRgba activeColor = GradientPanel.ActiveStopColor;

        SetValue(SelectedColorProperty, activeColor);

        ColorPanel.SelectedColor = activeColor;
        PalettePanel.SelectedColor = activeColor;
        isSynchronizing = false;

        UpdatePreview();

        SelectedGradientChanged?.Invoke(gradient);
        SelectedColorChanged?.Invoke(activeColor);
    }

    private void OnActiveStopColorChanged(ColorRgba color)
    {
        if (isSynchronizing) return;

        isSynchronizing = true;

        SetValue(SelectedColorProperty, color);

        ColorPanel.SelectedColor = color;
        PalettePanel.SelectedColor = color;
        isSynchronizing = false;

        UpdatePreview();

        SelectedColorChanged?.Invoke(color);
    }

    private void OnPaletteColorChanged(ColorRgba color)
    {
        if (isSynchronizing) return;

        isSynchronizing = true;

        SetValue(SelectedColorProperty, color);

        ColorPanel.SelectedColor = color;
        isSynchronizing = false;

        UpdatePreview();

        SelectedColorChanged?.Invoke(color);
    }

    private void OnColorPresetRequested(ColorEffectSettings settings) =>
        SelectedColor = ColorEffects.Apply(SelectedColor, settings);

    private async void OnGradientPresetRequested(ColorEffectSettings settings)
    {
        int requestId = Interlocked.Increment(ref gradientEffectRequestId);
        ColorGradient source = SelectedGradient;

        try
        {
            ColorGradient effected = await Task.Run(() => ColorEffects.Apply(source, settings));

            if (requestId != Volatile.Read(ref gradientEffectRequestId)) return;

            await MainThread.InvokeOnMainThreadAsync(() => SetGradient(effected));
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"ColorPicker gradient effect failed: {exception}");
        }
    }

    private void OnSavedGradientsChanged(IReadOnlyList<ColorGradient> gradients)
    {
        OnPropertyChanged(nameof(SavedGradients));
        SavedGradientsChanged?.Invoke(gradients);
    }

    private void OnPaletteChanged(IReadOnlyList<ColorRgba> palette)
    {
        if (!isSynchronizing) SelectedPaletteChanged?.Invoke(palette);
    }

    private async void OnPaletteUseAsGradient(ColorGradient gradient)
    {
        int requestId = Interlocked.Increment(ref gradientEffectRequestId);

        try
        {
            ColorGradient normalized = await Task.Run(() => gradient.Normalize());

            if (requestId != Volatile.Read(ref gradientEffectRequestId)) return;

            await MainThread.InvokeOnMainThreadAsync(() => SetGradient(normalized));
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"ColorPicker palette-to-gradient conversion failed: {exception}");
        }
    }

    private void OnComplementaryClicked(object? sender, EventArgs e)
    {
        if (Mode == ColorPickerMode.Gradient)
        {
            ColorRgba next = GradientPanel.ActiveStopColor.GetComplementaryColor();

            isSynchronizing = true;
            GradientPanel.SetActiveStopColor(next);

            SetValue(SelectedGradientProperty, GradientPanel.SelectedGradient);
            SetValue(SelectedColorProperty, next);

            ColorPanel.SelectedColor = next;
            PalettePanel.SelectedColor = next;
            isSynchronizing = false;

            SelectedColorChanged?.Invoke(next);
            SelectedGradientChanged?.Invoke(GradientPanel.SelectedGradient);
        }
        else
        {
            SelectedColor = SelectedColor.GetComplementaryColor();
        }

        UpdatePreview();
    }

    private void UpdateModeVisuals()
    {
        bool colorMode = Mode == ColorPickerMode.Color;
        bool gradientMode = Mode == ColorPickerMode.Gradient;
        bool paletteMode = Mode == ColorPickerMode.Palette;

        ColorPanel.IsVisible = colorMode;
        GradientPanel.IsVisible = gradientMode;
        PalettePanel.IsVisible = paletteMode;

        ModeDescriptionLabel.Text = Mode switch
        {
            ColorPickerMode.Color => "Выберите сплошной цвет",
            ColorPickerMode.Gradient => "Настройте точки и геометрию градиента",
            ColorPickerMode.Palette => "Соберите палитру по цветовому кругу",
            _ => "Выберите цвет"
        };

        Color accent = ColorPickerColors.Get(ColorPickerColorKeys.Accent);
        Color activeSurface = ColorPickerColors.ForTheme(ColorPickerColorKeys.AccentSoftLight, ColorPickerColorKeys.AccentSoftDark);
        Color inactiveSurface = ColorPickerColors.Get(ColorPickerColorKeys.Transparent);
        Color inactiveText = ColorPickerColors.ForTheme(ColorPickerColorKeys.SecondaryTextLight, ColorPickerColorKeys.SecondaryTextDark);

        SetModeButtonState(ColorModeButton, colorMode, accent, activeSurface, inactiveSurface, inactiveText);
        SetModeButtonState(GradientModeButton, gradientMode, accent, activeSurface, inactiveSurface, inactiveText);
        SetModeButtonState(PaletteModeButton, paletteMode, accent, activeSurface, inactiveSurface, inactiveText);
    }

    private static void SetModeButtonState(Button button, bool selected, Color accent, Color activeSurface, Color inactiveSurface, Color inactiveText)
    {
        button.BackgroundColor = selected ? activeSurface : inactiveSurface;
        button.TextColor = selected ? accent : inactiveText;
        button.BorderColor = selected ? accent : ColorPickerColors.Get(ColorPickerColorKeys.Transparent);
    }

    private void UpdatePreview()
    {
        SelectedColorPreview.BackgroundColor = new Color(SelectedColor.R, SelectedColor.G, SelectedColor.B, SelectedColor.A);

        ColorGradient gradient = Mode == ColorPickerMode.Gradient
            ? SelectedGradient
            : new ColorGradient
            {
                Stops = new[]
                {
                    new CoreGradientStop(0, SelectedColor),
                    new CoreGradientStop(1, SelectedColor)
                }
            };

        previewDrawable.SetGradient(gradient);
        GradientPreviewCanvas.Invalidate();
    }
}
