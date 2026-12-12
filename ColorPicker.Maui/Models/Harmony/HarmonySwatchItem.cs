using ColorCoreLib.Models;
using ColorPicker.Maui.Models.Abstract;
using MauiColors = Microsoft.Maui.Graphics.Colors;

namespace ColorPicker.Maui.Models.Harmony
{
    /// <summary>
    /// Represents harmony swatch item data used by the library.
    /// </summary>
    public sealed class HarmonySwatchItem : ObservablePickerItem
    {
        private ColorRgba color;
        private Color backgroundColor = MauiColors.Transparent;
        private Color borderColor = MauiColors.Transparent;
        private double borderWidth;
        private string automationId = string.Empty;
        private string description = string.Empty;

        /// <summary>
        /// Gets the color value.
        /// </summary>
        public ColorRgba Color
        {
            get => color;
            set => SetProperty(ref color, value, nameof(Color));
        }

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
        /// Gets the automation id value.
        /// </summary>
        public string AutomationId
        {
            get => automationId;
            set => SetProperty(ref automationId, value, nameof(AutomationId));
        }

        /// <summary>
        /// Gets the description value.
        /// </summary>
        public string Description
        {
            get => description;
            set => SetProperty(ref description, value, nameof(Description));
        }
    }
}
