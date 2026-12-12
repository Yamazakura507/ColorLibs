using ColorCoreLib.Enums;
using ColorCoreLib.Extensions;
using ColorCoreLib.Models;
using ColorCoreLib.Services;
using CoreGradientStop = ColorCoreLib.Models.GradientStop;
using IKP.ThemeLibs.ColorPicker.Resources;
using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;
using ColorPicker.Maui.Enums;
using System.Diagnostics;
using ColorPicker.Maui.Services;
using ColorPicker.Maui.Models;

namespace IKP.ThemeLibs.ColorPicker.Controls;

/// <summary>
/// Compact designer-oriented color, gradient and harmony picker.
/// XAML owns the complete visual tree while child editors remain reusable controls.
/// </summary>
public partial class ColorPickerView : ContentView
{
    private readonly ColorPickerPreviewController previewController;
    internal bool isSynchronizing;
    private int gradientEffectRequestId; 

    private SynchronizationScope SuppressSynchronization() => new(this);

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
    /// Gets the show mode selector value.
    /// </summary>
    public bool ShowModeSelector
    {
        get => (bool)GetValue(ShowModeSelectorProperty);
        set => SetValue(ShowModeSelectorProperty, value);
    }

    /// <summary>
    /// Gets or sets whether numeric RGBA channel entries are displayed.
    /// </summary>
    public bool ShowChannelEntries
    {
        get => (bool)GetValue(ShowChannelEntriesProperty);
        set => SetValue(ShowChannelEntriesProperty, value);
    }

    /// <summary>
    /// Gets or sets a custom title for the picker header. When empty, the title follows the active mode.
    /// </summary>
    public string? HeaderTitle
    {
        get => (string?)GetValue(HeaderTitleProperty);
        set => SetValue(HeaderTitleProperty, value);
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
    /// Identifies the bindable property associated with ShowModeSelector.
    /// </summary>
    public static readonly BindableProperty ShowModeSelectorProperty = BindableProperty.Create(
        nameof(ShowModeSelector), typeof(bool), typeof(ColorPickerView), true,
        propertyChanged: (bindable, _, value) =>
            ((ColorPickerView)bindable).ModeTabsGrid.IsVisible = (bool)value);

    /// <summary>
    /// Identifies the bindable property associated with ShowChannelEntries.
    /// </summary>
    public static readonly BindableProperty ShowChannelEntriesProperty = BindableProperty.Create(
        nameof(ShowChannelEntries), typeof(bool), typeof(ColorPickerView), true,
        propertyChanged: (bindable, _, _) =>
            ((ColorPickerView)bindable).ApplyChannelEntryVisibility());

    /// <summary>
    /// Identifies the bindable property associated with HeaderTitle.
    /// </summary>
    public static readonly BindableProperty HeaderTitleProperty = BindableProperty.Create(
        nameof(HeaderTitle), typeof(string), typeof(ColorPickerView), null,
        propertyChanged: (bindable, _, _) =>
            ((ColorPickerView)bindable).UpdateHeaderTitle());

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

        previewController = new ColorPickerPreviewController(Dispatcher, SelectedColorPreview, GradientPreviewCanvas);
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

        ApplyChannelEntryVisibility();

        using (SuppressSynchronization())
        {
            ColorPanel.SelectedColor = SelectedColor;

            GradientPanel.SetGradient(SelectedGradient, raiseEvent: false);

            PalettePanel.SelectedColor = SelectedColor;
        }

        UpdateModeVisuals();
        UpdatePreviewImmediately();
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
        
        if (newValue is ColorRgba color) control.SynchronizeSelection(color, SelectionOrigin.External);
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
        if (oldValue is ColorGradient previous && AreGradientsEquivalent(previous, gradient)) return;

        Interlocked.Increment(ref control.gradientEffectRequestId);
        control.SynchronizeGradient(gradient, raiseEvents: true);
    }

    private static bool AreGradientsEquivalent(ColorGradient first, ColorGradient second)
    {
        const float epsilon = 0.0001f;

        if (first.Type != second.Type || first.Interpolation != second.Interpolation ||
            first.Repeat != second.Repeat || first.Reflect != second.Reflect ||
            Math.Abs(first.AngleDegrees - second.AngleDegrees) > epsilon ||
            Math.Abs(first.CenterX - second.CenterX) > epsilon ||
            Math.Abs(first.CenterY - second.CenterY) > epsilon ||
            Math.Abs(first.Radius - second.Radius) > epsilon ||
            first.Stops.Count != second.Stops.Count) return false;

        for (int i = 0; i < first.Stops.Count; i++)
        {
            CoreGradientStop left = first.Stops[i];
            CoreGradientStop right = second.Stops[i];

            if (Math.Abs(left.Offset - right.Offset) > epsilon || !left.Color.Equals(right.Color)) return false;
        }

        return true;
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

        using (SuppressSynchronization())
        {
            GradientPanel.SetGradient(gradient, raiseEvent: false);

            effectiveGradient = GradientPanel.SelectedGradient;
            activeColor = GradientPanel.ActiveStopColor;

            SetValue(SelectedGradientProperty, effectiveGradient);
            SetValue(SelectedColorProperty, activeColor);

            ColorPanel.SelectedColor = activeColor;
            PalettePanel.SelectedColor = activeColor;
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

    /// <summary>
    /// Applies a child/external selection through one source-aware synchronization transaction.
    /// The originating editor is not written back to itself; dependent editors are updated once,
    /// and gradient-stop propagation is reserved for sources that historically edit the active stop.
    /// </summary>
    private void SynchronizeSelection(
        ColorRgba color,
        SelectionOrigin origin,
        ColorGradient? gradient = null,
        bool synchronizeColor = true,
        bool refreshPreview = true)
    {
        if (isSynchronizing) return;

        bool updateActiveGradientStop = Mode == ColorPickerMode.Gradient && origin is SelectionOrigin.External or SelectionOrigin.ColorPanel;
        ColorGradient? gradientToPublish = null;

        using (SuppressSynchronization())
        {
            if (synchronizeColor)
            {
                if (origin != SelectionOrigin.External) SetValue(SelectedColorProperty, color);
                if (origin != SelectionOrigin.ColorPanel) ColorPanel.SelectedColor = color;
                if (origin != SelectionOrigin.PalettePanel) PalettePanel.SelectedColor = color;
            }
            if (origin == SelectionOrigin.GradientPanel)
            {
                gradientToPublish = gradient ?? GradientPanel.SelectedGradient;

                SetValue(SelectedGradientProperty, gradientToPublish);
            }
            else if (updateActiveGradientStop)
            {
                GradientPanel.SetActiveStopColor(color);

                gradientToPublish = GradientPanel.SelectedGradient;

                SetValue(SelectedGradientProperty, gradientToPublish);
            }
        }

        if (refreshPreview) UpdatePreview();
        if (synchronizeColor) SelectedColorChanged?.Invoke(color);
        if (gradientToPublish is not null) SelectedGradientChanged?.Invoke(gradientToPublish);
    }

    private void OnColorPanelChanged(ColorRgba color) => SynchronizeSelection(color, SelectionOrigin.ColorPanel);

    private static bool ChangesOnlyGradientGeometry(ColorGradient first, ColorGradient second)
    {
        const float epsilon = 0.0001f;

        return first.Type == second.Type &&
               first.Interpolation == second.Interpolation &&
               Math.Abs(first.AngleDegrees - second.AngleDegrees) <= epsilon &&
               first.Repeat == second.Repeat &&
               first.Reflect == second.Reflect &&
               first.Stops.SequenceEqual(second.Stops);
    }

    private void OnGradientPanelChanged(ColorGradient gradient)
    {
        if (isSynchronizing) return;

        Interlocked.Increment(ref gradientEffectRequestId);

        ColorRgba activeColor = GradientPanel.ActiveStopColor;
        bool activeColorChanged = !activeColor.Equals(SelectedColor);
        bool geometryOnly = ChangesOnlyGradientGeometry(SelectedGradient, gradient);

        SynchronizeSelection(
            activeColor,
            SelectionOrigin.GradientPanel,
            gradient,
            synchronizeColor: activeColorChanged,
            refreshPreview: !geometryOnly);
    }

    private void OnActiveStopColorChanged(ColorRgba color) => SynchronizeSelection(color, SelectionOrigin.ActiveGradientStop);

    private void OnPaletteColorChanged(ColorRgba color) => SynchronizeSelection(color, SelectionOrigin.PalettePanel);

    private void OnColorPresetRequested(ColorEffectSettings settings) => SelectedColor = ColorEffects.Apply(SelectedColor, settings);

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

            using (SuppressSynchronization()) GradientPanel.SetActiveStopColor(next);
            SynchronizeSelection(next, SelectionOrigin.GradientPanel, GradientPanel.SelectedGradient);
        }
        else
        {
            SelectedColor = SelectedColor.GetComplementaryColor();
        }
    }

    private void ApplyChannelEntryVisibility()
    {
        if (ColorPanel is not null) ColorPanel.ShowChannelEntries = ShowChannelEntries;
        if (GradientPanel is not null) GradientPanel.ShowChannelEntries = ShowChannelEntries;
    }

    private void UpdateHeaderTitle()
    {
        if (ModeTitleLabel is null) return;

        ModeTitleLabel.Text = string.IsNullOrWhiteSpace(HeaderTitle)
            ? Mode switch
            {
                ColorPickerMode.Color => "ОДНОЦВЕТНЫЙ РЕЖИМ",
                ColorPickerMode.Gradient => "ГРАДИЕНТ",
                ColorPickerMode.Palette => "ПАЛИТРА",
                _ => "ЦВЕТ"
            }
            : HeaderTitle!.Trim().ToUpperInvariant();
    }

    private void UpdateModeVisuals()
    {
        bool colorMode = Mode == ColorPickerMode.Color;
        bool gradientMode = Mode == ColorPickerMode.Gradient;
        bool paletteMode = Mode == ColorPickerMode.Palette;

        if (ColorPanel is not null) ColorPanel.IsVisible = colorMode;
        if (GradientPanel is not null) GradientPanel.IsVisible = gradientMode;
        if (PalettePanel is not null) PalettePanel.IsVisible = paletteMode;

        UpdateHeaderTitle();

        ModeDescriptionLabel.Text = Mode switch
        {
            ColorPickerMode.Color => "Выберите сплошной цвет",
            ColorPickerMode.Gradient => "Настройте точки и геометрию градиента",
            ColorPickerMode.Palette => "Соберите палитру по цветовому кругу",
            _ => "Выберите цвет"
        };

        SetModeButtonState(ColorModeButton, colorMode);
        SetModeButtonState(GradientModeButton, gradientMode);
        SetModeButtonState(PaletteModeButton, paletteMode);
    }

    private static void SetModeButtonState(Button button, bool selected) => VisualStateManager.GoToState(button, selected ? "Selected" : "Normal");

    private void UpdatePreview() => previewController.Schedule(Mode, SelectedColor, SelectedGradient);

    private void UpdatePreviewImmediately() => previewController.RefreshImmediately(Mode, SelectedColor, SelectedGradient);
}
