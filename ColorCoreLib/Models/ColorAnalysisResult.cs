namespace ColorCoreLib.Models;

/// <summary>
/// Result returned by a media or data color-analysis operation.
/// </summary>
/// <param name="Palette">Extracted or statistically generated colors.</param>
/// <param name="Gradient">Gradient constructed from the palette.</param>
/// <param name="Source">Source file, URL, or descriptive identifier.</param>
/// <param name="Method">Description of the analysis method.</param>
/// <param name="ProcessingTime">Elapsed processing time.</param>
/// <param name="Metrics">Optional numerical diagnostics such as frame count or spectral centroid.</param>
public sealed record ColorAnalysisResult(
    IReadOnlyList<ColorRgba> Palette,
    ColorGradient Gradient,
    string Source,
    string Method,
    TimeSpan ProcessingTime,
    IReadOnlyDictionary<string, double>? Metrics = null);
