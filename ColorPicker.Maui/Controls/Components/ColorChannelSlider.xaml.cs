using ColorCoreLib.Models;
using ColorPicker.Maui.Enums;
using ColorPicker.Maui.Services;
using ColorPicker.Maui.Services.Drawables;
using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;

namespace IKP.ThemeLibs.ColorPicker.Controls.Components;

/// <summary>
/// Compact RGB/alpha channel editor with a channel-specific color ramp, draggable thumb,
/// and synchronized numeric input.
/// </summary>
public partial class ColorChannelSlider : ContentView
{
    private readonly ChannelDrawable drawable = new();
    private bool isUpdating;

    /// <summary>
    /// Raised after the selected channel changes.
    /// </summary>
    public event Action<ColorRgba>? ColorChanged;

    /// <summary>
    /// Raised with the originating control so a containing editor can avoid updating it twice.
    /// </summary>
    public event Action<ColorRgba, BindableObject>? ColorChangedFromControl;

    /// <summary>
    /// Gets or sets the channel edited by this control.
    /// </summary>
    public ColorChannelKind Channel
    {
        get => (ColorChannelKind)GetValue(ChannelProperty);
        set => SetValue(ChannelProperty, value);
    }

    /// <summary>
    /// Gets or sets the current RGBA color.
    /// </summary>
    public ColorRgba SelectedColor
    {
        get => (ColorRgba)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    /// <summary>
    /// Gets or sets whether the numeric channel entry is visible.
    /// The channel track remains available when the entry is hidden.
    /// </summary>
    public bool ShowValueEntry
    {
        get => (bool)GetValue(ShowValueEntryProperty);
        set => SetValue(ShowValueEntryProperty, value);
    }

    /// <summary>
    /// Identifies the channel edited by this control.
    /// </summary>
    public static readonly BindableProperty ChannelProperty = BindableProperty.Create(
        nameof(Channel), typeof(ColorChannelKind), typeof(ColorChannelSlider),
        ColorChannelKind.Red, propertyChanged: OnChannelChanged);

    /// <summary>
    /// Identifies the current RGBA color.
    /// </summary>
    public static readonly BindableProperty SelectedColorProperty = BindableProperty.Create(
        nameof(SelectedColor), typeof(ColorRgba), typeof(ColorChannelSlider),
        ColorPickerColors.GetColorRgba(ColorPickerColorKeys.Accent),
        propertyChanged: OnSelectedColorChanged);

    /// <summary>
    /// Identifies the bindable property associated with ShowValueEntry.
    /// </summary>
    public static readonly BindableProperty ShowValueEntryProperty = BindableProperty.Create(
        nameof(ShowValueEntry), typeof(bool), typeof(ColorChannelSlider), true,
        propertyChanged: (bindable, _, value) =>
        {
            ColorChannelSlider control = (ColorChannelSlider)bindable;

            if (control.ValueEntryHost is not null) control.ValueEntryHost.IsVisible = (bool)value;
        });

    /// <summary>
    /// Initializes the channel slider and its drawable.
    /// </summary>
    public ColorChannelSlider()
    {
        InitializeComponent();

        TrackCanvas.Drawable = drawable;

        UpdateControl();
    }

    private static void OnChannelChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ColorChannelSlider control = (ColorChannelSlider)bindable;
        control.ChannelLabel.Text = ChannelCaption((ColorChannelKind)newValue);

        control.UpdateControl();
    }

    private static void OnSelectedColorChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ColorChannelSlider control = (ColorChannelSlider)bindable;

        if (!control.isUpdating && newValue is ColorRgba) control.UpdateControl();
    }

    private static string ChannelCaption(ColorChannelKind channel) => channel switch
    {
        ColorChannelKind.Red => "R",
        ColorChannelKind.Green => "G",
        ColorChannelKind.Blue => "B",
        ColorChannelKind.Alpha => "A",
        _ => "?"
    };

    private static byte ToByte(float value) => (byte)Math.Clamp(MathF.Round(value * 255f), 0, 255);

    private float ReadChannel() => Channel switch
    {
        ColorChannelKind.Red => SelectedColor.R,
        ColorChannelKind.Green => SelectedColor.G,
        ColorChannelKind.Blue => SelectedColor.B,
        ColorChannelKind.Alpha => SelectedColor.A,
        _ => 0
    };

    private void UpdateControl()
    {
        if (TrackCanvas is null) return;

        isUpdating = true;
        ChannelLabel.Text = ChannelCaption(Channel);
        string valueText = ToByte(ReadChannel()).ToString();

        if (ValueEntry.Text != valueText) ValueEntry.Text = valueText;

        drawable.SetState(Channel, SelectedColor);
        TrackCanvas?.Invalidate();

        isUpdating = false;
    }

    private void OnStartInteraction(object? sender, TouchEventArgs e) => UpdateFromTouch(e);

    private void OnDragInteraction(object? sender, TouchEventArgs e) => UpdateFromTouch(e);

    private void UpdateFromTouch(TouchEventArgs e)
    {
        if (!e.TryGetFirstTouch(out PointF touch) || TrackCanvas.Width <= 0) return;

        ApplyValue((float)(touch.X / TrackCanvas.Width));
    }

    private void OnValueCompleted(object? sender, EventArgs e) => CommitEntry();

    private void OnValueUnfocused(object? sender, FocusEventArgs e) => CommitEntry();

    private void CommitEntry()
    {
        if (!byte.TryParse(ValueEntry.Text, out var value))
        {
            UpdateControl();

            return;
        }

        ApplyValue(value / 255f);
    }

    private void ApplyValue(float amount, bool raiseEvent = true, bool updateEntry = true)
    {
        amount = Math.Clamp(amount, 0f, 1f);
        ColorRgba color = SelectedColor;
        color = Channel switch
        {
            ColorChannelKind.Red => new ColorRgba(amount, color.G, color.B, color.A),
            ColorChannelKind.Green => new ColorRgba(color.R, amount, color.B, color.A),
            ColorChannelKind.Blue => new ColorRgba(color.R, color.G, amount, color.A),
            ColorChannelKind.Alpha => new ColorRgba(color.R, color.G, color.B, amount),
            _ => color
        };
        isUpdating = true;

        SetValue(SelectedColorProperty, color);

        if (updateEntry)
        {
            string valueText = ToByte(amount).ToString();

            if (ValueEntry.Text != valueText) ValueEntry.Text = valueText;
        }

        drawable.SetState(Channel, color);
        TrackCanvas?.Invalidate();

        isUpdating = false;

        if (raiseEvent)
        {
            ColorChanged?.Invoke(color);
            ColorChangedFromControl?.Invoke(color, this);
        }
    }
}
