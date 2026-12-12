using ColorCoreLib.Models;
using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;

namespace ColorPicker.Maui.Services.Drawables
{
    /// <summary>
    /// Renders the two-dimensional color selection field.
    /// </summary>
    internal sealed class ColorFieldDrawable : IDrawable
    {
        private readonly Color white = ColorPickerColors.Get(ColorPickerColorKeys.White);
        private readonly Color transparent = ColorPickerColors.Get(ColorPickerColorKeys.Transparent);
        private readonly Color black = ColorPickerColors.Get(ColorPickerColorKeys.Black);
        private readonly Color markerOutline = ColorPickerColors.Get(ColorPickerColorKeys.MarkerOutline);
        private readonly Color markerShadow = ColorPickerColors.Get(ColorPickerColorKeys.MarkerShadow);
        private readonly LinearGradientPaint verticalPaint;
        private LinearGradientPaint horizontalPaint = null!;

        /// <summary>
        /// Gets the hue represented by the current color-field selection.
        /// </summary>
        public float Hue { get; private set; }
        /// <summary>
        /// Gets the saturation represented by the current color-field selection.
        /// </summary>
        public float Saturation { get; private set; }
        /// <summary>
        /// Gets the value or brightness represented by the current color-field selection.
        /// </summary>
        public float Value { get; private set; }

        public ColorFieldDrawable()
        {
            verticalPaint = new LinearGradientPaint(
                [
                    new PaintGradientStop(0, transparent),
                    new PaintGradientStop(1, black)
                ],
                new Point(0, 0), new Point(0, 1));

            SetSelection(0, 1, 1);
        }

        /// <summary>
        /// Sets the hue, saturation, and value coordinates for the color-field selection.
        /// </summary>
        public void SetSelection(float hue, float saturation, float value)
        {
            bool hueChanged = MathF.Abs(Hue - hue) > 0.001f || horizontalPaint is null;

            Hue = hue;
            Saturation = saturation;
            Value = value;

            if (!hueChanged) return;

            ColorRgba pureHue = ColorRgba.FromHsv(hue, 1, 1);

            horizontalPaint = new LinearGradientPaint(
                [
                    new PaintGradientStop(0, white),
                    new PaintGradientStop(1, new Color(pureHue.R, pureHue.G, pureHue.B))
                ],
                new Point(0, 0), new Point(1, 0));
        }

        /// <summary>
        /// Draws the two-dimensional hue and saturation/value color field.
        /// </summary>
        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            if (dirtyRect.Width <= 0 || dirtyRect.Height <= 0) return;

            canvas.SetFillPaint(horizontalPaint, dirtyRect);
            canvas.FillRectangle(dirtyRect);

            canvas.SetFillPaint(verticalPaint, dirtyRect);
            canvas.FillRectangle(dirtyRect);

            float x = Saturation * dirtyRect.Width;
            float y = (1f - Value) * dirtyRect.Height;

            canvas.StrokeSize = 3;
            canvas.StrokeColor = markerShadow;

            canvas.DrawEllipse(x - 8, y - 8, 16, 16);

            canvas.StrokeSize = 2;
            canvas.StrokeColor = markerOutline;

            canvas.DrawEllipse(x - 8, y - 8, 16, 16);
        }
    }
}
