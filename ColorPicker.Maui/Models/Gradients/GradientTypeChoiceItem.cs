using ColorCoreLib.Enums;

namespace ColorPicker.Maui.Models.Gradients
{
    /// <summary>
    /// Describes a selectable gradient type in the gradient editor.
    /// </summary>
    /// <param name="AutomationId">Stable automation identifier used by UI tests.</param>
    /// <param name="Description">Accessible display description.</param>
    /// <param name="Type">Gradient algorithm represented by this choice.</param>
    /// <param name="IconSource">Image shown for the gradient type.</param>
    /// <param name="IsSelected">Whether this option is currently selected.</param>
    /// <param name="BackgroundColor">Background color of the choice tile.</param>
    /// <param name="BorderColor">Border color of the choice tile.</param>
    /// <param name="BorderWidth">Border thickness of the choice tile.</param>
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
