using ColorCoreLib.Models;
using ColorPicker.Maui.Models.Abstract;
using MauiColors = Microsoft.Maui.Graphics.Colors;

namespace ColorPicker.Maui.Models.Harmony
{
    public sealed class HarmonySwatchItem : ObservablePickerItem
    {
        private ColorRgba color;
        private Color backgroundColor = MauiColors.Transparent;
        private Color borderColor = MauiColors.Transparent;
        private double borderWidth;
        private string automationId = string.Empty;
        private string description = string.Empty;

        public ColorRgba Color
        {
            get => color;
            set => SetProperty(ref color, value, nameof(Color));
        }

        public Color BackgroundColor
        {
            get => backgroundColor;
            set => SetProperty(ref backgroundColor, value, nameof(BackgroundColor));
        }

        public Color BorderColor
        {
            get => borderColor;
            set => SetProperty(ref borderColor, value, nameof(BorderColor));
        }

        public double BorderWidth
        {
            get => borderWidth;
            set => SetProperty(ref borderWidth, value, nameof(BorderWidth));
        }

        public string AutomationId
        {
            get => automationId;
            set => SetProperty(ref automationId, value, nameof(AutomationId));
        }

        public string Description
        {
            get => description;
            set => SetProperty(ref description, value, nameof(Description));
        }
    }
}
