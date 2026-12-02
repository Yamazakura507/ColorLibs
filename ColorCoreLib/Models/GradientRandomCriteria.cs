using ColorCoreLib.Enums;

namespace ColorCoreLib.Models;

/// <summary>
/// Constraints for generating a gradient, including geometry, stop count and color criteria.
/// </summary>
public sealed record GradientRandomCriteria
{
    /// <summary>
    /// Requested number of stops, clamped by the generator.
    /// </summary>
    public int StopCount { get; init; } = 4;
    /// <summary>
    /// Gradient geometry type.
    /// </summary>
    public GradientType Type { get; init; } = GradientType.Linear;
    /// <summary>
    /// Color space used to interpolate between stops.
    /// </summary>
    public ColorInterpolation Interpolation { get; init; } = ColorInterpolation.Oklab;
    /// <summary>
    /// Minimum generated angle in degrees.
    /// </summary>
    public float MinAngle { get; init; }
    /// <summary>
    /// Maximum generated angle in degrees.
    /// </summary>
    public float MaxAngle { get; init; } = 360;
    /// <summary>
    /// Whether colors should be generated as a coordinated harmony.
    /// </summary>
    public bool Harmonious { get; init; } = true;
    /// <summary>
    /// Constraints applied to generated stop colors.
    /// </summary>
    public ColorRandomCriteria ColorCriteria { get; init; } = new()
    {
        MinSaturation = 0.35f,
        MaxSaturation = 0.95f,
        MinValue = 0.45f,
        MaxValue = 1
    };
}
