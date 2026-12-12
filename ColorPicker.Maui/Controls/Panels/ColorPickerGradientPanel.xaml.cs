using System.Collections.ObjectModel;
using ColorCoreLib.Enums;
using ColorCoreLib.Models;
using ColorCoreLib.Services;
using ColorPicker.Maui.Models;
using ColorPicker.Maui.Models.Colors;
using ColorPicker.Maui.Models.Gradients;
using ColorPicker.Maui.Resources.ExtensionResources;
using ColorPicker.Maui.Services;
using ColorPicker.Maui.Services.Drawables;
using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;
using CoreGradientStop = ColorCoreLib.Models.GradientStop;
using MauiGradientStop = Microsoft.Maui.Controls.GradientStop;

namespace IKP.ThemeLibs.ColorPicker.Controls.Panels;

/// <summary>
/// Compact multi-stop gradient editor. Stops are edited directly on an outlined rounded
/// gradient rail; right-click or touch-and-hold opens a contextual color editor.
/// Only geometry controls relevant to the selected gradient type are displayed.
/// </summary>
public partial class ColorPickerGradientPanel : ContentView
{
    private readonly GradientStopDrawable drawable = new();
    private readonly GradientStopEditor stopEditor = new();
    private readonly List<(string Name, ColorGradient Gradient)> defaultGradients = [];
    private readonly SavedGradientCollection savedGradientStore = new();
    private readonly ObservableCollection<GradientSwatchItem> gradientSwatches = [];
    private readonly ObservableCollection<GradientTypeChoiceItem> gradientTypeChoices = [];
    private readonly ObservableCollection<InterpolationChoiceItem> interpolationChoices = [];
    private readonly ObservableCollection<ColorPickerPresetActionItem> gradientPresetActions = [];
    private GradientType? renderedGradientType;
    private ColorInterpolation? renderedInterpolation;
    private IDispatcherTimer? holdTimer;
    private IDispatcherTimer? previewRefreshTimer;
    private ColorGradient? pendingPreviewGradient;
    private bool isUpdating;
    private bool isDragging;
    private bool currentPressMoved;
    private bool currentPressLongPressed;
    private bool currentPressIsDoubleTap;
    private Point panStartPoint;
    private int currentPressStopIndex = -1;
    private DateTimeOffset previousTapAt;
    private Point previousTapPoint;
    private int previousTapStopIndex = -1;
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
    /// Gets or sets whether numeric RGBA entries are displayed in the contextual stop-color editor.
    /// </summary>
    public bool ShowChannelEntries
    {
        get => (bool)GetValue(ShowChannelEntriesProperty);
        set => SetValue(ShowChannelEntriesProperty, value);
    }

    /// <summary>
    /// Gets the user-saved gradients in oldest-to-newest order. Built-in presets are excluded.
    /// </summary>
    public IReadOnlyList<ColorGradient> SavedGradients => savedGradientStore.Gradients;

    /// <summary>
    /// Gets the color at the currently selected stop.
    /// </summary>
    public ColorRgba ActiveStopColor => stopEditor.SelectedColor;

    /// <summary>
    /// Gets the zero-based selected stop index.
    /// </summary>
    public int ActiveStopIndex => stopEditor.SelectedIndex;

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
    /// Identifies the bindable property associated with ShowChannelEntries.
    /// </summary>
    public static readonly BindableProperty ShowChannelEntriesProperty = BindableProperty.Create(
        nameof(ShowChannelEntries), typeof(bool), typeof(ColorPickerGradientPanel), true,
        propertyChanged: (bindable, _, value) =>
        {
            ColorPickerGradientPanel control = (ColorPickerGradientPanel)bindable;

            if (control.StopColorEditor is not null) control.StopColorEditor.ShowChannelEntries = (bool)value;
        });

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

        previewRefreshTimer = Dispatcher.CreateTimer();
        previewRefreshTimer.Interval = TimeSpan.FromMilliseconds(16);
        previewRefreshTimer.IsRepeating = false;
        previewRefreshTimer.Tick += OnPreviewRefreshTick;

        BindableLayout.SetItemsSource(GradientTypeChoices, gradientTypeChoices);
        BindableLayout.SetItemsSource(InterpolationChoices, interpolationChoices);
        BindableLayout.SetItemsSource(GradientPresetActions, gradientPresetActions);

        GradientStopCanvas.Drawable = drawable;

        BuildGradientTypeChoices();
        BuildInterpolationChoices();
        BuildGradientPresetActions();

        AngleControl.ValueChanged += OnAngleChanged;
        GeometryControl.GradientChanged += OnGeometryChanged;
        StopColorEditor.ShowChannelEntries = ShowChannelEntries;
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
        gradientTypeChoices.Clear();

        (string Key, string Description, GradientType Type)[] choices =
        [
            (ColorPickerImageKeys.GradientLinear, "Линейный градиент", GradientType.Linear),
            (ColorPickerImageKeys.GradientRadial, "Радиальный градиент", GradientType.Radial),
            (ColorPickerImageKeys.GradientConic, "Конический градиент", GradientType.Conic),
            (ColorPickerImageKeys.GradientDiamond, "Ромбический градиент", GradientType.Diamond),
            (ColorPickerImageKeys.GradientReflected, "Отражённый градиент", GradientType.Reflected),
            (ColorPickerImageKeys.GradientSpiral, "Спиральный градиент", GradientType.Spiral)
        ];

        foreach ((string Key, string Description, GradientType Type) choice in choices)
        {
            bool selected = SelectedGradient.Type == choice.Type;

            gradientTypeChoices.Add(new GradientTypeChoiceItem(
                choice.Key, 
                choice.Description, 
                choice.Type, 
                ColorPickerImages.Get(choice.Key),
                selected, GetChoiceBackground(selected), 
                GetChoiceBorder(selected), 
                selected ? 1 : 0));
        }
    }

    private void BuildInterpolationChoices()
    {
        renderedInterpolation = SelectedGradient.Interpolation;
        interpolationChoices.Clear();

        (string Key, string Description, ColorInterpolation Value)[] choices =
        [
            (ColorPickerImageKeys.InterpolationSrgb, "Интерполяция sRGB", ColorInterpolation.Srgb),
            (ColorPickerImageKeys.InterpolationLinear, "Линейный RGB", ColorInterpolation.LinearRgb),
            (ColorPickerImageKeys.InterpolationHsl, "Интерполяция HSL", ColorInterpolation.Hsl),
            (ColorPickerImageKeys.InterpolationOklab, "Интерполяция OKLab", ColorInterpolation.Oklab)
        ];

        foreach ((string Key, string Description, ColorInterpolation Value) choice in choices)
        {
            bool selected = SelectedGradient.Interpolation == choice.Value;

            interpolationChoices.Add(new InterpolationChoiceItem(
                choice.Key, 
                choice.Description, 
                choice.Value, 
                ColorPickerImages.Get(choice.Key),
                selected,
                GetChoiceBackground(selected), 
                GetChoiceBorder(selected), 
                selected ? 1 : 0));
        }
    }

    private static Color GetChoiceBackground(bool selected) => selected
        ? ColorPickerColors.ForTheme(ColorPickerColorKeys.AccentSoftLight, ColorPickerColorKeys.AccentSoftDark)
        : Colors.Transparent;

    private static Color GetChoiceBorder(bool selected) => selected
        ? ColorPickerColors.Get(ColorPickerColorKeys.Accent)
        : Colors.Transparent;

    private void OnGradientTypeChoiceClicked(object? sender, EventArgs e)
    {
        if (sender is ImageButton { BindingContext: GradientTypeChoiceItem item }) SelectGradientType(item.Type);
    }

    private void OnInterpolationChoiceClicked(object? sender, EventArgs e)
    {
        if (sender is ImageButton { BindingContext: InterpolationChoiceItem item }) SelectInterpolation(item.Interpolation);
    }

    private void OnGradientPresetActionClicked(object? sender, EventArgs e)
    {
        if (sender is ImageButton { BindingContext: ColorPickerPresetActionItem { Preset: ColorPreset preset } })
            PresetRequested?.Invoke(ColorEffects.Preset(preset));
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

    private void SeedDefaultGradients()
    {
        defaultGradients.Clear();

        foreach ((string Name, ColorGradient Gradient) preset in GradientPresetCatalog.CreateDefaults())
        {
            ColorGradient normalized = preset.Gradient.Normalize();

            defaultGradients.Add((preset.Name, normalized with
            {
                Stops = GradientStopEditor.FitStops(normalized.Stops, MaxColorGradient)
            }));
        }
    }

    private static void OnMaxColorGradientChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((ColorPickerGradientPanel)bindable).ApplyStopLimit();

    private static void OnMaxSaveGradientChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ColorPickerGradientPanel control = (ColorPickerGradientPanel)bindable;

        control.savedGradientStore.SetCapacity((int)newValue);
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
                Stops = GradientStopEditor.FitStops(preset.Gradient.Stops, MaxColorGradient)
            });
        }

        savedGradientStore.FitStopCount(MaxColorGradient, GradientStopEditor.FitStops);
        BuildSavedGradientButtons();

        if (!stopEditor.FitMaximum(MaxColorGradient)) return;

        CommitStops();
    }

    private void BuildGradientPresetActions()
    {
        gradientPresetActions.Clear();

        (string Key, string Description, ColorPreset Preset)[] actions =
        [
            (ColorPickerImageKeys.PresetWarm, "Тёплый оттенок", ColorPreset.Warm),
            (ColorPickerImageKeys.PresetVintage, "Винтаж", ColorPreset.Vintage),
            (ColorPickerImageKeys.PresetNeon, "Неон", ColorPreset.Neon),
            (ColorPickerImageKeys.PresetMonochrome, "Монохромный", ColorPreset.Monochrome),
            (ColorPickerImageKeys.PresetInvert, "Инверсия", ColorPreset.Invert)
        ];

        foreach ((string Key, string Description, ColorPreset Preset) action in actions)
        {
            gradientPresetActions.Add(new ColorPickerPresetActionItem(
                action.Key, 
                action.Description, 
                ColorPickerImages.Get(action.Key), 
                action.Preset));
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

        normalized = normalized with { Stops = GradientStopEditor.FitStops(normalized.Stops, MaxColorGradient) };
        isUpdating = true;

        try
        {
            stopEditor.Replace(normalized.Stops, MaxColorGradient);
            SetValue(SelectedGradientProperty, normalized);

            AngleControl.Value = normalized.AngleDegrees;

            UpdateGeometryVisibility(normalized.Type);

            if (GeometryControl.IsVisible) GeometryControl.SetGradient(normalized);
            if (renderedGradientType != normalized.Type) BuildGradientTypeChoices();
            if (renderedInterpolation != normalized.Interpolation) BuildInterpolationChoices();

            UpdateRepeatReflectButtons();
            RefreshPreview();
        }
        finally
        {
            isUpdating = false;
        }

        if (raiseEvent) GradientChanged?.Invoke(SelectedGradient);
        else ActiveStopColorChanged?.Invoke(ActiveStopColor);
    }

    /// <summary>
    /// Changes the active stop color and emits a gradient update.
    /// </summary>
    public void SetActiveStopColor(ColorRgba color)
    {
        if (stopEditor.SetSelectedColor(color)) CommitStops();
    }

    /// <summary>
    /// Saves the current gradient, moving an existing equivalent entry to the newest position.
    /// </summary>
    public void SaveSelectedGradient()
    {
        if (!savedGradientStore.Save(SelectedGradient with { Stops = stopEditor.Snapshot() }, MaxSaveGradient)) return;

        BuildSavedGradientButtons();
        SavedGradientsChanged?.Invoke(SavedGradients);
    }

    /// <summary>
    /// Replaces the saved-gradient collection, retaining only the newest entries fitting the capacity.
    /// </summary>
    public void SetSavedGradients(IEnumerable<ColorGradient> gradients)
    {
        savedGradientStore.Replace(gradients, MaxSaveGradient, MaxColorGradient, GradientStopEditor.FitStops, GetGradientTypeName);
        BuildSavedGradientButtons();
        SavedGradientsChanged?.Invoke(SavedGradients);
    }

    private static LinearGradientBrush CreateGradientPreviewBrush(ColorGradient gradient)
    {
        LinearGradientBrush brush = new ()
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 0)
        };

        foreach (CoreGradientStop stop in gradient.Stops)
            brush.GradientStops.Add(new MauiGradientStop(new Color(stop.Color.R, stop.Color.G, stop.Color.B, stop.Color.A), stop.Offset));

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
        BindableLayout.SetItemsSource(SavedGradientLayout, gradientSwatches);
        SavedGradientsTitle.Text = $"Градиенты · сохранено {savedGradientStore.Count}/{MaxSaveGradient}";

        for (int index = 0; index < defaultGradients.Count; index++)
        {
            (string Name, ColorGradient Gradient) preset = defaultGradients[index];

            gradientSwatches.Add(new GradientSwatchItem(
                CreateGradientPreviewBrush(preset.Gradient),
                $"{preset.Name}. Встроенный градиент по умолчанию. Не учитывается в счётчике и не удаляется.",
                $"DefaultGradient_{index}_{preset.Gradient.Type}",
                preset.Gradient));
        }

        for (int index = 0; index < savedGradientStore.Entries.Count; index++)
        {
            SavedGradientEntry entry = savedGradientStore.Entries[index];
            ColorGradient gradient = entry.Gradient;

            gradientSwatches.Add(new GradientSwatchItem(
                CreateGradientPreviewBrush(gradient),
                $"{entry.Name}. {gradient.Stops.Count} цветовых точек. Пользовательское сохранение.",
                $"SavedGradient_{index}_{gradient.Type}",
                gradient));
        }
    }

    private void OnGradientItemTapped(object? sender, TappedEventArgs e)
    {
        if (sender is BindableObject { BindingContext: GradientSwatchItem item }) SetGradient(item.Gradient);
    }

    private void OnSaveGradientClicked(object? sender, EventArgs e) => SaveSelectedGradient();

    private void OnRandomGradientClicked(object? sender, EventArgs e)
    {
        Random random = Random.Shared;
        GradientType[] types = Enum.GetValues<GradientType>();
        ColorInterpolation[] interpolations = Enum.GetValues<ColorInterpolation>();

        int stopCount = random.Next(2, MaxColorGradient + 1);

        if (MaxColorGradient > 2 && stopCount == stopEditor.Count) stopCount = stopCount == MaxColorGradient ? 2 : stopCount + 1;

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
        if (isUpdating) return;

        CommitGradient(SelectedGradient with
        {
            CenterX = gradient.CenterX,
            CenterY = gradient.CenterY,
            Radius = gradient.Radius
        }, updateGeometry: false, refreshPreview: false);
    }

    private void OnRepeatClicked(object? sender, EventArgs e)
    {
        if (isUpdating) return;

        bool enable = !SelectedGradient.Repeat;

        CommitGradient(SelectedGradient with 
        { 
            Repeat = enable, 
            Reflect = false 
        });
        UpdateRepeatReflectButtons();
    }

    private void OnReflectClicked(object? sender, EventArgs e)
    {
        if (isUpdating) return;

        bool enable = !SelectedGradient.Reflect;

        CommitGradient(SelectedGradient with 
        { 
            Reflect = enable, 
            Repeat = false 
        });
        UpdateRepeatReflectButtons();
    }

    private void UpdateRepeatReflectButtons()
    {
        if (RepeatButton is null || ReflectButton is null) return;

        VisualStateManager.GoToState(RepeatButton, SelectedGradient.Repeat ? "Selected" : "Normal");
        VisualStateManager.GoToState(ReflectButton, SelectedGradient.Reflect ? "Selected" : "Normal");
    }

    private void CommitGradient(ColorGradient gradient, bool updateGeometry = true, bool refreshPreview = true)
    {
        isUpdating = true;

        try
        {
            SetValue(SelectedGradientProperty, gradient with { Stops = stopEditor.Snapshot() });

            if (updateGeometry && GeometryControl.IsVisible) GeometryControl.SetGradient(SelectedGradient);
            if (refreshPreview) RefreshPreview();
        }
        finally
        {
            isUpdating = false;
        }

        GradientChanged?.Invoke(SelectedGradient);
    }

    private void CommitStops() => CommitGradient(SelectedGradient with { Stops = stopEditor.Snapshot() });

    private float GetGradientStopTrackInset() => Math.Min(GradientStopDrawable.TrackHorizontalInset, (float)GradientStopCanvas.Width * 0.25f);

    private float GetGradientStopTrackWidth() => Math.Max(1f, (float)GradientStopCanvas.Width - GetGradientStopTrackInset() * 2f);

    private float GetGradientStopPosition(double x) => Math.Clamp((float)(x - GetGradientStopTrackInset()) / GetGradientStopTrackWidth(), 0f, 1f);

    private void OnGradientPointerPressed(object? sender, PointerEventArgs e)
    {
        StopHoldTimer();

        Point? point = e.GetPosition(GradientStopCanvas);

        if (point is null || GradientStopCanvas.Width <= 0) return;

        lastPointer = point.Value;
        panStartPoint = lastPointer;
        currentPressMoved = false;
        currentPressLongPressed = false;

        float trackWidth = GetGradientStopTrackWidth();
        float position = GetGradientStopPosition(lastPointer.X);
        int nearest = stopEditor.FindNearest(position);
        bool touchedExistingStop = nearest >= 0 && Math.Abs(stopEditor.Stops[nearest].Offset - position) * trackWidth <= 23;

        if (touchedExistingStop)
        {
            SelectStop(nearest);

            currentPressStopIndex = nearest;
        }
        else
        {
            AddStopAt(position);

            currentPressStopIndex = stopEditor.SelectedIndex;
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        double tapDx = lastPointer.X - previousTapPoint.X;
        double tapDy = lastPointer.Y - previousTapPoint.Y;
        currentPressIsDoubleTap = touchedExistingStop &&
            previousTapAt != default &&
            currentPressStopIndex == previousTapStopIndex &&
            now - previousTapAt <= TimeSpan.FromMilliseconds(360) &&
            Math.Sqrt(tapDx * tapDx + tapDy * tapDy) <= 24;

        if (currentPressIsDoubleTap)
        {
            previousTapAt = default;
            previousTapStopIndex = -1;
        }

        isDragging = true;

        StartHoldTimer();
    }

    private void OnGradientPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        if (!isDragging || GradientStopCanvas.Width <= 0) return;
        if (e.StatusType == GestureStatus.Started)
        {
            panStartPoint = lastPointer;
            currentPressMoved = true;
            currentPressIsDoubleTap = false;
            previousTapAt = default;
            previousTapStopIndex = -1;

            StopHoldTimer();

            return;
        }
        if (e.StatusType != GestureStatus.Running) return;

        double x = panStartPoint.X + e.TotalX;
        lastPointer = new Point(x, panStartPoint.Y + e.TotalY);
        float position = Math.Clamp(GetGradientStopPosition(x), 0.001f, 0.999f);

        MoveSelectedStop(position);
    }

    private void OnGradientPointerReleased(object? sender, PointerEventArgs e) => CompleteGradientPointerInteraction();

    private void OnGradientPointerExited(object? sender, PointerEventArgs e)
    {
        if (!isDragging) return;

        currentPressMoved = true;
        currentPressIsDoubleTap = false;
        previousTapAt = default;
        previousTapStopIndex = -1;

        CompleteGradientPointerInteraction();
    }

    private void CompleteGradientPointerInteraction()
    {
        bool completedTap = !currentPressMoved && !currentPressLongPressed;
        isDragging = false;

        StopHoldTimer();

        if (completedTap && currentPressIsDoubleTap)
        {
            int index = currentPressStopIndex;

            if (index >= 0 && index < stopEditor.Count)
            {
                if (stopEditor.Count <= 2) SelectStop(index);
                else RemoveStopAt(index);
            }

            previousTapAt = default;
            previousTapStopIndex = -1;
        }
        else if (completedTap)
        {
            previousTapAt = DateTimeOffset.UtcNow;
            previousTapPoint = lastPointer;
            previousTapStopIndex = currentPressStopIndex;
        }
        else
        {
            previousTapAt = default;
            previousTapStopIndex = -1;
        }

        currentPressIsDoubleTap = false;
        currentPressStopIndex = -1;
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

        if (!isDragging) return;

        currentPressLongPressed = true;
        currentPressIsDoubleTap = false;
        previousTapAt = default;
        previousTapStopIndex = -1;
        isDragging = false;

        ShowStopColorPopup();
    }

    private void StopHoldTimer()
    {
        if (holdTimer is null) return;

        holdTimer.Stop();
        holdTimer.Tick -= OnHoldTimerTick;
        holdTimer = null;
    }

    private void SelectStop(int index)
    {
        if (!stopEditor.Select(index)) return;

        RefreshPreview();

        ActiveStopColorChanged?.Invoke(ActiveStopColor);
    }

    private void AddStopAt(float offset)
    {
        if (!stopEditor.AddAt(offset, SelectedGradient, MaxColorGradient)) return;

        RefreshPreview();
        ActiveStopColorChanged?.Invoke(ActiveStopColor);
        CommitStops();
    }

    private void AddStop()
    {
        if (!stopEditor.AddBetweenSelected(SelectedGradient, MaxColorGradient)) return;

        RefreshPreview();
        ActiveStopColorChanged?.Invoke(ActiveStopColor);
        CommitStops();
    }

    private void RemoveSelectedStop() => RemoveStopAt(stopEditor.SelectedIndex);

    private void RemoveStopAt(int index)
    {
        if (!stopEditor.RemoveAt(index)) return;

        RefreshPreview();
        ActiveStopColorChanged?.Invoke(ActiveStopColor);
        CommitStops();
    }

    private void MoveSelectedStop(float offset)
    {
        if (stopEditor.MoveSelected(offset)) CommitStops();
    }

    private void OnAddStopClicked(object? sender, EventArgs e) => AddStop();

    private void OnRemoveStopClicked(object? sender, EventArgs e) => RemoveSelectedStop();

    private void OnDoubleTap(object? sender, TappedEventArgs e)
    {
        Point? point = e.GetPosition(GradientStopCanvas);

        if (point is null || GradientStopCanvas.Width <= 0) return;

        float trackWidth = GetGradientStopTrackWidth();
        float position = GetGradientStopPosition(point.Value.X);
        int nearest = stopEditor.FindNearest(position);

        if (nearest < 0) return;

        float pixelDistance = MathF.Abs(stopEditor.Stops[nearest].Offset - position) * trackWidth;

        if (pixelDistance > 20f) return;

        if (stopEditor.Count <= 2)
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

        float position = GetGradientStopPosition(point.Value.X);
        int nearest = stopEditor.FindNearest(position);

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

    private void OnPreviewRefreshTick(object? sender, EventArgs e)
    {
        previewRefreshTimer?.Stop();

        if (pendingPreviewGradient is not ColorGradient gradient) return;

        pendingPreviewGradient = null;

        drawable.SetGradient(gradient, stopEditor.SelectedIndex);
        GradientStopCanvas?.Invalidate();
    }

    private void RefreshPreview()
    {
        pendingPreviewGradient = SelectedGradient;

        if (previewRefreshTimer is not null && !previewRefreshTimer.IsRunning) previewRefreshTimer.Start();
        if (stopEditor.Count == 0) return;

        CoreGradientStop selected = stopEditor.Stops[stopEditor.SelectedIndex];

        SelectedStopLabel.Text = $"Точка {stopEditor.SelectedIndex + 1} · {selected.Color.ToHex()}";
        StopCountLabel.Text = $"{stopEditor.Count} / {MaxColorGradient}";
        AddStopButton.IsEnabled = stopEditor.Count < MaxColorGradient;
        RemoveStopButton.IsEnabled = stopEditor.Count > 2;
    }
}
