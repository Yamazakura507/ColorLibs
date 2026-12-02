using ColorCoreLib.Models;
using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;

namespace ColorPicker.Maui.Services.Drawables;

internal sealed class GradientStopDrawable : IDrawable
{
    private const int Columns = 240;
    private ColorCoreLib.Models.GradientStop[] stops = [];
    private LinearGradientPaint? gradientPaint;
    private Color accent = Colors.MediumPurple;
    private Color markerOutline = Colors.White;
    private Color markerShadow = Colors.Black;
    private Color trackOutline = Colors.Gray;
    private int selectedStopIndex;

    public void SetGradient(ColorGradient gradient, int selectedIndex)
    {
        stops = gradient.Stops.ToArray();
        selectedStopIndex = Math.Clamp(selectedIndex, 0, Math.Max(0, stops.Length - 1));

        PaintGradientStop[] paintStops = new PaintGradientStop[Columns];

        for (int index = 0; index < Columns; index++)
        {
            float offset = (float)index / (Columns - 1);
            ColorRgba color = gradient.Sample(offset);
            paintStops[index] = new PaintGradientStop(offset, new Color(color.R, color.G, color.B, color.A));
        }

        gradientPaint = new LinearGradientPaint(paintStops, new Point(0, 0), new Point(1, 0));

        accent = ColorPickerColors.Get(ColorPickerColorKeys.Accent);
        markerOutline = ColorPickerColors.Get(ColorPickerColorKeys.MarkerOutline);
        markerShadow = ColorPickerColors.Get(ColorPickerColorKeys.MarkerShadow);
        trackOutline = ColorPickerColors.ForTheme(ColorPickerColorKeys.TrackOutlineLight, ColorPickerColorKeys.TrackOutlineDark);
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (dirtyRect.Width <= 0 || dirtyRect.Height <= 0 || gradientPaint is null) return;

        RectF track = new(dirtyRect.Left + 2, dirtyRect.Top + 11, dirtyRect.Width - 4, 25);

        canvas.SetFillPaint(gradientPaint, track);
        canvas.FillRoundedRectangle(track, 8);

        canvas.StrokeSize = 1.5f;
        canvas.StrokeColor = trackOutline;

        canvas.DrawRoundedRectangle(track, 8);

        for (int index = 0; index < stops.Length; index++)
        {
            float x = track.Left + stops[index].Offset * track.Width;
            float y = track.Center.Y;
            ColorRgba color = stops[index].Color;

            canvas.FillColor = new Color(color.R, color.G, color.B, color.A);
            canvas.StrokeSize = index == selectedStopIndex ? 3 : 2;
            canvas.StrokeColor = index == selectedStopIndex ? accent : markerOutline;

            canvas.FillEllipse(x - 7, y - 7, 14, 14);
            canvas.DrawEllipse(x - 7, y - 7, 14, 14);

            canvas.StrokeSize = 1;
            canvas.StrokeColor = markerShadow;

            canvas.DrawEllipse(x - 4, y - 4, 8, 8);
        }
    }
}
