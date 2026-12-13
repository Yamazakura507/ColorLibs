namespace ColorCoreLib.Models;

/// <summary>
/// A color located at a normalized position along a gradient.
/// </summary>
/// <param name="Offset">Position in the range 0–1.</param>
/// <param name="Color">RGBA color at this position.</param>
public sealed record GradientStop(float Offset, ColorRgba Color)
{
    /// <summary>
    /// Initializes a gradient stop at the transparent origin.
    /// </summary>
    public GradientStop() : this(0f, ColorRgba.Transparent) { }
}
