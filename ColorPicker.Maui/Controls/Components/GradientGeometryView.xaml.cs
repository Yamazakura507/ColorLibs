using ColorCoreLib.Enums;
using ColorCoreLib.Models;
using ColorPicker.Maui.Services;
using ColorPicker.Maui.Services.Drawables;
using CoreGradientStop = ColorCoreLib.Models.GradientStop;

namespace IKP.ThemeLibs.ColorPicker.Controls.Components;

/// <summary>
/// A live two-dimensional gradient preview with draggable center and radius handles.
/// </summary>
public partial class GradientGeometryView : ContentView
{
    private readonly GeometryDrawable drawable = new();
    private bool isUpdating;
    private bool draggingCenter;
    private bool draggingRadius;
    private IDispatcherTimer? refreshTimer;
    private ColorGradient? pendingGradient;

    /// <summary>
    /// Raised when the geometric handles alter the gradient.
    /// </summary>
    public event Action<ColorGradient>? GradientChanged;

    /// <summary>
    /// Gets or sets center-handle availability.
    /// </summary>
    public bool CanMoveCenter
    {
        get => (bool)GetValue(CanMoveCenterProperty);
        set => SetValue(CanMoveCenterProperty, value);
    }

    /// <summary>
    /// Gets or sets radius-handle availability.
    /// </summary>
    public bool CanAdjustRadius
    {
        get => (bool)GetValue(CanAdjustRadiusProperty);
        set => SetValue(CanAdjustRadiusProperty, value);
    }

    /// <summary>
    /// Gets or sets the gradient shown in the geometry surface.
    /// </summary>
    public ColorGradient SelectedGradient
    {
        get => (ColorGradient)GetValue(SelectedGradientProperty);
        set => SetValue(SelectedGradientProperty, value);
    }

    /// <summary>
    /// Indicates whether center coordinates can be manipulated.
    /// </summary>
    public static readonly BindableProperty CanMoveCenterProperty = BindableProperty.Create(
        nameof(CanMoveCenter), typeof(bool), typeof(GradientGeometryView), true);

    /// <summary>
    /// Indicates whether the radius handle is displayed and editable.
    /// </summary>
    public static readonly BindableProperty CanAdjustRadiusProperty = BindableProperty.Create(
        nameof(CanAdjustRadius), typeof(bool), typeof(GradientGeometryView), true);

    /// <summary>
    /// Stores the active gradient.
    /// </summary>
    public static readonly BindableProperty SelectedGradientProperty = BindableProperty.Create(
        nameof(SelectedGradient), typeof(ColorGradient), typeof(GradientGeometryView),
        new ColorGradient
        {
            Stops = new CoreGradientStop[]
            {
                new(0, ColorRgba.FromHex("#F6A73B")),
                new(1, ColorRgba.FromHex("#6557E8"))
            }
        },
        propertyChanged: OnSelectedGradientChanged);

    /// <summary>
    /// Creates the geometry surface and prepares its initial preview.
    /// </summary>
    public GradientGeometryView()
    {
        InitializeComponent();

        refreshTimer = Dispatcher.CreateTimer();
        refreshTimer.Interval = TimeSpan.FromMilliseconds(33);
        refreshTimer.IsRepeating = false;
        refreshTimer.Tick += OnRefreshTimerTick;

        GeometryCanvas.Drawable = drawable;

        drawable.SetGradient(SelectedGradient, CanMoveCenter, CanAdjustRadius);
    }

    private static void OnSelectedGradientChanged(BindableObject bindable, object oldValue, object newValue)
    {
        GradientGeometryView control = (GradientGeometryView)bindable;

        if (!control.isUpdating && newValue is ColorGradient gradient) control.RefreshGradient(gradient);
    }

    /// <summary>
    /// Updates the gradient without raising the user-edit event.
    /// </summary>
    public void SetGradient(ColorGradient gradient)
    {
        ArgumentNullException.ThrowIfNull(gradient);

        isUpdating = true;

        SetValue(SelectedGradientProperty, gradient);

        isUpdating = false;

        RefreshGradient(gradient);
    }

    private void RefreshGradient(ColorGradient gradient)
    {
        pendingGradient = gradient;

        if (refreshTimer is not null && !refreshTimer.IsRunning) refreshTimer.Start();
    }

    private void OnRefreshTimerTick(object? sender, EventArgs e)
    {
        refreshTimer?.Stop();

        if (pendingGradient is not ColorGradient gradient) return;

        pendingGradient = null;
        drawable.SetGradient(gradient, CanMoveCenter, CanAdjustRadius);
        GeometryCanvas?.Invalidate();
    }

    private void OnStartInteraction(object? sender, TouchEventArgs e)
    {
        if (!e.TryGetFirstTouch(out PointF point) || GeometryCanvas.Width <= 0 || GeometryCanvas.Height <= 0) return;

        double size = Math.Min(GeometryCanvas.Width, GeometryCanvas.Height);
        double centerX = SelectedGradient.CenterX * GeometryCanvas.Width;
        double centerY = SelectedGradient.CenterY * GeometryCanvas.Height;
        Point radiusPoint = RadiusHandlePoint(centerX, centerY, SelectedGradient.Radius, size, SelectedGradient.Type);

        draggingRadius = CanAdjustRadius && Distance(point.X, point.Y, radiusPoint.X, radiusPoint.Y) < 21;
        draggingCenter = !draggingRadius && CanMoveCenter && Distance(point.X, point.Y, centerX, centerY) < 24;

        if (!draggingRadius && !draggingCenter) draggingCenter = CanMoveCenter;

        UpdateFromPoint(point.X, point.Y);
    }

    private void OnDragInteraction(object? sender, TouchEventArgs e)
    {
        if (!draggingCenter && !draggingRadius || !e.TryGetFirstTouch(out PointF point)) return;

        UpdateFromPoint(point.X, point.Y);
    }

    private void UpdateFromPoint(double x, double y)
    {
        if (GeometryCanvas.Width <= 0 || GeometryCanvas.Height <= 0) return;

        float centerX = SelectedGradient.CenterX;
        float centerY = SelectedGradient.CenterY;
        float radius = SelectedGradient.Radius;

        if (draggingCenter)
        {
            centerX = Math.Clamp((float)(x / GeometryCanvas.Width), 0.01f, 0.99f);
            centerY = Math.Clamp((float)(y / GeometryCanvas.Height), 0.01f, 0.99f);
        }
        else if (draggingRadius)
        {
            double dx = x - centerX * GeometryCanvas.Width;
            double dy = y - centerY * GeometryCanvas.Height;
            double size = Math.Min(GeometryCanvas.Width, GeometryCanvas.Height);
            double distance = SelectedGradient.Type == GradientType.Diamond ? Math.Abs(dx) + Math.Abs(dy) : Math.Sqrt(dx * dx + dy * dy);
            radius = Math.Clamp((float)(distance / size), 0.01f, 1.5f);
        }
        else return;

        ColorGradient gradient = SelectedGradient with 
        { 
            CenterX = centerX, 
            CenterY = centerY, 
            Radius = radius 
        };
        isUpdating = true;

        SetValue(SelectedGradientProperty, gradient);

        isUpdating = false;

        RefreshGradient(gradient);

        GradientChanged?.Invoke(gradient);
    }

    /// <summary>
    /// Calculates the radius-handle position for the selected gradient geometry.
    /// </summary>
    public static Point RadiusHandlePoint(double centerX, double centerY, float radius, double size, GradientType type)
    {
        double distance = Math.Min(radius * size, size * 0.48);

        return type == GradientType.Diamond
            ? new Point(centerX + distance, centerY)
            : new Point(centerX + distance * 0.7071, centerY - distance * 0.7071);
    }

    private static double Distance(double x1, double y1, double x2, double y2)
    {
        double dx = x1 - x2;
        double dy = y1 - y2;

        return Math.Sqrt(dx * dx + dy * dy);
    }
}
