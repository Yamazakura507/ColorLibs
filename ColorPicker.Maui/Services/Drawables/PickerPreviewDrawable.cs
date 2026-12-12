using ColorCoreLib.Models;
using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;

namespace ColorPicker.Maui.Services.Drawables;

/// <summary>
/// Renders the color picker preview for solid colors and gradients.
/// </summary>
internal sealed class PickerPreviewDrawable : IDrawable
{
    private const int Columns = 200;
    private LinearGradientPaint? gradientPaint;
    private Color borderColor = Colors.Gray;
    private Color solidColor = Colors.Transparent;
    private bool isSolid = true;

    /// <summary>
    /// Sets the solid color displayed by the picker preview.
    /// </summary>
    public void SetSolidColor(ColorRgba color)
    {
        solidColor = new Color(color.R, color.G, color.B, color.A);
        isSolid = true;
        gradientPaint = null;
        borderColor = ColorPickerColors.ForTheme(ColorPickerColorKeys.BorderLight, ColorPickerColorKeys.BorderDark);
    }

    /// <summary>
    /// Sets the gradient displayed by the picker preview.
    /// </summary>
    public void SetGradient(ColorGradient gradient)
    {
        isSolid = false;
        PaintGradientStop[] paintStops = new PaintGradientStop[Columns];

        for (int index = 0; index < Columns; index++)
        {
            float offset = (float)index / (Columns - 1);
            ColorRgba color = gradient.SampleAt(offset, 0.5f);
            paintStops[index] = new PaintGradientStop(offset, new Color(color.R, color.G, color.B, color.A));
        }

        gradientPaint = new LinearGradientPaint(paintStops, new Point(0, 0), new Point(1, 0));

        borderColor = ColorPickerColors.ForTheme(ColorPickerColorKeys.BorderLight, ColorPickerColorKeys.BorderDark);
    }

    /// <summary>
    /// Draws the current solid-color or gradient preview.
    /// </summary>
    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (dirtyRect.Width <= 0 || dirtyRect.Height <= 0) return;
        if (isSolid)
        {
            canvas.FillColor = solidColor;

            canvas.FillRoundedRectangle(dirtyRect, dirtyRect.Height / 2);
        }
        else if (gradientPaint is not null)
        {
            canvas.SetFillPaint(gradientPaint, dirtyRect);
            canvas.FillRoundedRectangle(dirtyRect, dirtyRect.Height / 2);
        }

        canvas.StrokeSize = 1;
        canvas.StrokeColor = borderColor;

        canvas.DrawRoundedRectangle(dirtyRect, dirtyRect.Height / 2);
    }
}
