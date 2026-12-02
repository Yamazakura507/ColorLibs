using ColorCoreLib.Models;
using IKP.ThemeLibs.ColorPicker.Controls;
using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;

namespace ColorPicker.Maui.Services.Drawables
{
    internal sealed class GeometryDrawable : IDrawable
    {
        private const int SampleWidth = 64;
        private const int SampleHeight = 36;
        private Color[] samples = [];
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
            Color[] next = new Color[SampleWidth * SampleHeight];

            for (int y = 0; y < SampleHeight; y++)
            {
                for (int x = 0; x < SampleWidth; x++)
                {
                    ColorRgba color = gradient.SampleAt((float)x / (SampleWidth - 1), (float)y / (SampleHeight - 1));
                    next[y * SampleWidth + x] = new Color(color.R, color.G, color.B, color.A);
                }
            }

            samples = next;
            accent = ColorPickerColors.Get(ColorPickerColorKeys.Accent);
            handleOutline = ColorPickerColors.Get(ColorPickerColorKeys.MarkerOutline);
            handleShadow = ColorPickerColors.Get(ColorPickerColorKeys.MarkerShadow);
            guide = ColorPickerColors.Get(ColorPickerColorKeys.White);
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            if (samples.Length == 0 || dirtyRect.Width <= 0 || dirtyRect.Height <= 0) return;

            float cellWidth = dirtyRect.Width / SampleWidth;
            float cellHeight = dirtyRect.Height / SampleHeight;

            for (int y = 0; y < SampleHeight; y++)
            {
                for (int x = 0; x < SampleWidth; x++)
                {
                    canvas.FillColor = samples[y * SampleWidth + x];
                    canvas.FillRectangle(dirtyRect.Left + x * cellWidth, dirtyRect.Top + y * cellHeight, cellWidth + 0.5f, cellHeight + 0.5f);
                }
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
}
