using ColorCoreLib.Models;

namespace ColorPicker.Maui.Models.Gradients
{
    /// <summary>
    /// One gradient preview item displayed by the wrapping CollectionView grid.
    /// </summary>
    public sealed record GradientSwatchItem(Brush PreviewBrush, string Description, string AutomationId, ColorGradient Gradient);
}
