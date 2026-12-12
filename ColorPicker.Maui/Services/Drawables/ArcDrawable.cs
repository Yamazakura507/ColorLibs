using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;

namespace ColorPicker.Maui.Services.Drawables
{
    /// <summary>
    /// Renders the arc-shaped value indicator used by the color picker.
    /// </summary>
    internal sealed class ArcDrawable : IDrawable
    {
        private const int Segments = 90;
        private Color track = Colors.Gray;
        private Color accent = Colors.MediumPurple;
        private Color thumb = Colors.White;
        private Color thumbShadow = Colors.Black;
        private float angle;

        /// <summary>
        /// Sets the angular value displayed by the arc indicator.
        /// </summary>
        public void SetValue(float degrees)
        {
            angle = ((degrees % 360f) + 360f) % 360f;
            track = ColorPickerColors.ForTheme(ColorPickerColorKeys.TrackOutlineLight, ColorPickerColorKeys.TrackOutlineDark);
            accent = ColorPickerColors.Get(ColorPickerColorKeys.Accent);
            thumb = ColorPickerColors.Get(ColorPickerColorKeys.MarkerOutline);
            thumbShadow = ColorPickerColors.Get(ColorPickerColorKeys.MarkerShadow);
        }

        /// <summary>
        /// Draws the arc indicator and its current value.
        /// </summary>
        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            float radius = MathF.Max(12f, MathF.Min(dirtyRect.Width, dirtyRect.Height) * 0.39f);
            PointF center = dirtyRect.Center;

            Point PointAt(float degrees)
            {
                float radians = degrees * MathF.PI / 180f;

                return new Point(center.X + Math.Cos(radians) * radius, center.Y + Math.Sin(radians) * radius);
            }

            canvas.StrokeSize = 5;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeColor = track;

            for (int index = 0; index < Segments; index++)
            {
                Point start = PointAt(index * 360f / Segments);
                Point end = PointAt((index + 1) * 360f / Segments);

                canvas.DrawLine((float)start.X, (float)start.Y, (float)end.X, (float)end.Y);
            }

            int activeSegments = (int)MathF.Round(angle / 360f * Segments);
            canvas.StrokeColor = accent;

            for (int index = 0; index < activeSegments; index++)
            {
                Point start = PointAt(index * 360f / Segments);
                Point end = PointAt((index + 1) * 360f / Segments);

                canvas.DrawLine((float)start.X, (float)start.Y, (float)end.X, (float)end.Y);
            }

            Point marker = PointAt(angle);
            canvas.FillColor = thumbShadow;

            canvas.FillEllipse((float)marker.X - 7, (float)marker.Y - 7, 14, 14);

            canvas.FillColor = thumb;
            canvas.StrokeColor = accent;
            canvas.StrokeSize = 2;

            canvas.FillEllipse((float)marker.X - 5.5f, (float)marker.Y - 5.5f, 11, 11);
            canvas.DrawEllipse((float)marker.X - 5.5f, (float)marker.Y - 5.5f, 11, 11);

            canvas.StrokeColor = accent;
            canvas.StrokeSize = 2;
            canvas.StrokeLineCap = LineCap.Round;

            Point direction = PointAt(angle);

            canvas.DrawLine((float)center.X, (float)center.Y,
                (float)(center.X + (direction.X - center.X) * 0.53),
                (float)(center.Y + (direction.Y - center.Y) * 0.53));
        }
    }
}
