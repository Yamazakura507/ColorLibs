using ColorCoreLib.Models;
using ColorPicker.Maui.Services;
using ColorPicker.Maui.Services.Drawables;
using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;

namespace IKP.ThemeLibs.ColorPicker.Controls.Components;

/// <summary>
/// HSV saturation/value plane with cached gradient paints and a movable selection ring.
/// </summary>
public partial class ColorFieldView : ContentView
{
    private readonly ColorFieldDrawable drawable = new();
    private bool isUpdating;

    /// <summary>
    /// Occurs when the selected color changes through this control.
    /// </summary>
    public event Action<ColorRgba>? ColorChanged;
    /// <summary>
    /// Occurs when the selected color changes and includes the originating control.
    /// </summary>
    public event Action<ColorRgba, BindableObject>? ColorChangedFromControl;

    /// <summary>
    /// Gets or sets the currently selected RGBA color.
    /// </summary>
    public ColorRgba SelectedColor
    {
        get => (ColorRgba)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    /// <summary>
    /// Identifies the bindable property associated with SelectedColor.
    /// </summary>
    public static readonly BindableProperty SelectedColorProperty = BindableProperty.Create(
        nameof(SelectedColor), typeof(ColorRgba), typeof(ColorFieldView),
        ColorPickerColors.GetColorRgba(ColorPickerColorKeys.Accent),
        propertyChanged: OnSelectedColorChanged);

    /// <summary>
    /// Initializes the saturation/value plane and positions the selection marker for the current color.
    /// </summary>
    public ColorFieldView()
    {
        InitializeComponent();

        FieldCanvas.Drawable = drawable;

        (float Hue, float Saturation, float Value) hsv = SelectedColor.ToHsv();

        drawable.SetSelection(hsv.Hue, hsv.Saturation, hsv.Value);
    }

    private static void OnSelectedColorChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ColorFieldView control = (ColorFieldView)bindable;

        if (control.isUpdating || newValue is not ColorRgba color) return;

        (float Hue, float Saturation, float Value) hsv = color.ToHsv();

        control.drawable.SetSelection(hsv.Hue, hsv.Saturation, hsv.Value);
        control.FieldCanvas?.Invalidate();
    }

    private void OnStartInteraction(object? sender, TouchEventArgs e) => UpdateFromTouch(e);

    private void OnDragInteraction(object? sender, TouchEventArgs e) => UpdateFromTouch(e);

    private void UpdateFromTouch(TouchEventArgs e)
    {
        if (!e.TryGetFirstTouch(out PointF point) || FieldCanvas.Width <= 0 || FieldCanvas.Height <= 0) return;

        float saturation = Math.Clamp((float)(point.X / FieldCanvas.Width), 0f, 1f);
        float value = 1f - Math.Clamp((float)(point.Y / FieldCanvas.Height), 0f, 1f);
        ColorRgba color = ColorRgba.FromHsv(drawable.Hue, saturation, value, SelectedColor.A);
        isUpdating = true;

        SetValue(SelectedColorProperty, color);

        isUpdating = false;

        drawable.SetSelection(drawable.Hue, saturation, value);
        FieldCanvas?.Invalidate();
        ColorChanged?.Invoke(color);
        ColorChangedFromControl?.Invoke(color, this);
    } 
}
