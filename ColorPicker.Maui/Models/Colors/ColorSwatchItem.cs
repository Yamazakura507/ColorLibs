using ColorCoreLib.Models;

namespace ColorPicker.Maui.Models.Colors
{
    public sealed record ColorSwatchItem(ColorRgba Color, Color BackgroundColor, Color BorderColor, double BorderWidth, string AutomationId);
}
