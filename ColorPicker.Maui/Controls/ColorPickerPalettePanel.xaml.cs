using ColorCoreLib.Enums;
using ColorCoreLib.Extensions;
using ColorCoreLib.Models;
using ColorCoreLib.Services;
using ColorPicker.Maui.Services;
using ColorPicker.Maui.Resources.ExtensionResources;
using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;

namespace IKP.ThemeLibs.ColorPicker.Controls;

/// <summary>
/// Designer-oriented color-harmony palette with icon-based scheme selection,
/// editable swatches, random color generation and gradient handoff.
/// Right-click or touch-and-hold opens a color editor for the individual swatch.
/// </summary>
public partial class ColorPickerPalettePanel : ContentView
{
    private bool isUpdating;
    private bool longPressTriggered;
    private int editingSwatchIndex = -1;
    private ColorRgba[] currentPalette = [];
    private readonly Dictionary<int, ColorRgba> swatchOverrides = [];
    private IDispatcherTimer? holdTimer;
    private Button? pressedSwatch;

    /// <summary>
    /// Raised after a swatch is chosen as the selected base color.
    /// </summary>
    public event Action<ColorRgba>? SelectedColorChanged;

    /// <summary>
    /// Raised when the calculated harmony palette is recalculated.
    /// </summary>
    public event Action<IReadOnlyList<ColorRgba>>? PaletteChanged;

    /// <summary>
    /// Raised when the user requests the palette as a multi-stop gradient.
    /// </summary>
    public event Action<ColorGradient>? UseAsGradientRequested;

    /// <summary>
    /// Identifies the base color used to construct the harmony palette.
    /// </summary>
    public static readonly BindableProperty SelectedColorProperty = BindableProperty.Create(
        nameof(SelectedColor), typeof(ColorRgba), typeof(ColorPickerPalettePanel),
        ColorPickerColors.GetColorRgba(ColorPickerColorKeys.Accent),
        propertyChanged: OnSelectedColorChanged);

    /// <summary>
    /// Gets or sets the base color of the selected harmony scheme.
    /// </summary>
    public ColorRgba SelectedColor
    {
        get => (ColorRgba)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    /// <summary>
    /// Gets the currently selected color-harmony algorithm.
    /// </summary>
    public ColorHarmonyType HarmonyType { get; private set; } = ColorHarmonyType.Analogous;

    /// <summary>
    /// Gets the latest calculated harmony palette, including manually edited swatches.
    /// </summary>
    public IReadOnlyList<ColorRgba> CurrentPalette => currentPalette;

    /// <summary>
    /// Creates the palette editor and its icon-based harmony selector.
    /// </summary>
    public ColorPickerPalettePanel()
    {
        InitializeComponent();
        BuildHarmonyChoices();

        PaletteColorEditor.ColorChanged += OnPaletteColorEditorChanged;

        RebuildPalette();
    }

    private void BuildHarmonyChoices()
    {
        HarmonyChoices.Children.Clear();
        AddHarmonyChoice(ColorPickerImageKeys.HarmonyComplementary, "Дополнительная", ColorHarmonyType.Complementary);
        AddHarmonyChoice(ColorPickerImageKeys.HarmonyAnalogous, "Аналоговая", ColorHarmonyType.Analogous);
        AddHarmonyChoice(ColorPickerImageKeys.HarmonyTriadic, "Триадная", ColorHarmonyType.Triadic);
        AddHarmonyChoice(ColorPickerImageKeys.HarmonySplitComplementary, "Разделённо-дополнительная", ColorHarmonyType.SplitComplementary);
        AddHarmonyChoice(ColorPickerImageKeys.HarmonyTetradic, "Тетрадная", ColorHarmonyType.Tetradic);
        AddHarmonyChoice(ColorPickerImageKeys.HarmonyMonochromatic, "Монохроматическая", ColorHarmonyType.Monochromatic);
    }

    private void AddHarmonyChoice(string imageKey, string description, ColorHarmonyType type)
    {
        Color? accent = ColorPickerColors.Get(ColorPickerColorKeys.Accent);
        bool selected = HarmonyType == type;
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
        button.Clicked += (_, _) => SelectHarmony(type);
        HarmonyChoices.Children.Add(button);
    }

    private void SelectHarmony(ColorHarmonyType type)
    {
        if (HarmonyType == type) return;

        HarmonyType = type;

        swatchOverrides.Clear();
        BuildHarmonyChoices();
        RebuildPalette();
    }

    private static void OnSelectedColorChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ColorPickerPalettePanel control = (ColorPickerPalettePanel)bindable;

        if (!control.isUpdating && newValue is ColorRgba)
        {
            control.swatchOverrides.Clear();
            control.RebuildPalette();
        }
    }

    private void RebuildPalette()
    {
        currentPalette = SelectedColor.GetHarmony(HarmonyType).ToArray();

        foreach (KeyValuePair<int, ColorRgba> pair in swatchOverrides)
        {
            if (pair.Key >= 0 && pair.Key < currentPalette.Length) currentPalette[pair.Key] = pair.Value;
        }

        HarmonySwatches.Children.Clear();

        for (int index = 0; index < currentPalette.Length; index++)
        {
            ColorRgba color = currentPalette[index];
            Button swatch = new ()
            {
                WidthRequest = 43,
                HeightRequest = 43,
                MinimumWidthRequest = 43,
                MinimumHeightRequest = 43,
                Padding = 0,
                CornerRadius = 13,
                BackgroundColor = new Color(color.R, color.G, color.B, color.A),
                BorderWidth = color == SelectedColor ? 3 : 1,
                BorderColor = color == SelectedColor
                    ? ColorPickerColors.Get(ColorPickerColorKeys.Accent)
                    : ColorPickerColors.ForTheme(ColorPickerColorKeys.BorderLight, ColorPickerColorKeys.BorderDark),
                AutomationId = $"HarmonyColor{index + 1}_{color.ToHex(true)}",
                CommandParameter = color
            };

            swatch.Clicked += OnSwatchClicked;
            swatch.Pressed += OnSwatchPressed;
            swatch.Released += OnSwatchReleased;

            TapGestureRecognizer secondaryTap = new () { Buttons = ButtonsMask.Secondary };
            secondaryTap.Tapped += (_, _) => ShowPaletteColorPopup(color, swatch);

            swatch.GestureRecognizers.Add(secondaryTap);
            SemanticProperties.SetDescription(swatch, $"Цвет {index + 1}. Нажмите для выбора, удерживайте или нажмите правой кнопкой для изменения.");
            HarmonySwatches.Children.Add(swatch);
        }

        SchemeDescription.Text = HarmonyType switch
        {
            ColorHarmonyType.Complementary => "Противоположные оттенки для выраженного контраста",
            ColorHarmonyType.Analogous => "Соседние оттенки для гармоничной палитры",
            ColorHarmonyType.Triadic => "Три равномерно распределённых оттенка",
            ColorHarmonyType.SplitComplementary => "Базовый оттенок и два соседних к дополнительному",
            ColorHarmonyType.Tetradic => "Четыре оттенка, образующие цветовой прямоугольник",
            ColorHarmonyType.Monochromatic => "Один тон с разной светлотой",
            _ => "Цвета, согласованные с выбранным оттенком"
        };

        SelectedPaletteLabel.Text = $"{currentPalette.Length} цветов";

        PaletteChanged?.Invoke(currentPalette);
    }

    private void OnSwatchClicked(object? sender, EventArgs e)
    {
        StopHoldTimer();

        if (longPressTriggered)
        {
            longPressTriggered = false;

            return;
        }

        if (sender is not Button { CommandParameter: ColorRgba color }) return;

        swatchOverrides.Clear();

        isUpdating = true;

        SetValue(SelectedColorProperty, color);

        isUpdating = false;

        RebuildPalette();
        SelectedColorChanged?.Invoke(color);
    }

    private void OnSwatchPressed(object? sender, EventArgs e)
    {
        StopHoldTimer();

        if (sender is not Button button) return;

        pressedSwatch = button;
        holdTimer = Dispatcher.CreateTimer();
        holdTimer.Interval = TimeSpan.FromMilliseconds(560);
        holdTimer.IsRepeating = false;
        holdTimer.Tick += OnSwatchHoldTimerTick;

        holdTimer.Start();
    }

    private void OnSwatchReleased(object? sender, EventArgs e) => StopHoldTimer();

    private void OnSwatchHoldTimerTick(object? sender, EventArgs e)
    {
        StopHoldTimer();

        if (pressedSwatch is not Button { CommandParameter: ColorRgba color } button) return;

        longPressTriggered = true;

        ShowPaletteColorPopup(color, button);
    }

    private void StopHoldTimer()
    {
        if (holdTimer is not null)
        {
            holdTimer.Stop();

            holdTimer.Tick -= OnSwatchHoldTimerTick;
            holdTimer = null;
        }
    }

    private void ShowPaletteColorPopup(ColorRgba color, Button button)
    {
        editingSwatchIndex = HarmonySwatches.Children.IndexOf(button);

        if (editingSwatchIndex < 0) return;

        PaletteColorEditor.SelectedColor = color;
        PopupTitle.Text = $"ЦВЕТ {editingSwatchIndex + 1}";
        PaletteColorPopup.IsVisible = true;
    }

    private void OnPaletteColorEditorChanged(ColorRgba color)
    {
        if (!PaletteColorPopup.IsVisible || editingSwatchIndex < 0) return;

        swatchOverrides[editingSwatchIndex] = color.Clamp();

        RebuildPalette();
    }

    private void OnClosePaletteColorPopup(object? sender, EventArgs e)
    {
        PaletteColorPopup.IsVisible = false;
        editingSwatchIndex = -1;
        longPressTriggered = false;
    }

    private void OnRandomizeClicked(object? sender, EventArgs e)
    {
        ColorRgba candidate = RandomColorGenerator.Generate(new ColorRandomCriteria
        {
            MinSaturation = 0.4f,
            MaxSaturation = 1f,
            MinValue = 0.5f,
            MaxValue = 1f
        });

        swatchOverrides.Clear();
        SetValue(SelectedColorProperty, candidate);
        RebuildPalette();
        SelectedColorChanged?.Invoke(candidate);
    }

    private void OnUseAsGradientClicked(object? sender, EventArgs e)
    {
        ColorGradient gradient = currentPalette.CreateGradient(GradientType.Linear, 0, ColorInterpolation.Oklab);

        UseAsGradientRequested?.Invoke(gradient);
    }
}
