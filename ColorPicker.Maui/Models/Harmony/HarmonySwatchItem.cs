using ColorCoreLib.Models;
using ColorPicker.Maui.Models.Abstract;
using MauiColors = Microsoft.Maui.Graphics.Colors;

namespace ColorPicker.Maui.Models.Harmony
{
    /// <summary>
    /// Stores a color-harmony swatch and its bindable visual and accessibility properties.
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
        /// Gets or sets the RGBA color represented by the swatch.
        /// </summary>
        public ColorRgba Color
        {
            get => color;
            set => SetProperty(ref color, value, nameof(Color));
        }

        /// <summary>
        /// Gets or sets the swatch background color.
        /// </summary>
        public Color BackgroundColor
        {
            get => backgroundColor;
            set => SetProperty(ref backgroundColor, value, nameof(BackgroundColor));
        }

        /// <summary>
        /// Gets or sets the swatch border color.
        /// </summary>
        public Color BorderColor
        {
            get => borderColor;
            set => SetProperty(ref borderColor, value, nameof(BorderColor));
        }

        /// <summary>
        /// Gets or sets the width of the swatch border.
        /// </summary>
        public double BorderWidth
        {
            get => borderWidth;
            set => SetProperty(ref borderWidth, value, nameof(BorderWidth));
        }

        /// <summary>
        /// Gets or sets the automation identifier assigned to the swatch.
        /// </summary>
        public string AutomationId
        {
            get => automationId;
            set => SetProperty(ref automationId, value, nameof(AutomationId));
        }

        /// <summary>
        /// Gets or sets the accessible description of the swatch.
        /// </summary>
        public string Description
        {
            get => description;
            set => SetProperty(ref description, value, nameof(Description));
        }
    }
}
