using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;

namespace ColorPicker.Maui.Services.Drawables
{
    /// <summary>
    /// Renders the hue spectrum strip used by the color picker.
    /// </summary>
    internal sealed class HueStripDrawable : IDrawable
    {
        private static readonly LinearGradientPaint huePaint = new(
            Enumerable.Range(0, 7)
                .Select(index => new PaintGradientStop(index / 6f, Color.FromHsla(index / 6d, 1d, 0.5d))).ToArray(),
                    new Point(0, 0), new Point(1, 0));

        private readonly Color markerOutline = ColorPickerColors.Get(ColorPickerColorKeys.MarkerOutline);
        private readonly Color markerFill = ColorPickerColors.Get(ColorPickerColorKeys.HueMarkerFill);

        /// <summary>
        /// Gets or sets the hue selected on the hue strip.
        /// </summary>
        public float Hue { get; set; }

        /// <summary>
        /// Draws the hue spectrum strip and its selection indicator.
        /// </summary>
        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            if (dirtyRect.Width <= 0 || dirtyRect.Height <= 0) return;

            canvas.SetFillPaint(huePaint, dirtyRect);
            canvas.FillRoundedRectangle(dirtyRect, dirtyRect.Height / 2);

            float x = Hue / 360f * dirtyRect.Width;
            canvas.StrokeSize = 2;
            canvas.StrokeColor = markerOutline;
            canvas.FillColor = markerFill;

            canvas.FillEllipse(x - 7, dirtyRect.Center.Y - 7, 14, 14);
            canvas.DrawEllipse(x - 7, dirtyRect.Center.Y - 7, 14, 14);

            canvas.StrokeColor = markerOutline;

            canvas.DrawEllipse(x - 5, dirtyRect.Center.Y - 5, 10, 10);
        }
    }
}
