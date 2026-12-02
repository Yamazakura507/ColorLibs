namespace ColorCoreLib.Enums;

/// <summary>
/// Color space used when interpolating between gradient stops.
/// </summary>
public enum ColorInterpolation
{
    /// <summary>
    /// Gamma-encoded standard RGB interpolation.
    /// </summary>
    Srgb,
    /// <summary>
    /// Linear-light RGB interpolation.
    /// </summary>
    LinearRgb,
    /// <summary>
    /// Hue, saturation and lightness interpolation.
    /// </summary>
    Hsl,
    /// <summary>
    /// Perceptually uniform OKLab interpolation.
    /// </summary>
    Oklab
}
