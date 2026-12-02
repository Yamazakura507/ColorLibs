namespace ColorCoreLib.Models;

/// <summary>
/// Constraints for generating a color in HSV space, including preferred and excluded colors.
/// </summary>
public sealed record ColorRandomCriteria
{
    /// <summary>
    /// Minimum hue in degrees.
    /// </summary>
    public float MinHue { get; init; } = 0;
    /// <summary>
    /// Maximum hue in degrees.
    /// </summary>
    public float MaxHue { get; init; } = 360;
    /// <summary>
    /// Minimum HSV saturation.
    /// </summary>
    public float MinSaturation { get; init; }
    /// <summary>
    /// Maximum HSV saturation.
    /// </summary>
    public float MaxSaturation { get; init; } = 1;
    /// <summary>
    /// Minimum HSV value/brightness.
    /// </summary>
    public float MinValue { get; init; }
    /// <summary>
    /// Maximum HSV value/brightness.
    /// </summary>
    public float MaxValue { get; init; } = 1;
    /// <summary>
    /// Minimum alpha/opacity.
    /// </summary>
    public float MinAlpha { get; init; } = 1;
    /// <summary>
    /// Maximum alpha/opacity.
    /// </summary>
    public float MaxAlpha { get; init; } = 1;
    /// <summary>
    /// Minimum color-distance from every excluded color.
    /// </summary>
    public float MinimumDistanceFromAvoidedColors { get; init; }
    /// <summary>
    /// Colors the generator should avoid.
    /// </summary>
    public IReadOnlyList<ColorRgba> AvoidedColors { get; init; } = [];
    /// <summary>
    /// Optional colors that may be selected or used as a harmony seed.
    /// </summary>
    public IReadOnlyList<ColorRgba> PreferredColors { get; init; } = [];
}
