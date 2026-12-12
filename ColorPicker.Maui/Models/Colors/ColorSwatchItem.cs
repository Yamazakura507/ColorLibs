using ColorCoreLib.Models;

namespace ColorPicker.Maui.Models.Colors
{
    /// <summary>
    /// Describes a color swatch and the visual treatment of its selection tile.
    /// </summary>
    /// <param name="Color">Color represented by the swatch.</param>
    /// <param name="BackgroundColor">Tile background color.</param>
    /// <param name="BorderColor">Tile border color.</param>
    /// <param name="BorderWidth">Tile border thickness.</param>
    /// <param name="AutomationId">Stable automation identifier used by UI tests.</param>
    public sealed record ColorSwatchItem(ColorRgba Color, Color BackgroundColor, Color BorderColor, double BorderWidth, string AutomationId);
}
