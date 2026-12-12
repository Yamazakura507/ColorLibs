using ColorCoreLib.Enums;
using ColorCoreLib.Extensions;
using ColorCoreLib.Models;
using ColorCoreLib.Services;
using System.Collections.ObjectModel;
using ColorPicker.Maui.Resources.ExtensionResources;
using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;
using ColorPicker.Maui.Models.Harmony;

namespace IKP.ThemeLibs.ColorPicker.Controls.Panels;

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
    private readonly ObservableCollection<HarmonyChoiceItem> harmonyChoices = [];
    private readonly ObservableCollection<HarmonySwatchItem> harmonySwatches = [];
    private bool paletteNeedsRebuild;
    private IDispatcherTimer? holdTimer;
    private Button? pressedSwatch;
    private int previousSwatchClickIndex = -1;
    private DateTimeOffset previousSwatchClickAt;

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

        BindableLayout.SetItemsSource(HarmonyChoices, harmonyChoices);
        BindableLayout.SetItemsSource(HarmonySwatches, harmonySwatches);
        BuildHarmonyChoices();

        PaletteColorEditor.ColorChanged += OnPaletteColorEditorChanged;

        RebuildPalette();
    }

    private void BuildHarmonyChoices()
    {
        (string Key, string Description, ColorHarmonyType Type)[] choices =
        [
            (ColorPickerImageKeys.HarmonyComplementary, "Дополнительная", ColorHarmonyType.Complementary),
            (ColorPickerImageKeys.HarmonyAnalogous, "Аналоговая", ColorHarmonyType.Analogous),
            (ColorPickerImageKeys.HarmonyTriadic, "Триадная", ColorHarmonyType.Triadic),
            (ColorPickerImageKeys.HarmonySplitComplementary, "Разделённо-дополнительная", ColorHarmonyType.SplitComplementary),
            (ColorPickerImageKeys.HarmonyTetradic, "Тетрадная", ColorHarmonyType.Tetradic),
            (ColorPickerImageKeys.HarmonyMonochromatic, "Монохроматическая", ColorHarmonyType.Monochromatic)
        ];

        for (int index = 0; index < choices.Length; index++)
        {
            (string Key, string Description, ColorHarmonyType Type) choice = choices[index];
            bool selected = HarmonyType == choice.Type;
            Color background = selected
                ? ColorPickerColors.ForTheme(ColorPickerColorKeys.AccentSoftLight, ColorPickerColorKeys.AccentSoftDark)
                : Colors.Transparent;
            Color border = selected ? ColorPickerColors.Get(ColorPickerColorKeys.Accent) : Colors.Transparent;

            if (index < harmonyChoices.Count)
            {
                harmonyChoices[index].BackgroundColor = background;
                harmonyChoices[index].BorderColor = border;
                harmonyChoices[index].BorderWidth = selected ? 1 : 0;
            }
            else
            {
                harmonyChoices.Add(new HarmonyChoiceItem(
                    choice.Key, 
                    choice.Description, 
                    choice.Type,
                    ColorPickerImages.Get(choice.Key), 
                    background, 
                    border, 
                    selected ? 1 : 0));
            }
        }

        while (harmonyChoices.Count > choices.Length) harmonyChoices.RemoveAt(harmonyChoices.Count - 1);
    }

    private void OnHarmonyChoiceClicked(object? sender, EventArgs e)
    {
        if (sender is ImageButton { BindingContext: HarmonyChoiceItem item }) SelectHarmony(item.HarmonyType);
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

        if (control.isUpdating || newValue is not ColorRgba) return;

        control.swatchOverrides.Clear();

        if (!control.IsVisible)
        {
            control.paletteNeedsRebuild = true;

            return;
        }

        control.RebuildPalette();
    }

    /// <summary>
    /// Notifies bindings that the palette panel or one of its derived properties has changed.
    /// </summary>
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        if (propertyName == IsVisibleProperty.PropertyName && IsVisible && paletteNeedsRebuild)
        {
            paletteNeedsRebuild = false;

            RebuildPalette();
        }
    }

    private void RebuildPalette()
    {
        paletteNeedsRebuild = false;
        currentPalette = SelectedColor.GetHarmony(HarmonyType).ToArray();

        foreach (KeyValuePair<int, ColorRgba> pair in swatchOverrides)
        {
            if (pair.Key >= 0 && pair.Key < currentPalette.Length) currentPalette[pair.Key] = pair.Value;
        }

        while (harmonySwatches.Count > currentPalette.Length) harmonySwatches.RemoveAt(harmonySwatches.Count - 1);
        while (harmonySwatches.Count < currentPalette.Length) harmonySwatches.Add(new HarmonySwatchItem());

        for (int index = 0; index < currentPalette.Length; index++)
        {
            ColorRgba color = currentPalette[index];
            bool selected = color == SelectedColor;
            HarmonySwatchItem item = harmonySwatches[index];
            item.Color = color;
            item.BackgroundColor = new Color(color.R, color.G, color.B, color.A);
            item.BorderColor = selected
                ? ColorPickerColors.Get(ColorPickerColorKeys.Accent)
                : ColorPickerColors.ForTheme(ColorPickerColorKeys.BorderLight, ColorPickerColorKeys.BorderDark);
            item.BorderWidth = selected ? 3 : 1;
            item.AutomationId = $"HarmonyColor{index + 1}_{color.ToHex(true)}";
            item.Description = $"Цвет {index + 1}. Нажмите для выбора; удерживайте, нажмите дважды или нажмите правой кнопкой для изменения.";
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
        if (longPressTriggered)
        {
            longPressTriggered = false;
            previousSwatchClickIndex = -1;
            previousSwatchClickAt = default;

            return;
        }
        if (sender is not Button { CommandParameter: ColorRgba color } button) return;

        int swatchIndex = HarmonySwatches.Children.IndexOf(button);

        if (swatchIndex < 0) return;

        DateTimeOffset now = DateTimeOffset.UtcNow;

        if (previousSwatchClickIndex == swatchIndex &&
            previousSwatchClickAt != default &&
            now - previousSwatchClickAt <= TimeSpan.FromMilliseconds(500))
        {
            previousSwatchClickIndex = -1;
            previousSwatchClickAt = default;

            ShowPaletteColorPopup(color, button);

            return;
        }

        previousSwatchClickIndex = swatchIndex;
        previousSwatchClickAt = now;

        swatchOverrides.Clear();

        isUpdating = true;

        SetValue(SelectedColorProperty, color);

        isUpdating = false;

        RebuildPalette();

        SelectedColorChanged?.Invoke(color);
    }

    private void OnSwatchSecondaryTapped(object? sender, TappedEventArgs e)
    {
        if (sender is TapGestureRecognizer { Parent: Button { CommandParameter: ColorRgba color } button }) ShowPaletteColorPopup(color, button);
    }

    private void OnSwatchPressed(object? sender, EventArgs e)
    {
        if (sender is Button button) StartSwatchHold(button);
    }

    private void OnSwatchPointerPressed(object? sender, PointerEventArgs e)
    {
        if (sender is Button button) StartSwatchHold(button);
    }

    private void StartSwatchHold(Button button)
    {
        if (ReferenceEquals(pressedSwatch, button) && holdTimer is not null) return;

        StopHoldTimer();

        pressedSwatch = button;
        holdTimer = Dispatcher.CreateTimer();
        holdTimer.Interval = TimeSpan.FromMilliseconds(560);
        holdTimer.IsRepeating = false;
        holdTimer.Tick += OnSwatchHoldTimerTick;

        holdTimer.Start();
    }

    private void OnSwatchReleased(object? sender, EventArgs e) => StopHoldTimer();

    private void OnSwatchPointerReleased(object? sender, PointerEventArgs e) => StopHoldTimer();

    private void OnSwatchHoldTimerTick(object? sender, EventArgs e)
    {
        StopHoldTimer();

        if (pressedSwatch is not Button { CommandParameter: ColorRgba color } button) return;

        longPressTriggered = true;
        previousSwatchClickIndex = -1;
        previousSwatchClickAt = default;

        ShowPaletteColorPopup(color, button);
    }

    private void StopHoldTimer()
    {
        if (holdTimer is null) return;

        holdTimer.Stop();

        holdTimer.Tick -= OnSwatchHoldTimerTick;
        holdTimer = null;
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
