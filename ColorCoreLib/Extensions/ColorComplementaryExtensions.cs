using ColorCoreLib.Models;

namespace ColorCoreLib.Extensions;

/// <summary>
/// Designer-oriented complementary and opposite-color transformations.
/// </summary>
public static class ColorComplementaryExtensions
{
    /// <summary>
    /// Returns the HSL complementary color by rotating the hue by 180 degrees.
    /// Saturation, lightness and alpha are preserved.
    /// </summary>
    public static ColorRgba GetComplementaryColor(this ColorRgba color) => color.GetComplementaryColor(180f, preserveLightness: true);

    /// <summary>
    /// Rotates the hue by the specified number of degrees. By default, saturation,
    /// lightness and alpha are preserved; setting preserveLightness to false uses
    /// the HSV value component instead of HSL lightness.
    /// </summary>
    public static ColorRgba GetComplementaryColor(
        this ColorRgba color,
        float hueRotationDegrees,
        bool preserveLightness = true)
    {
        if (!float.IsFinite(hueRotationDegrees)) throw new ArgumentOutOfRangeException(nameof(hueRotationDegrees));

        if (preserveLightness)
        {
            (float Hue, float Saturation, float Lightness) hsl = color.ToHsl();

            return ColorRgba.FromHsl(
                hsl.Hue + hueRotationDegrees,
                hsl.Saturation,
                hsl.Lightness,
                color.A);
        }

        (float Hue, float Saturation, float Value) hsv = color.ToHsv();

        return ColorRgba.FromHsv(
            hsv.Hue + hueRotationDegrees,
            hsv.Saturation,
            hsv.Value,
            color.A);
    }

    /// <summary>
    /// Returns the arithmetic RGB inverse (photo-negative), not a hue-wheel complement.
    /// Alpha is preserved.
    /// </summary>
    public static ColorRgba GetRgbInverse(this ColorRgba color) => new(1f - color.R, 1f - color.G, 1f - color.B, color.A);

    /// <summary>
    /// Returns the complementary version of every gradient stop while preserving
    /// geometry, interpolation, stop positions and alpha.
    /// </summary>
    public static ColorGradient GetComplementaryGradient(
        this ColorGradient gradient,
        float hueRotationDegrees = 180f,
        bool preserveLightness = true)
    {
        ArgumentNullException.ThrowIfNull(gradient);

        return gradient with
        {
            Stops = gradient.Normalize().Stops
                .Select(stop => stop with
                {
                    Color = stop.Color.GetComplementaryColor(hueRotationDegrees, preserveLightness)
                })
                .ToArray()
        };
    }

    /// <summary>
    /// Returns the two neighboring colors of a triadic color scheme.
    /// </summary>
    public static (ColorRgba First, ColorRgba Second) GetTriadicColors(this ColorRgba color) =>
        (color.GetComplementaryColor(120f), color.GetComplementaryColor(240f));
}
