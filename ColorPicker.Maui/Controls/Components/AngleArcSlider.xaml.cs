using ColorPicker.Maui.Services;
using ColorPicker.Maui.Services.Drawables;

namespace IKP.ThemeLibs.ColorPicker.Controls.Components;

/// <summary>
/// A compact rotary angle control for setting a gradient's direction.
/// </summary>
public partial class AngleArcSlider : ContentView
{
    private readonly ArcDrawable drawable = new();
    private bool isUpdating;

    /// <summary>
    /// Raised after the angle changes.
    /// </summary>
    public event Action<float>? ValueChanged;

    /// <summary>
    /// Stores the selected angle in degrees.
    /// </summary>
    public static readonly BindableProperty ValueProperty = BindableProperty.Create(
        nameof(Value), typeof(double), typeof(AngleArcSlider), 0d,
        propertyChanged: OnValueChanged,
        coerceValue: (_, value) => Math.Clamp((double)value, 0d, 360d));

    /// <summary>
    /// Gets or sets the angle in degrees.
    /// </summary>
    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>
    /// Creates the rotary control.
    /// </summary>
    public AngleArcSlider()
    {
        InitializeComponent();

        ArcCanvas.Drawable = drawable;

        drawable.SetValue((float)Value);
        UpdateLabel();
    }

    private static void OnValueChanged(BindableObject bindable, object oldValue, object newValue)
    {
        AngleArcSlider control = (AngleArcSlider)bindable;

        if (control.isUpdating) return;

        control.drawable.SetValue((float)(double)newValue);
        control.UpdateLabel();
        control.ArcCanvas?.Invalidate();
    }

    private void UpdateLabel() => AngleLabel.Text = $"{(int)Math.Round(Value) % 360}°";

    private void OnStartInteraction(object? sender, TouchEventArgs e) => UpdateFromTouch(e);

    private void OnDragInteraction(object? sender, TouchEventArgs e) => UpdateFromTouch(e);

    private void UpdateFromTouch(TouchEventArgs e)
    {
        if (!e.TryGetFirstTouch(out PointF touch) || ArcCanvas.Width <= 0 || ArcCanvas.Height <= 0) return;

        Point center = new Point(ArcCanvas.Width / 2, ArcCanvas.Height / 2);
        double deltaX = touch.X - center.X;
        double deltaY = touch.Y - center.Y;

        if (Math.Sqrt(deltaX * deltaX + deltaY * deltaY) < 14) return;

        double degrees = Math.Atan2(deltaY, deltaX) * 180d / Math.PI;

        if (degrees < 0) degrees += 360d;

        isUpdating = true;

        SetValue(ValueProperty, degrees);

        isUpdating = false;

        drawable.SetValue((float)degrees);
        UpdateLabel();
        ArcCanvas?.Invalidate();
        ValueChanged?.Invoke((float)degrees);
    }
}
