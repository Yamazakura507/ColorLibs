using System.Collections.ObjectModel;
using ColorCoreLib.Enums;
using ColorCoreLib.Models;
using ColorCoreLib.Services;
using ColorPicker.Maui.Models;
using ColorPicker.Maui.Resources.ExtensionResources;
using ColorPicker.Maui.Services.Drawables;
using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;
using CoreGradientStop = ColorCoreLib.Models.GradientStop;

namespace IKP.ThemeLibs.ColorPicker.Controls;

/// <summary>
/// Compact multi-stop gradient editor. Stops are edited directly on an outlined rounded
/// gradient rail; right-click or touch-and-hold opens a contextual color editor.
/// Only geometry controls relevant to the selected gradient type are displayed.
/// </summary>
public partial class ColorPickerGradientPanel : ContentView
{
    private readonly GradientStopDrawable drawable = new();
    private readonly List<CoreGradientStop> stops = [];
    private readonly List<(string Name, ColorGradient Gradient)> defaultGradients = [];
    private readonly List<ColorGradient> savedGradients = [];
    private readonly List<string> savedGradientNames = [];
    private readonly ObservableCollection<GradientSwatchItem> gradientSwatches = [];
    private GradientType? renderedGradientType;
    private ColorInterpolation? renderedInterpolation;
    private IDispatcherTimer? holdTimer;
    private int selectedStopIndex;
    private bool isUpdating;
    private bool isDragging;
    private Point lastPointer;

    /// <summary>
    /// Raised after gradient data changes.
    /// </summary>
    public event Action<ColorGradient>? GradientChanged;

    /// <summary>
    /// Raised when the selected stop changes.
    /// </summary>
    public event Action<ColorRgba>? ActiveStopColorChanged;

    /// <summary>
    /// Raised when the user requests a preset to be applied to every gradient stop.
    /// </summary>
    public event Action<ColorEffectSettings>? PresetRequested;

    /// <summary>
    /// Raised after the saved-gradient collection changes.
    /// </summary>
    public event Action<IReadOnlyList<ColorGradient>>? SavedGradientsChanged;

    /// <summary>
    /// Gets or sets the gradient being edited.
    /// </summary>
    public ColorGradient SelectedGradient
    {
        get => (ColorGradient)GetValue(SelectedGradientProperty);
        set => SetValue(SelectedGradientProperty, value);
    }

    /// <summary>
    /// Gets or sets the maximum number of gradient stops (2–32).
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
    /// Gets the user-saved gradients in oldest-to-newest order. Built-in presets are excluded.
    /// </summary>
    public IReadOnlyList<ColorGradient> SavedGradients => savedGradients.AsReadOnly();

    /// <summary>
    /// Gets the color at the currently selected stop.
    /// </summary>
    public ColorRgba ActiveStopColor => stops.Count == 0 ? ColorRgba.Black : stops[Math.Clamp(selectedStopIndex, 0, stops.Count - 1)].Color;

    /// <summary>
    /// Gets the zero-based selected stop index.
    /// </summary>
    public int ActiveStopIndex => selectedStopIndex;

    /// <summary>
    /// Identifies the current gradient.
    /// </summary>
    public static readonly BindableProperty SelectedGradientProperty = BindableProperty.Create(
        nameof(SelectedGradient), typeof(ColorGradient), typeof(ColorPickerGradientPanel),
        new ColorGradient(), propertyChanged: OnSelectedGradientChanged);

    /// <summary>
    /// Bindable maximum number of stops in the edited gradient. Defaults to 10.
    /// </summary>
    public static readonly BindableProperty MaxColorGradientProperty = BindableProperty.Create(
        nameof(MaxColorGradient), typeof(int), typeof(ColorPickerGradientPanel), 10,
        propertyChanged: OnMaxColorGradientChanged,
        coerceValue: (_, value) => Math.Clamp((int)value, 2, 32));

    /// <summary>
    /// Bindable maximum number of saved gradients. Defaults to 20.
    /// </summary>
    public static readonly BindableProperty MaxSaveGradientProperty = BindableProperty.Create(
        nameof(MaxSaveGradient), typeof(int), typeof(ColorPickerGradientPanel), 20,
        propertyChanged: OnMaxSaveGradientChanged,
        coerceValue: (_, value) => Math.Clamp((int)value, 0, 256));

    /// <summary>
    /// Gets the built-in designer gradients. These are presets, not user-saved items.
    /// </summary>
    public IReadOnlyList<ColorGradient> DefaultGradients => defaultGradients.Select(item => item.Gradient).ToArray();

    /// <summary>
    /// Creates the editor and initializes its default two-stop gradient.
    /// </summary>
    public ColorPickerGradientPanel()
    {
        InitializeComponent();

        GradientStopCanvas.Drawable = drawable;

        BuildGradientTypeChoices();
        BuildInterpolationChoices();
        BuildGradientPresetActions();

        AngleControl.ValueChanged += OnAngleChanged;
        GeometryControl.GradientChanged += OnGeometryChanged;
        StopColorEditor.ColorChanged += OnStopColorChanged;

        UpdateRepeatReflectButtons();

        SeedDefaultGradients();
        BuildSavedGradientButtons();
        SetGradient(CreateDefaultGradient(), raiseEvent: false);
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

    private void BuildGradientTypeChoices()
    {
        renderedGradientType = SelectedGradient.Type;

        GradientTypeChoices.Children.Clear();

        (string, string, GradientType)[] buttons =
        [
            (ColorPickerImageKeys.GradientLinear, "Линейный градиент", GradientType.Linear),
            (ColorPickerImageKeys.GradientRadial, "Радиальный градиент", GradientType.Radial),
            (ColorPickerImageKeys.GradientConic, "Конический градиент", GradientType.Conic),
            (ColorPickerImageKeys.GradientDiamond, "Ромбический градиент", GradientType.Diamond),
            (ColorPickerImageKeys.GradientReflected, "Отражённый градиент", GradientType.Reflected),
            (ColorPickerImageKeys.GradientSpiral, "Спиральный градиент", GradientType.Spiral)
        ];

        foreach ((string key, string title, GradientType type) in buttons)
        {
            AddChoiceButton(GradientTypeChoices, key, title, SelectedGradient.Type == type, () => SelectGradientType(type));
        }
    }

    private void BuildInterpolationChoices()
    {
        renderedInterpolation = SelectedGradient.Interpolation;

        InterpolationChoices.Children.Clear();

        (string, string, ColorInterpolation)[] buttons =
        [
            (ColorPickerImageKeys.InterpolationSrgb, "Интерполяция sRGB", ColorInterpolation.Srgb),
            (ColorPickerImageKeys.InterpolationLinear, "Линейный RGB", ColorInterpolation.LinearRgb),
            (ColorPickerImageKeys.InterpolationHsl, "Интерполяция HSL", ColorInterpolation.Hsl),
            (ColorPickerImageKeys.InterpolationOklab, "Интерполяция OKLab", ColorInterpolation.Oklab)
        ];

        foreach ((string key, string title, ColorInterpolation interpolation) in buttons)
        {
            AddChoiceButton(InterpolationChoices, key, title, SelectedGradient.Interpolation == interpolation, () => SelectInterpolation(interpolation));
        }
    }

    private static void AddChoiceButton(FlexLayout host, string imageKey, string description, bool selected, Action action)
    {
        Color accent = ColorPickerColors.Get(ColorPickerColorKeys.Accent);

        ImageButton button = new ()
        {
            Source = ColorPickerImages.Get(imageKey),
            WidthRequest = 34,
            HeightRequest = 32,
            MinimumWidthRequest = 34,
            MinimumHeightRequest = 32,
            Padding = 7,
            Margin = new Thickness(0, 0, 4, 0),
            CornerRadius = 8,
            BackgroundColor = selected
                ? ColorPickerColors.ForTheme(ColorPickerColorKeys.AccentSoftLight, ColorPickerColorKeys.AccentSoftDark)
                : Colors.Transparent,
            BorderColor = selected ? accent : Colors.Transparent,
            BorderWidth = selected ? 1 : 0,
            AutomationId = imageKey
        };

        SemanticProperties.SetDescription(button, description);

        button.Clicked += (_, _) => action();

        host.Children.Add(button);
    }

    private void SelectGradientType(GradientType type)
    {
        if (isUpdating || SelectedGradient.Type == type) return;

        CommitGradient(SelectedGradient with { Type = type });
        UpdateGeometryVisibility(type);
        BuildGradientTypeChoices();
    }

    private void SelectInterpolation(ColorInterpolation interpolation)
    {
        if (isUpdating || SelectedGradient.Interpolation == interpolation) return;

        CommitGradient(SelectedGradient with { Interpolation = interpolation });
        BuildInterpolationChoices();
    }

    private static IReadOnlyList<(string Name, ColorGradient Gradient)> CreateDefaultSavedGradients() =>
        new (string Name, ColorGradient Gradient)[]
        {
            ("Закат", new ColorGradient
            {
                Type = GradientType.Linear,
                AngleDegrees = 32,
                Interpolation = ColorInterpolation.Oklab,
                Stops = new CoreGradientStop[]
                {
                    new(0f, ColorRgba.FromHex("#38205F")),
                    new(0.38f, ColorRgba.FromHex("#B23A72")),
                    new(0.72f, ColorRgba.FromHex("#F07845")),
                    new(1f, ColorRgba.FromHex("#FFD479"))
                }
            }),
            ("Океан", new ColorGradient
            {
                Type = GradientType.Radial,
                CenterX = 0.48f, CenterY = 0.46f, Radius = 0.78f,
                Interpolation = ColorInterpolation.Oklab,
                Stops = new CoreGradientStop[]
                {
                    new(0f, ColorRgba.FromHex("#D9F7FF")),
                    new(0.34f, ColorRgba.FromHex("#47B5D1")),
                    new(0.72f, ColorRgba.FromHex("#126782")),
                    new(1f, ColorRgba.FromHex("#092B45"))
                }
            }),
            ("Аврора", new ColorGradient
            {
                Type = GradientType.Conic,
                AngleDegrees = 218, CenterX = 0.5f, CenterY = 0.5f,
                Interpolation = ColorInterpolation.Oklab,
                Stops = new CoreGradientStop[]
                {
                    new(0f, ColorRgba.FromHex("#122B58")),
                    new(0.24f, ColorRgba.FromHex("#35C9A5")),
                    new(0.48f, ColorRgba.FromHex("#93E5AB")),
                    new(0.72f, ColorRgba.FromHex("#8C63C7")),
                    new(1f, ColorRgba.FromHex("#122B58"))
                }
            }),
            ("Лес", new ColorGradient
            {
                Type = GradientType.Diamond,
                CenterX = 0.52f, CenterY = 0.5f, Radius = 0.86f,
                Interpolation = ColorInterpolation.LinearRgb,
                Stops = new CoreGradientStop[]
                {
                    new(0f, ColorRgba.FromHex("#D9ED92")),
                    new(0.42f, ColorRgba.FromHex("#548C52")),
                    new(1f, ColorRgba.FromHex("#173C35"))
                }
            }),
            ("Конфетти", new ColorGradient
            {
                Type = GradientType.Reflected,
                AngleDegrees = 42, Interpolation = ColorInterpolation.Hsl, Reflect = true,
                Stops = new CoreGradientStop[]
                {
                    new(0f, ColorRgba.FromHex("#FF5D8F")),
                    new(0.32f, ColorRgba.FromHex("#FFB86B")),
                    new(0.66f, ColorRgba.FromHex("#8E7CFF")),
                    new(1f, ColorRgba.FromHex("#4EDBD2"))
                }
            }),
            ("Туманность", new ColorGradient
            {
                Type = GradientType.Spiral,
                AngleDegrees = 115, CenterX = 0.46f, CenterY = 0.54f, Radius = 0.9f,
                Interpolation = ColorInterpolation.Oklab,
                Stops = new CoreGradientStop[]
                {
                    new(0f, ColorRgba.FromHex("#F6C8FF")),
                    new(0.28f, ColorRgba.FromHex("#A66CFF")),
                    new(0.62f, ColorRgba.FromHex("#543B9B")),
                    new(1f, ColorRgba.FromHex("#10172F"))
                }
            })
        };

    private void SeedDefaultGradients()
    {
        defaultGradients.Clear();

        foreach ((string Name, ColorGradient Gradient) preset in CreateDefaultSavedGradients())
        {
            ColorGradient normalized = preset.Gradient.Normalize();

            defaultGradients.Add((preset.Name, normalized with
            {
                Stops = FitStops(normalized.Stops, MaxColorGradient)
            }));
        }
    }

    private static void OnMaxColorGradientChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((ColorPickerGradientPanel)bindable).ApplyStopLimit();

    private static void OnMaxSaveGradientChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ColorPickerGradientPanel control = (ColorPickerGradientPanel)bindable;

        while (control.savedGradients.Count > (int)newValue)
        {
            control.savedGradients.RemoveAt(0);
            control.savedGradientNames.RemoveAt(0);
        }

        control.BuildSavedGradientButtons();
        control.SavedGradientsChanged?.Invoke(control.SavedGradients);
    }

    private void ApplyStopLimit()
    {
        for (int index = 0; index < defaultGradients.Count; index++)
        {
            (string Name, ColorGradient Gradient) preset = defaultGradients[index];

            defaultGradients[index] = (preset.Name, preset.Gradient with
            {
                Stops = FitStops(preset.Gradient.Stops, MaxColorGradient)
            });
        }

        for (int index = 0; index < savedGradients.Count; index++)
        {
            ColorGradient gradient = savedGradients[index];

            savedGradients[index] = gradient with
            {
                Stops = FitStops(gradient.Stops, MaxColorGradient)
            };
        }

        BuildSavedGradientButtons();

        if (stops.Count <= MaxColorGradient) return;

        IReadOnlyList<CoreGradientStop> limited = FitStops(stops, MaxColorGradient);

        stops.Clear();
        stops.AddRange(limited);

        selectedStopIndex = Math.Clamp(selectedStopIndex, 0, stops.Count - 1);

        CommitStops();
    }

    private static IReadOnlyList<CoreGradientStop> FitStops(IReadOnlyList<CoreGradientStop> source, int maximum)
    {
        if (source.Count <= maximum) return source.ToArray();

        List<CoreGradientStop> result = new (maximum);

        for (int index = 0; index < maximum; index++)
        {
            int sourceIndex = (int)Math.Round(index * (source.Count - 1d) / (maximum - 1d));

            result.Add(source[sourceIndex]);
        }

        return result;
    }

    private void BuildGradientPresetActions()
    {
        GradientPresetActions.Children.Clear();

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
            AddChoiceButton(GradientPresetActions, key, title, false, () => PresetRequested?.Invoke(ColorEffects.Preset(preset)));
        }
    }

    private static void OnSelectedGradientChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ColorPickerGradientPanel control = (ColorPickerGradientPanel)bindable;

        if (!control.isUpdating && newValue is ColorGradient gradient) control.SetGradient(gradient, raiseEvent: false);
    }

    /// <summary>
    /// Sets the gradient and updates all editors without creating a change event.
    /// </summary>
    public void SetGradient(ColorGradient gradient, bool raiseEvent = true)
    {
        ArgumentNullException.ThrowIfNull(gradient);

        ColorGradient normalized = gradient.Normalize();

        if (normalized.Repeat && normalized.Reflect) normalized = normalized with { Reflect = false };

        normalized = normalized with { Stops = FitStops(normalized.Stops, MaxColorGradient) };

        stops.Clear();
        stops.AddRange(normalized.Stops);

        selectedStopIndex = Math.Clamp(selectedStopIndex, 0, stops.Count - 1);

        isUpdating = true;

        SetValue(SelectedGradientProperty, normalized);

        AngleControl.Value = normalized.AngleDegrees;
        isUpdating = false;

        UpdateGeometryVisibility(normalized.Type);
        GeometryControl.SetGradient(normalized);

        if (renderedGradientType != normalized.Type) BuildGradientTypeChoices();
        if (renderedInterpolation != normalized.Interpolation) BuildInterpolationChoices();

        UpdateRepeatReflectButtons();
        RefreshPreview();

        if (raiseEvent) GradientChanged?.Invoke(SelectedGradient);
        else ActiveStopColorChanged?.Invoke(ActiveStopColor);
    }

    /// <summary>
    /// Changes the active stop color and emits a gradient update.
    /// </summary>
    public void SetActiveStopColor(ColorRgba color)
    {
        if (stops.Count == 0) return;

        int index = Math.Clamp(selectedStopIndex, 0, stops.Count - 1);

        stops[index] = stops[index] with { Color = color.Clamp() };

        CommitStops();
    }

    /// <summary>
    /// Saves the current gradient, moving an existing equivalent entry to the newest position.
    /// </summary>
    public void SaveSelectedGradient()
    {
        if (MaxSaveGradient <= 0) return;

        ColorGradient snapshot = SelectedGradient with { Stops = stops.ToArray() };

        int existing = savedGradients.FindIndex(item => AreGradientsEqual(item, snapshot));

        if (existing >= 0)
        {
            savedGradients.RemoveAt(existing);
            savedGradientNames.RemoveAt(existing);
        }

        while (savedGradients.Count >= MaxSaveGradient)
        {
            savedGradients.RemoveAt(0);
            savedGradientNames.RemoveAt(0);
        }

        savedGradients.Add(snapshot);
        savedGradientNames.Add("Мой градиент");

        BuildSavedGradientButtons();

        SavedGradientsChanged?.Invoke(SavedGradients);
    }

    /// <summary>
    /// Replaces the saved-gradient collection, retaining only the newest entries fitting the capacity.
    /// </summary>
    public void SetSavedGradients(IEnumerable<ColorGradient> gradients)
    {
        ArgumentNullException.ThrowIfNull(gradients);

        savedGradients.Clear();
        savedGradientNames.Clear();

        foreach (var gradient in gradients)
        {
            if (MaxSaveGradient <= 0) break;
            if (savedGradients.Count >= MaxSaveGradient)
            {
                savedGradients.RemoveAt(0);
                savedGradientNames.RemoveAt(0);
            }

            ColorGradient normalized = gradient.Normalize();
            ColorGradient fitted = normalized with { Stops = FitStops(normalized.Stops, MaxColorGradient) };

            savedGradients.Add(fitted);
            savedGradientNames.Add($"{GetGradientTypeName(fitted.Type)} · {fitted.Stops.Count} цветов");
        }

        BuildSavedGradientButtons();
        SavedGradientsChanged?.Invoke(SavedGradients);
    }

    private static bool AreGradientsEqual(ColorGradient left, ColorGradient right) =>
        left.Type == right.Type &&
        left.Interpolation == right.Interpolation &&
        left.AngleDegrees == right.AngleDegrees &&
        left.CenterX == right.CenterX &&
        left.CenterY == right.CenterY &&
        left.Radius == right.Radius &&
        left.Repeat == right.Repeat &&
        left.Reflect == right.Reflect &&
        left.Stops.SequenceEqual(right.Stops);

    private static LinearGradientBrush CreateGradientPreviewBrush(ColorGradient gradient)
    {
        LinearGradientBrush brush = new ()
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 0)
        };

        foreach (CoreGradientStop stop in gradient.Stops)
            brush.GradientStops.Add(
                new Microsoft.Maui.Controls.GradientStop(new Color(stop.Color.R, stop.Color.G, stop.Color.B, stop.Color.A), stop.Offset));

        return brush;
    }

    private static string GetGradientTypeName(GradientType type) => type switch
    {
        GradientType.Linear => "Линейный",
        GradientType.Radial => "Радиальный",
        GradientType.Conic => "Конический",
        GradientType.Diamond => "Ромбический",
        GradientType.Reflected => "Отражённый",
        GradientType.Spiral => "Спиральный",
        _ => "Градиент"
    };

    /// <summary>
    /// Builds one wrap-enabled strip containing immutable built-in presets first,
    /// followed by user-saved gradients. The counter and FIFO capacity apply only
    /// to the user-saved collection.
    /// </summary>
    private void BuildSavedGradientButtons()
    {
        if (SavedGradientLayout is null) return;

        gradientSwatches.Clear();
        SavedGradientLayout.ItemsSource = gradientSwatches;
        SavedGradientsTitle.Text = $"Градиенты · сохранено {savedGradients.Count}/{MaxSaveGradient}";

        for (int index = 0; index < defaultGradients.Count; index++)
        {
            (string Name, ColorGradient Gradient) preset = defaultGradients[index];

            gradientSwatches.Add(new GradientSwatchItem(
                CreateGradientPreviewBrush(preset.Gradient),
                $"{preset.Name}. Встроенный градиент по умолчанию. Не учитывается в счётчике и не удаляется.",
                $"DefaultGradient_{index}_{preset.Gradient.Type}",
                preset.Gradient));
        }

        for (int index = 0; index < savedGradients.Count; index++)
        {
            ColorGradient gradient = savedGradients[index];

            gradientSwatches.Add(new GradientSwatchItem(
                CreateGradientPreviewBrush(gradient),
                $"{savedGradientNames[index]}. {gradient.Stops.Count} цветовых точек. Пользовательское сохранение.",
                $"SavedGradient_{index}_{gradient.Type}",
                gradient));
        }

        UpdateSavedGradientLayoutHeight();
    }

    private void OnGradientItemTapped(object? sender, TappedEventArgs e)
    {
        if (sender is BindableObject { BindingContext: GradientSwatchItem item }) SetGradient(item.Gradient);
    }

    /// <summary>
    /// Adjusts the grid column count and measured height to fit every wrapped row.
    /// </summary>
    private void OnSavedGradientLayoutSizeChanged(object? sender, EventArgs e) => UpdateSavedGradientLayoutHeight();

    private void UpdateSavedGradientLayoutHeight()
    {
        if (SavedGradientLayout is null || SavedGradientItemsLayout is null) return;

        const double itemWidth = 68;
        const double itemHeight = 40;
        const double horizontalSpacing = 6;
        const double verticalSpacing = 6;

        double availableWidth = SavedGradientLayout.Width;

        if (availableWidth <= 0) return;

        int columns = Math.Max(1, (int)Math.Floor((availableWidth + horizontalSpacing) / (itemWidth + horizontalSpacing)));

        if (SavedGradientItemsLayout.Span != columns) SavedGradientItemsLayout.Span = columns;

        int rows = gradientSwatches.Count == 0 ? 0 : (int)Math.Ceiling(gradientSwatches.Count / (double)columns);
        double requiredHeight = rows == 0 ? 0 : rows * itemHeight + (rows - 1) * verticalSpacing;

        if (Math.Abs(SavedGradientLayout.HeightRequest - requiredHeight) > 0.5) SavedGradientLayout.HeightRequest = requiredHeight;
    }

    private void OnSaveGradientClicked(object? sender, EventArgs e) => SaveSelectedGradient();

    private void OnRandomGradientClicked(object? sender, EventArgs e)
    {
        Random random = Random.Shared;
        GradientType[] types = Enum.GetValues<GradientType>();
        ColorInterpolation[] interpolations = Enum.GetValues<ColorInterpolation>();

        int stopCount = random.Next(2, MaxColorGradient + 1);

        if (MaxColorGradient > 2 && stopCount == stops.Count) stopCount = stopCount == MaxColorGradient ? 2 : stopCount + 1;

        GradientType type = types[random.Next(types.Length)];

        if (types.Length > 1 && type == SelectedGradient.Type)
        {
            int currentIndex = Array.IndexOf(types, type);

            type = types[(currentIndex + 1 + random.Next(types.Length - 1)) % types.Length];
        }

        ColorInterpolation interpolation = interpolations[random.Next(interpolations.Length)];
        ColorGradient generated = RandomColorGenerator.GenerateGradient(new GradientRandomCriteria
        {
            StopCount = stopCount,
            Type = type,
            Interpolation = interpolation,
            MinAngle = 0,
            MaxAngle = 360,
            Harmonious = random.Next(2) == 0
        }, random);
        int tilingMode = random.Next(3);
        ColorGradient gradient = generated with
        {
            AngleDegrees = random.Next(0, 360),
            CenterX = 0.15f + random.NextSingle() * 0.7f,
            CenterY = 0.15f + random.NextSingle() * 0.7f,
            Radius = 0.2f + random.NextSingle() * 0.8f,
            Repeat = tilingMode == 1,
            Reflect = tilingMode == 2
        };

        SetGradient(gradient);
    }

    private void UpdateGeometryVisibility(GradientType type)
    {
        bool needsAngle = type is GradientType.Linear or GradientType.Conic or GradientType.Reflected or GradientType.Spiral;
        bool needsCenter = type is GradientType.Radial or GradientType.Conic or GradientType.Diamond or GradientType.Spiral;
        bool needsRadius = type is GradientType.Radial or GradientType.Diamond or GradientType.Spiral;

        AngleControl.IsVisible = needsAngle;
        GeometryControl.IsVisible = needsCenter;
        GeometryControl.CanMoveCenter = needsCenter;
        GeometryControl.CanAdjustRadius = needsRadius;
        GeometryTitle.IsVisible = needsCenter;
        GeometryTitle.Text = needsRadius ? "Перетаскивайте центр и радиус" : "Перетаскивайте центр";
    }

    private void OnAngleChanged(float angle)
    {
        if (!isUpdating) CommitGradient(SelectedGradient with { AngleDegrees = angle });
    }

    private void OnGeometryChanged(ColorGradient gradient)
    {
        if (!isUpdating) CommitGradient(SelectedGradient with
            {
                CenterX = gradient.CenterX,
                CenterY = gradient.CenterY,
                Radius = gradient.Radius
            });
    }

    private void OnRepeatClicked(object? sender, EventArgs e)
    {
        if (isUpdating) return;

        bool enable = !SelectedGradient.Repeat;

        CommitGradient(SelectedGradient with { Repeat = enable, Reflect = false });
        UpdateRepeatReflectButtons();
    }

    private void OnReflectClicked(object? sender, EventArgs e)
    {
        if (isUpdating) return;

        bool enable = !SelectedGradient.Reflect;

        CommitGradient(SelectedGradient with { Reflect = enable, Repeat = false });
        UpdateRepeatReflectButtons();
    }

    private void UpdateRepeatReflectButtons()
    {
        if (RepeatButton is null || ReflectButton is null) return;

        Color accent = ColorPickerColors.Get(ColorPickerColorKeys.Accent);
        Color selectedSurface = ColorPickerColors.ForTheme(ColorPickerColorKeys.AccentSoftLight, ColorPickerColorKeys.AccentSoftDark);
        
        RepeatButton.BackgroundColor = SelectedGradient.Repeat ? selectedSurface : Colors.Transparent;
        RepeatButton.BorderColor = SelectedGradient.Repeat ? accent : Colors.Transparent;
        RepeatButton.BorderWidth = SelectedGradient.Repeat ? 1 : 0;
        ReflectButton.BackgroundColor = SelectedGradient.Reflect ? selectedSurface : Colors.Transparent;
        ReflectButton.BorderColor = SelectedGradient.Reflect ? accent : Colors.Transparent;
        ReflectButton.BorderWidth = SelectedGradient.Reflect ? 1 : 0;
    }

    private void CommitGradient(ColorGradient gradient)
    {
        isUpdating = true;

        SetValue(SelectedGradientProperty, gradient with { Stops = stops.ToArray() });

        isUpdating = false;

        GeometryControl.SetGradient(SelectedGradient);
        RefreshPreview();
        GradientChanged?.Invoke(SelectedGradient);
    }

    private void CommitStops() => CommitGradient(SelectedGradient with { Stops = stops.ToArray() });

    private void OnStartInteraction(object? sender, TouchEventArgs e)
    {
        StopHoldTimer();

        PointF[] touches = e.Touches.ToArray();

        if (touches.Length == 0 || GradientStopCanvas.Width <= 0) return;

        lastPointer = new Point(touches[0].X, touches[0].Y);

        float position = Math.Clamp((float)(lastPointer.X / GradientStopCanvas.Width), 0f, 1f);
        int nearest = FindNearestStop(position);

        if (nearest >= 0 && Math.Abs(stops[nearest].Offset - position) * GradientStopCanvas.Width <= 23) SelectStop(nearest);
        else AddStopAt(position);

        isDragging = true;

        StartHoldTimer();
    }

    private void OnDragInteraction(object? sender, TouchEventArgs e)
    {
        PointF[] touches = e.Touches.ToArray();

        if (!isDragging || touches.Length == 0 || GradientStopCanvas.Width <= 0) return;

        PointF point = touches[0];
        double dx = point.X - lastPointer.X;
        double dy = point.Y - lastPointer.Y;

        if (Math.Sqrt(dx * dx + dy * dy) > 6)
        {
            StopHoldTimer();

            lastPointer = new Point(point.X, point.Y);
        }

        float position = Math.Clamp((float)(point.X / GradientStopCanvas.Width), 0.001f, 0.999f);

        MoveSelectedStop(position);
    }

    private void OnEndInteraction(object? sender, TouchEventArgs e)
    {
        isDragging = false;

        StopHoldTimer();
    }

    private void StartHoldTimer()
    {
        holdTimer = Dispatcher.CreateTimer();
        holdTimer.Interval = TimeSpan.FromMilliseconds(560);
        holdTimer.IsRepeating = false;
        holdTimer.Tick += OnHoldTimerTick;

        holdTimer.Start();
    }

    private void OnHoldTimerTick(object? sender, EventArgs e)
    {
        StopHoldTimer();

        if (isDragging) ShowStopColorPopup();
    }

    private void StopHoldTimer()
    {
        if (holdTimer is null) return;

        holdTimer.Stop();
        holdTimer.Tick -= OnHoldTimerTick;
        holdTimer = null;
    }

    private int FindNearestStop(float position)
    {
        int index = -1;
        float distance = float.MaxValue;

        for (int i = 0; i < stops.Count; i++)
        {
            float next = MathF.Abs(stops[i].Offset - position);

            if (next < distance) 
            { 
                distance = next; 
                index = i; 
            }
        }

        return index;
    }

    private void SelectStop(int index)
    {
        selectedStopIndex = Math.Clamp(index, 0, stops.Count - 1);

        RefreshPreview();

        ActiveStopColorChanged?.Invoke(ActiveStopColor);
    }

    private void AddStopAt(float offset)
    {
        if (stops.Count >= MaxColorGradient) return;

        ColorRgba color = SelectedGradient.Sample(offset);
        CoreGradientStop stop = new (offset, color);

        stops.Add(stop);
        stops.Sort((a, b) => a.Offset.CompareTo(b.Offset));
        selectedStopIndex = stops.IndexOf(stop);

        RefreshPreview();

        ActiveStopColorChanged?.Invoke(ActiveStopColor);

        CommitStops();
    }

    private void AddStop()
    {
        if (stops.Count >= MaxColorGradient) return;

        float offset;

        if (selectedStopIndex < stops.Count - 1) offset = (stops[selectedStopIndex].Offset + stops[selectedStopIndex + 1].Offset) * 0.5f;
        else offset = (stops[selectedStopIndex - 1].Offset + stops[selectedStopIndex].Offset) * 0.5f;

        offset = Math.Clamp(offset, 0.001f, 0.999f);

        AddStopAt(offset);
    }

    private void RemoveSelectedStop() =>  RemoveStopAt(selectedStopIndex);

    private void RemoveStopAt(int index)
    {
        if (stops.Count <= 2 || index < 0 || index >= stops.Count) return;

        stops.RemoveAt(index);

        selectedStopIndex = Math.Clamp(index, 0, stops.Count - 1);

        RefreshPreview();
        ActiveStopColorChanged?.Invoke(ActiveStopColor);
        CommitStops();
    }

    private void MoveSelectedStop(float offset)
    {
        if (stops.Count < 2) return;

        offset = Math.Clamp(offset, 0.001f, 0.999f);

        CoreGradientStop stop = stops[selectedStopIndex] with { Offset = offset };

        stops.RemoveAt(selectedStopIndex);
        stops.Add(stop);
        stops.Sort((a, b) => a.Offset.CompareTo(b.Offset));

        selectedStopIndex = stops.IndexOf(stop);

        CommitStops();
    }

    private void OnAddStopClicked(object? sender, EventArgs e) => AddStop();

    private void OnRemoveStopClicked(object? sender, EventArgs e) => RemoveSelectedStop();

    private void OnDoubleTap(object? sender, TappedEventArgs e)
    {
        Point? point = e.GetPosition(GradientStopCanvas);

        if (point is null || GradientStopCanvas.Width <= 0) return;

        float trackWidth = Math.Max(1f, (float)GradientStopCanvas.Width - 4f);
        float position = Math.Clamp((float)(point.Value.X - 2f) / trackWidth, 0f, 1f);
        int nearest = FindNearestStop(position);

        if (nearest < 0) return;

        float pixelDistance = MathF.Abs(stops[nearest].Offset - position) * trackWidth;

        if (pixelDistance > 20f) return;

        if (stops.Count <= 2)
        {
            SelectStop(nearest);

            return;
        }

        RemoveStopAt(nearest);
    }

    private void OnSecondaryTap(object? sender, TappedEventArgs e)
    {
        Point? point = e.GetPosition(GradientStopCanvas);

        if (point is null || GradientStopCanvas.Width <= 0) return;

        float position = Math.Clamp((float)(point.Value.X / GradientStopCanvas.Width), 0f, 1f);
        int nearest = FindNearestStop(position);

        if (nearest >= 0) SelectStop(nearest);

        ShowStopColorPopup();
    }

    private void ShowStopColorPopup()
    {
        StopColorEditor.SelectedColor = ActiveStopColor;
        StopColorPopup.IsVisible = true;
    }

    private void OnStopColorChanged(ColorRgba color)
    {
        if (StopColorPopup.IsVisible) SetActiveStopColor(color);
    }

    private void OnCloseColorPopup(object? sender, EventArgs e) => StopColorPopup.IsVisible = false;

    private void RefreshPreview()
    {
        drawable.SetGradient(SelectedGradient with { Stops = stops.ToArray() }, selectedStopIndex);
        GradientStopCanvas.Invalidate();

        if (stops.Count == 0) return;

        CoreGradientStop selected = stops[Math.Clamp(selectedStopIndex, 0, stops.Count - 1)];

        SelectedStopLabel.Text = $"Точка {selectedStopIndex + 1} · {selected.Color.ToHex()}";
        StopCountLabel.Text = $"{stops.Count} / {MaxColorGradient}";
        AddStopButton.IsEnabled = stops.Count < MaxColorGradient;
        RemoveStopButton.IsEnabled = stops.Count > 2;
    }
}
