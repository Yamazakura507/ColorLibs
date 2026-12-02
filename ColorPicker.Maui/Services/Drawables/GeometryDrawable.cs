using ColorCoreLib.Models;
using IKP.ThemeLibs.ColorPicker.Controls.Components;
using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;

namespace ColorPicker.Maui.Services.Drawables;

internal sealed class GeometryDrawable : IDrawable
{
    private const int SampleWidth = 64;
    private const int SampleHeight = 36;
    private LinearGradientPaint[] rowPaints = [];
    private Color accent = Colors.MediumPurple;
    private Color handleOutline = Colors.White;
    private Color handleShadow = Colors.Black;
    private Color guide = Colors.White;
    private ColorGradient gradient = new();
    private bool canMoveCenter = true;
    private bool canAdjustRadius = true;

    public void SetGradient(ColorGradient value, bool moveCenter, bool adjustRadius)
    {
        gradient = value;
        canMoveCenter = moveCenter;
        canAdjustRadius = adjustRadius;

        LinearGradientPaint[] nextPaints = new LinearGradientPaint[SampleHeight];

        for (int y = 0; y < SampleHeight; y++)
        {
            float yOffset = (float)y / (SampleHeight - 1);
            PaintGradientStop[] rowStops = new PaintGradientStop[SampleWidth];

            for (int x = 0; x < SampleWidth; x++)
            {
                float xOffset = (float)x / (SampleWidth - 1);
                ColorRgba color = gradient.SampleAt(xOffset, yOffset);
                rowStops[x] = new PaintGradientStop(xOffset, new Color(color.R, color.G, color.B, color.A));
            }

            nextPaints[y] = new LinearGradientPaint(rowStops, new Point(0, 0), new Point(1, 0));
        }

        rowPaints = nextPaints;
        accent = ColorPickerColors.Get(ColorPickerColorKeys.Accent);
        handleOutline = ColorPickerColors.Get(ColorPickerColorKeys.MarkerOutline);
        handleShadow = ColorPickerColors.Get(ColorPickerColorKeys.MarkerShadow);
        guide = ColorPickerColors.Get(ColorPickerColorKeys.White);
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (rowPaints.Length == 0 || dirtyRect.Width <= 0 || dirtyRect.Height <= 0) return;

        float rowHeight = dirtyRect.Height / SampleHeight;

        for (int y = 0; y < SampleHeight; y++)
        {
            RectF row = new(dirtyRect.Left, dirtyRect.Top + y * rowHeight, dirtyRect.Width, rowHeight + 0.5f);

            canvas.SetFillPaint(rowPaints[y], row);
            canvas.FillRectangle(row);
        }

        float cx = dirtyRect.Left + gradient.CenterX * dirtyRect.Width;
        float cy = dirtyRect.Top + gradient.CenterY * dirtyRect.Height;
        float minSize = Math.Min(dirtyRect.Width, dirtyRect.Height);
        float visualRadius = Math.Min(gradient.Radius * minSize, minSize * 0.48f);

        if (canAdjustRadius)
        {
            canvas.StrokeSize = 1.5f;
            canvas.StrokeColor = handleShadow;

            canvas.DrawEllipse(cx - visualRadius, cy - visualRadius, visualRadius * 2, visualRadius * 2);
        }

        if (canMoveCenter)
        {
            canvas.StrokeColor = guide;
            canvas.StrokeSize = 1;

            canvas.DrawLine(cx - 13, cy, cx + 13, cy);
            canvas.DrawLine(cx, cy - 13, cx, cy + 13);

            canvas.FillColor = accent;
            canvas.StrokeColor = handleShadow;
            canvas.StrokeSize = 3;

            canvas.FillEllipse(cx - 7, cy - 7, 14, 14);
            canvas.DrawEllipse(cx - 7, cy - 7, 14, 14);

            canvas.StrokeColor = handleOutline;
            canvas.StrokeSize = 1.5f;

            canvas.DrawEllipse(cx - 4.5f, cy - 4.5f, 9, 9);
        }

        if (canAdjustRadius)
        {
            Point radiusPoint = GradientGeometryView.RadiusHandlePoint(cx, cy, gradient.Radius, minSize);
            canvas.FillColor = handleOutline;
            canvas.StrokeColor = accent;
            canvas.StrokeSize = 2.5f;

            canvas.FillEllipse((float)radiusPoint.X - 5, (float)radiusPoint.Y - 5, 10, 10);
            canvas.DrawEllipse((float)radiusPoint.X - 5, (float)radiusPoint.Y - 5, 10, 10);
        }
    }
}
