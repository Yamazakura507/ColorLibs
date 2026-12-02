using ColorCoreLib.Models;
using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;

namespace ColorPicker.Maui.Services.Drawables
{
    internal sealed class PickerPreviewDrawable : IDrawable
    {
        private const int Columns = 200;
        private Color[] samples = [];
        private Color borderColor = Colors.Gray;

        public void SetGradient(ColorGradient gradient)
        {
            Color[] nextSamples = new Color[Columns];

            for (int index = 0; index < Columns; index++)
            {
                ColorRgba color = gradient.SampleAt((float)index / (Columns - 1), 0.5f);

                nextSamples[index] = new Color(color.R, color.G, color.B, color.A);
            }

            samples = nextSamples;
            borderColor = ColorPickerColors.ForTheme(ColorPickerColorKeys.BorderLight, ColorPickerColorKeys.BorderDark);
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            if (dirtyRect.Width <= 0 || dirtyRect.Height <= 0 || samples.Length == 0) return;

            for (int index = 0; index < samples.Length; index++)
            {
                canvas.FillColor = samples[index];
                float left = dirtyRect.Left + dirtyRect.Width * index / samples.Length;

                canvas.FillRectangle(left, dirtyRect.Top, dirtyRect.Width / samples.Length + 0.6f, dirtyRect.Height);
            }

            canvas.StrokeSize = 1;
            canvas.StrokeColor = borderColor;

            canvas.DrawRoundedRectangle(dirtyRect, dirtyRect.Height / 2);
        }
    }
}
