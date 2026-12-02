using ColorCoreLib.Enums;
using ColorPicker.Maui.Models.Abstract;

namespace ColorPicker.Maui.Models.Harmony
{
    public sealed class HarmonyChoiceItem : ObservablePickerItem
    {
        private Color backgroundColor;
        private Color borderColor;
        private double borderWidth;

        public string AutomationId { get; }
        public string Description { get; }
        public ColorHarmonyType HarmonyType { get; }
        public ImageSource IconSource { get; }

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

        public HarmonyChoiceItem(
            string automationId,
            string description,
            ColorHarmonyType harmonyType,
            ImageSource iconSource,
            Color backgroundColor,
            Color borderColor,
            double borderWidth)
        {
            AutomationId = automationId;
            Description = description;
            HarmonyType = harmonyType;
            IconSource = iconSource;
            this.backgroundColor = backgroundColor;
            this.borderColor = borderColor;
            this.borderWidth = borderWidth;
        }
    }
}
