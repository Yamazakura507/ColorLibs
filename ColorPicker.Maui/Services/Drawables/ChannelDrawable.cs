using ColorCoreLib.Models;
using ColorPicker.Maui.Enums;
using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;

namespace ColorPicker.Maui.Services.Drawables
{
    internal sealed class ChannelDrawable : IDrawable
    {
        private ColorChannelKind channel;
        private ColorRgba color;
        private Color outline = Colors.Gray;
        private Color marker = Colors.White;
        private Color markerShadow = Colors.Black;
        private Color markerBorder = Colors.Gray;
        private Color checkerLight = Colors.White;
        private Color checkerDark = Colors.LightGray;
        private LinearGradientPaint ramp = null!;

        public void SetState(ColorChannelKind currentChannel, ColorRgba selectedColor)
        {
            channel = currentChannel;
            color = selectedColor;
            outline = ColorPickerColors.ForTheme(ColorPickerColorKeys.TrackOutlineLight, ColorPickerColorKeys.TrackOutlineDark);
            marker = ColorPickerColors.Get(ColorPickerColorKeys.MarkerOutline);
            markerShadow = ColorPickerColors.Get(ColorPickerColorKeys.MarkerShadow);
            markerBorder = ColorPickerColors.Get(ColorPickerColorKeys.TrackOutlineDark);
            checkerLight = ColorPickerColors.Get(ColorPickerColorKeys.CheckerLight);
            checkerDark = ColorPickerColors.Get(ColorPickerColorKeys.CheckerDark);

            Color first;
            Color last;

            switch (channel)
            {
                case ColorChannelKind.Red:
                    first = new Color(0, color.G, color.B);
                    last = new Color(1, color.G, color.B);
                    break;
                case ColorChannelKind.Green:
                    first = new Color(color.R, 0, color.B);
                    last = new Color(color.R, 1, color.B);
                    break;
                case ColorChannelKind.Blue:
                    first = new Color(color.R, color.G, 0);
                    last = new Color(color.R, color.G, 1);
                    break;
                default:
                    first = new Color(color.R, color.G, color.B, 0);
                    last = new Color(color.R, color.G, color.B, 1);
                    break;
            }

            ramp = new LinearGradientPaint([new PaintGradientStop(0, first), new PaintGradientStop(1, last)], new Point(0, 0), new Point(1, 0));
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            if (dirtyRect.Width <= 0 || dirtyRect.Height <= 0) return;

            RectF track = new (dirtyRect.Left + 1, dirtyRect.Center.Y - 6, Math.Max(1, dirtyRect.Width - 2), 12);

            if (channel == ColorChannelKind.Alpha)
            {
                const int columns = 20;
                const int rows = 2;
                float cellWidth = track.Width / columns;
                float cellHeight = track.Height / rows;

                for (int row = 0; row < rows; row++)
                {
                    for (int column = 0; column < columns; column++)
                    {
                        canvas.FillColor = (row + column) % 2 == 0 ? checkerLight : checkerDark;
                        canvas.FillRectangle(track.Left + column * cellWidth, track.Top + row * cellHeight,
                            cellWidth + 0.4f, cellHeight + 0.4f);
                    }
                }
            }

            canvas.SetFillPaint(ramp, track);
            canvas.FillRoundedRectangle(track, track.Height / 2);

            canvas.StrokeSize = 1;
            canvas.StrokeColor = outline;

            canvas.DrawRoundedRectangle(track, track.Height / 2);

            float amount = channel switch
            {
                ColorChannelKind.Red => color.R,
                ColorChannelKind.Green => color.G,
                ColorChannelKind.Blue => color.B,
                ColorChannelKind.Alpha => color.A,
                _ => 0
            };
            float x = track.Left + amount * track.Width;

            canvas.FillColor = markerShadow;
            canvas.StrokeColor = markerShadow;

            canvas.FillRoundedRectangle(new RectF(x - 4.5f, track.Top - 5, 9, track.Height + 10), 3);
           
            canvas.FillColor = marker;
            canvas.StrokeColor = markerBorder;
            canvas.StrokeSize = 1;

            canvas.FillRoundedRectangle(new RectF(x - 3, track.Top - 4, 6, track.Height + 8), 2);
        }
    }
}
