using ColorCoreLib.Enums;

namespace ColorPicker.Maui.Models.Gradients
{
    public sealed record GradientTypeChoiceItem(
        string AutomationId,
        string Description,
        GradientType Type,
        ImageSource IconSource,
        bool IsSelected,
        Color BackgroundColor,
        Color BorderColor,
        double BorderWidth);
}
