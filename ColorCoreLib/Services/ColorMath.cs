using ColorCoreLib.Enums;
using ColorCoreLib.Models;

namespace ColorCoreLib.Services;

/// <summary>
/// Color-distance, interpolation, contrast and gradient construction algorithms.
/// </summary>
public static class ColorMath
{
    private const float AchromaticSaturation = 1e-4f;

    /// <summary>
    /// Computes Euclidean distance in normalized RGB space.
    /// </summary>
    public static float Distance(this ColorRgba a, ColorRgba b)
    {
        float dr = a.R - b.R; var dg = a.G - b.G; var db = a.B - b.B;

        return MathF.Sqrt(dr * dr + dg * dg + db * db);
    }

    /// <summary>
    /// Interpolates two colors in the selected color space.
    /// </summary>
    /// <param name="a">First endpoint.</param><param name="b">Second endpoint.</param><param name="t">Interpolation amount, clamped to 0–1.</param><param name="space">Interpolation color space.</param>
    public static ColorRgba Interpolate(this ColorRgba a, ColorRgba b, float t, ColorInterpolation space)
    {
        t = ColorRgba.Clamp01(t);

        switch (space)
        {
            case ColorInterpolation.Hsl:
                (float Hue, float Saturation, float Lightness) ah = a.ToHsl();
                (float Hue, float Saturation, float Lightness) bh = b.ToHsl();

                if (ah.Saturation < AchromaticSaturation) ah.Hue = bh.Hue;
                else if (bh.Saturation < AchromaticSaturation) bh.Hue = ah.Hue;

                float delta = ((bh.Hue - ah.Hue + 540) % 360) - 180;

                return ColorRgba.FromHsl(
                    ah.Hue + delta * t,
                    ah.Saturation + (bh.Saturation - ah.Saturation) * t,
                    ah.Lightness + (bh.Lightness - ah.Lightness) * t,
                    a.A + (b.A - a.A) * t);
            case ColorInterpolation.Oklab:
                return a.InterpolateOklab(b, t);
            case ColorInterpolation.LinearRgb:
                float r = ColorRgba.EncodeSrgb(ColorRgba.Linearize(a.R) + (ColorRgba.Linearize(b.R) - ColorRgba.Linearize(a.R)) * t);
                float g = ColorRgba.EncodeSrgb(ColorRgba.Linearize(a.G) + (ColorRgba.Linearize(b.G) - ColorRgba.Linearize(a.G)) * t);
                float blue = ColorRgba.EncodeSrgb(ColorRgba.Linearize(a.B) + (ColorRgba.Linearize(b.B) - ColorRgba.Linearize(a.B)) * t);

                return new(r, g, blue, a.A + (b.A - a.A) * t);
            default:
                return ColorRgba.Lerp(a, b, t);
        }
    }

    private static ColorRgba InterpolateOklab(this ColorRgba a, ColorRgba b, float t)
    {
        (float L, float A, float B) x = a.ToOklab();
        (float L, float A, float B) y = b.ToOklab();
        float l = x.L + (y.L - x.L) * t;
        float aa = x.A + (y.A - x.A) * t;
        float bb = x.B + (y.B - x.B) * t;
        float L = l + 0.3963377774f * aa + 0.2158037573f * bb;
        float M = l - 0.1055613458f * aa - 0.0638541728f * bb;
        float S = l - 0.0894841775f * aa - 1.2914855480f * bb;
        L = L * L * L; M = M * M * M; S = S * S * S;
        float r = 4.0767416621f * L - 3.3077115913f * M + 0.2309699292f * S;
        float g = -1.2684380046f * L + 2.6097574011f * M - 0.3413193965f * S;
        float blue = -0.0041960863f * L - 0.7034186147f * M + 1.7076147010f * S;

        return new (ColorRgba.EncodeSrgb(r), ColorRgba.EncodeSrgb(g), ColorRgba.EncodeSrgb(blue), a.A + (b.A - a.A) * t);
    }

    private static (float L, float A, float B) ToOklab(this ColorRgba color)
    {
        float r = ColorRgba.Linearize(color.R); 
        float g = ColorRgba.Linearize(color.G); 
        float b = ColorRgba.Linearize(color.B);
        float l = 0.4122214708f * r + 0.5363325363f * g + 0.0514459929f * b;
        float m = 0.2119034982f * r + 0.6806995451f * g + 0.1073969566f * b;
        float s = 0.0883024619f * r + 0.2817188376f * g + 0.6299787005f * b;
        float lp = MathF.Cbrt(l); var mp = MathF.Cbrt(m); var sp = MathF.Cbrt(s);

        return (0.2104542553f * lp + 0.7936177850f * mp - 0.0040720468f * sp,
            1.9779984951f * lp - 2.4285922050f * mp + 0.4505937099f * sp,
            0.0259040371f * lp + 0.7827717662f * mp - 0.8086757660f * sp);
    }

    /// <summary>
    /// Computes the WCAG relative-luminance contrast ratio between two colors.
    /// </summary>
    public static float ContrastRatio(this ColorRgba a, ColorRgba b)
    {
        float l1 = a.Luminance; 
        float l2 = b.Luminance;

        return (Math.Max(l1, l2) + 0.05f) / (Math.Min(l1, l2) + 0.05f);
    }

    /// <summary>
    /// Adjusts a foreground color toward black or white until the requested contrast ratio is met.
    /// </summary>
    public static ColorRgba EnsureContrast(this ColorRgba foreground, ColorRgba background, float minimumRatio = 4.5f)
    {
        if (foreground.ContrastRatio(background) >= minimumRatio) return foreground;

        ColorRgba preferred = foreground.Luminance > background.Luminance ? ColorRgba.White : ColorRgba.Black;
        ColorRgba opposite = preferred == ColorRgba.White ? ColorRgba.Black : ColorRgba.White;
        float preferredRatio = preferred.ContrastRatio(background);
        ColorRgba target = preferredRatio >= minimumRatio || preferredRatio >= opposite.ContrastRatio(background) ? preferred : opposite;
        float low = 0f; 
        float high = 1f;

        for (int i = 0; i < 20; i++)
        {
            float mid = (low + high) / 2;
            ColorRgba candidate = ColorRgba.Lerp(foreground, target, mid);

            if (candidate.ContrastRatio(background) >= minimumRatio) high = mid;
            else low = mid;
        }

        return ColorRgba.Lerp(foreground, target, high);
    }

    /// <summary>
    /// Creates an evenly spaced multi-stop gradient from a sequence of colors.
    /// </summary>
    public static ColorGradient CreateGradient(
        this IEnumerable<ColorRgba> colors, 
        GradientType type = GradientType.Linear,
        float angle = 0, 
        ColorInterpolation interpolation = ColorInterpolation.Srgb)
    {
        ColorRgba[] list = colors.ToArray();

        if (list.Length == 0) list = [ColorRgba.Black, ColorRgba.White];

        GradientStop[] stops = list.Select((color, i) => new GradientStop(list.Length == 1 ? i : (float)i / (list.Length - 1), color)).ToArray();

        return new ColorGradient { Stops = stops, Type = type, AngleDegrees = angle, Interpolation = interpolation }.Normalize();
    }
}
