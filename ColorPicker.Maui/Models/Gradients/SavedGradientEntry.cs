using ColorCoreLib.Models;

namespace ColorPicker.Maui.Models
{
    /// <summary>
    /// Stores a saved gradient together with its display metadata.
    /// </summary>
    internal sealed record SavedGradientEntry(string Name, ColorGradient Gradient);
}
