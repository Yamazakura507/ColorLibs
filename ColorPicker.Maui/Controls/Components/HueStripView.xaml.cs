using ColorCoreLib.Models;
using ColorPicker.Maui.Services;
using ColorPicker.Maui.Services.Drawables;
using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;

namespace IKP.ThemeLibs.ColorPicker.Controls.Components;

/// <summary>
/// Compact interactive hue rail with a shared immutable rainbow paint.
/// </summary>
public partial class HueStripView : ContentView
{
    private readonly HueStripDrawable drawable = new();
    private bool isUpdating;

    public event Action<ColorRgba>? ColorChanged;
    public event Action<ColorRgba, BindableObject>? ColorChangedFromControl;

    public static readonly BindableProperty SelectedColorProperty = BindableProperty.Create(
        nameof(SelectedColor), typeof(ColorRgba), typeof(HueStripView),
        ColorPickerColors.GetColorRgba(ColorPickerColorKeys.Accent),
        propertyChanged: OnSelectedColorChanged);

    public ColorRgba SelectedColor
    {
        get => (ColorRgba)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    public HueStripView()
    {
        InitializeComponent();

        HueCanvas.Drawable = drawable;
        drawable.Hue = SelectedColor.ToHsv().Hue;
    }

    private static void OnSelectedColorChanged(BindableObject bindable, object oldValue, object newValue)
    {
        HueStripView control = (HueStripView)bindable;

        if (control.isUpdating || newValue is not ColorRgba color) return;

        control.drawable.Hue = color.ToHsv().Hue;
        control.HueCanvas?.Invalidate();
    }

    private void OnStartInteraction(object? sender, TouchEventArgs e) => UpdateFromTouch(e);

    private void OnDragInteraction(object? sender, TouchEventArgs e) => UpdateFromTouch(e);

    private void UpdateFromTouch(TouchEventArgs e)
    {
        if (!e.TryGetFirstTouch(out PointF touch) || HueCanvas.Width <= 0) return;

        float hue = Math.Clamp((float)(touch.X / HueCanvas.Width), 0f, 1f) * 360f;
        (float, float Saturation, float Value) hsv = SelectedColor.ToHsv();
        ColorRgba color = ColorRgba.FromHsv(hue, hsv.Saturation, hsv.Value, SelectedColor.A);

        isUpdating = true;

        SetValue(SelectedColorProperty, color);

        isUpdating = false;
        drawable.Hue = hue;

        HueCanvas?.Invalidate();
        ColorChanged?.Invoke(color);
        ColorChangedFromControl?.Invoke(color, this);
    }
}
