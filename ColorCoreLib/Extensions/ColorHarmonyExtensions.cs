using ColorCoreLib.Enums;
using ColorCoreLib.Models;

namespace ColorCoreLib.Extensions;

/// <summary>
/// Creates designer-oriented color schemes in HSL space.
/// </summary>
public static class ColorHarmonyExtensions
{
    /// <summary>
    /// Creates a color harmony around the specified base color.
    /// </summary>
    public static IReadOnlyList<ColorRgba> GetHarmony(this ColorRgba color, ColorHarmonyType harmony, int analogousColorCount = 5)
    {
        (float Hue, float Saturation, float Lightness) hsl = color.ToHsl();

        return harmony switch
        {
            ColorHarmonyType.Complementary =>
            [
                color,
                ColorRgba.FromHsl(hsl.Hue + 180f, hsl.Saturation, hsl.Lightness, color.A)
            ],
            ColorHarmonyType.Analogous => color.CreateAnalogous(analogousColorCount),
            ColorHarmonyType.Triadic =>
            [
                color,
                ColorRgba.FromHsl(hsl.Hue + 120f, hsl.Saturation, hsl.Lightness, color.A),
                ColorRgba.FromHsl(hsl.Hue + 240f, hsl.Saturation, hsl.Lightness, color.A)
            ],
            ColorHarmonyType.SplitComplementary =>
            [
                color,
                ColorRgba.FromHsl(hsl.Hue + 150f, hsl.Saturation, hsl.Lightness, color.A),
                ColorRgba.FromHsl(hsl.Hue + 210f, hsl.Saturation, hsl.Lightness, color.A)
            ],
            ColorHarmonyType.Tetradic =>
            [
                color,
                ColorRgba.FromHsl(hsl.Hue + 90f, hsl.Saturation, hsl.Lightness, color.A),
                ColorRgba.FromHsl(hsl.Hue + 180f, hsl.Saturation, hsl.Lightness, color.A),
                ColorRgba.FromHsl(hsl.Hue + 270f, hsl.Saturation, hsl.Lightness, color.A)
            ],
            ColorHarmonyType.Monochromatic => CreateMonochromatic(color, analogousColorCount),
            _ => throw new ArgumentOutOfRangeException(nameof(harmony), harmony, "Unknown harmony type.")
        };
    }

    private static ColorRgba[] CreateAnalogous(this ColorRgba color, int count) =>
        color.GeneratePalette(count, forceOdd: true, (hsl, t) => ColorRgba.FromHsl(hsl.H + float.Lerp(-30f, 30f, t), hsl.S, hsl.L, color.A));

    private static ColorRgba[] CreateMonochromatic(this ColorRgba color, int count) =>
        color.GeneratePalette(count, forceOdd: false, (hsl, t) => ColorRgba.FromHsl(hsl.H, hsl.S, float.Lerp(0.12f, 0.88f, t), color.A));

    private static ColorRgba[] GeneratePalette(this ColorRgba color, int count, bool forceOdd, Func<(float H, float S, float L), float, ColorRgba> selector)
    {
        count = Math.Clamp(count, 3, 9);

        if (forceOdd && (count & 1) == 0) count++;

        (float, float, float) hsl = color.ToHsl();
        ColorRgba[] result = new ColorRgba[count];
        float step = 1f / (count - 1);

        for (int i = 0; i < count; i++) result[i] = selector(hsl, i * step);

        result[count / 2] = color;

        return result;
    }
}
