using ColorCoreLib.Enums;

namespace ColorPicker.Maui.Models.Gradients
{
    public sealed record InterpolationChoiceItem(
        string AutomationId,
        string Description,
        ColorInterpolation Interpolation,
        ImageSource IconSource,
        bool IsSelected,
        Color BackgroundColor,
        Color BorderColor,
        double BorderWidth);
}
