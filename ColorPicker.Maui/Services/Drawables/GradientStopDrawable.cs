using ColorCoreLib.Models;
using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;

namespace ColorPicker.Maui.Services.Drawables
{
    internal sealed class GradientStopDrawable : IDrawable
    {
        private const int Columns = 240;
        private Color[] samples = [];
        private ColorCoreLib.Models.GradientStop[] stops = [];
        private Color accent = Colors.MediumPurple;
        private Color markerOutline = Colors.White;
        private Color markerShadow = Colors.Black;
        private Color trackOutline = Colors.Gray;
        private int selectedStopIndex;

        public void SetGradient(ColorGradient gradient, int selectedIndex)
        {
            stops = gradient.Stops.ToArray();
            selectedStopIndex = Math.Clamp(selectedIndex, 0, Math.Max(0, stops.Length - 1));

            Color[] next = new Color[Columns];

            for (int index = 0; index < Columns; index++)
            {
                ColorRgba color = gradient.Sample((float)index / (Columns - 1));
                next[index] = new Color(color.R, color.G, color.B, color.A);
            }

            samples = next;
            accent = ColorPickerColors.Get(ColorPickerColorKeys.Accent);
            markerOutline = ColorPickerColors.Get(ColorPickerColorKeys.MarkerOutline);
            markerShadow = ColorPickerColors.Get(ColorPickerColorKeys.MarkerShadow);
            trackOutline = ColorPickerColors.ForTheme(ColorPickerColorKeys.TrackOutlineLight, ColorPickerColorKeys.TrackOutlineDark);
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            if (dirtyRect.Width <= 0 || dirtyRect.Height <= 0 || samples.Length == 0) return;

            RectF track = new (dirtyRect.Left + 2, dirtyRect.Top + 11, dirtyRect.Width - 4, 25);
            PathF trackClip = new ();

            trackClip.AppendRoundedRectangle(track, 8);
            canvas.SaveState();
            canvas.ClipPath(trackClip);

            canvas.FillColor = samples[0];

            canvas.FillRectangle(track);

            for (int index = 0; index < samples.Length; index++)
            {
                canvas.FillColor = samples[index];

                float left = track.Left + track.Width * index / samples.Length;

                canvas.FillRectangle(left, track.Top, track.Width / samples.Length + 0.75f, track.Height);
            }

            canvas.RestoreState();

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
}
