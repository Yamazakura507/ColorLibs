using ColorCoreLib.Models;
using ColorPicker.Maui.Enums;
using ColorPicker.Maui.Services.Drawables;

namespace ColorPicker.Maui.Services;

/// <summary>
/// Owns preview sampling and frame-coalesced invalidation for the color picker.
/// The parent view supplies immutable state snapshots; this controller owns
/// the GraphicsView drawable, one-shot dispatcher timer and preview surfaces.
/// </summary>
internal sealed class ColorPickerPreviewController
{
    private readonly Border selectedColorPreview;
    private readonly GraphicsView gradientPreviewCanvas;
    private readonly PickerPreviewDrawable drawable = new();
    private readonly IDispatcherTimer updateTimer;

    private ColorPickerMode pendingMode;
    private ColorRgba pendingColor;
    private ColorGradient pendingGradient = new();

    public ColorPickerPreviewController(IDispatcher dispatcher, Border selectedColorPreview, GraphicsView gradientPreviewCanvas)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);

        this.selectedColorPreview = selectedColorPreview ?? throw new ArgumentNullException(nameof(selectedColorPreview));
        this.gradientPreviewCanvas = gradientPreviewCanvas ?? throw new ArgumentNullException(nameof(gradientPreviewCanvas));

        gradientPreviewCanvas.Drawable = drawable;

        updateTimer = dispatcher.CreateTimer();
        updateTimer.Interval = TimeSpan.FromMilliseconds(16);
        updateTimer.IsRepeating = false;
        updateTimer.Tick += OnUpdateTimerTick;
    }

    /// <summary>
    /// Stores the newest picker state and schedules at most one sample pass per UI frame.
    /// </summary>
    public void Schedule(ColorPickerMode mode, ColorRgba color, ColorGradient gradient)
    {
        pendingMode = mode;
        pendingColor = color;
        pendingGradient = gradient;

        if (gradientPreviewCanvas.Handler is null) return;

        bool coalesced = updateTimer.IsRunning;

        if (!coalesced) updateTimer.Start();
    }

    /// <summary>
    /// Flushes the latest state immediately, used for initial rendering and explicit refreshes.
    /// </summary>
    public void RefreshImmediately(ColorPickerMode mode, ColorRgba color, ColorGradient gradient)
    {
        updateTimer.Stop();
        Render(mode, color, gradient);
    }

    private void OnUpdateTimerTick(object? sender, EventArgs e)
    {
        updateTimer.Stop();
        Render(pendingMode, pendingColor, pendingGradient);
    }

    private void Render(ColorPickerMode mode, ColorRgba color, ColorGradient gradient)
    {
        selectedColorPreview.BackgroundColor = new Color(color.R, color.G, color.B, color.A);

        if (mode == ColorPickerMode.Gradient) drawable.SetGradient(gradient);
        else drawable.SetSolidColor(color);

        if (gradientPreviewCanvas.Handler is not null) gradientPreviewCanvas.Invalidate();
    }
}
