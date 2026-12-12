using ColorCoreLib.Enums;
using ColorPicker.Maui.Models.Abstract;

namespace ColorPicker.Maui.Models.Harmony
{
    /// <summary>
    /// Represents harmony choice item data used by the library.
    /// </summary>
    public sealed class HarmonyChoiceItem : ObservablePickerItem
    {
        private Color backgroundColor;
        private Color borderColor;
        private double borderWidth;

        /// <summary>
        /// Gets the automation id.
        /// </summary>
        public string AutomationId { get; }
        /// <summary>
        /// Gets the description.
        /// </summary>
        public string Description { get; }
        /// <summary>
        /// Gets the harmony type.
        /// </summary>
        public ColorHarmonyType HarmonyType { get; }
        /// <summary>
        /// Gets the icon source.
        /// </summary>
        public ImageSource IconSource { get; }

        /// <summary>
        /// Gets the background color value.
        /// </summary>
        public Color BackgroundColor
        {
            get => backgroundColor;
            set => SetProperty(ref backgroundColor, value, nameof(BackgroundColor));
        }

        /// <summary>
        /// Gets the border color value.
        /// </summary>
        public Color BorderColor
        {
            get => borderColor;
            set => SetProperty(ref borderColor, value, nameof(BorderColor));
        }

        /// <summary>
        /// Gets the border width value.
        /// </summary>
        public double BorderWidth
        {
            get => borderWidth;
            set => SetProperty(ref borderWidth, value, nameof(BorderWidth));
        }

        /// <summary>
        /// Executes the harmony choice item operation.
        /// </summary>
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
