using ColorCoreLib.Converters;
using System.ComponentModel;
using System.Globalization;

namespace ColorCoreLib.Models;

/// <summary>
/// Immutable normalized RGBA color with conversion helpers for HEX, HSV, HSL and luminance.
/// Every channel is clamped to the inclusive range 0–1 by the constructor.
/// </summary>
[TypeConverter(typeof(ColorRgbaTypeConverter))]
public readonly record struct ColorRgba
{
    /// <summary>
    /// Normalized red channel.
    /// </summary>
    public float R { get; }
    /// <summary>
    /// Normalized green channel.
    /// </summary>
    public float G { get; }
    /// <summary>
    /// Normalized blue channel.
    /// </summary>
    public float B { get; }
    /// <summary>
    /// Normalized alpha/opacity channel.
    /// </summary>
    public float A { get; }

    /// <summary>
    /// Creates a color and clamps each channel to 0–1.
    /// </summary>
    [System.Text.Json.Serialization.JsonConstructor]
    public ColorRgba(float r, float g, float b, float a = 1f)
    {
        R = Clamp01(r);
        G = Clamp01(g);
        B = Clamp01(b);
        A = Clamp01(a);
    }

    /// <summary>
    /// Gets a fully transparent black color.
    /// </summary>
    public static ColorRgba Transparent => new(0, 0, 0, 0);
    /// <summary>
    /// Gets opaque black.
    /// </summary>
    public static ColorRgba Black => new(0, 0, 0);
    /// <summary>
    /// Gets opaque white.
    /// </summary>
    public static ColorRgba White => new(1, 1, 1);
    /// <summary>
    /// Gets opaque red.
    /// </summary>
    public static ColorRgba Red => new(1, 0, 0);
    /// <summary>
    /// Gets opaque green.
    /// </summary>
    public static ColorRgba Green => new(0, 1, 0);
    /// <summary>
    /// Gets opaque blue.
    /// </summary>
    public static ColorRgba Blue => new(0, 0, 1);

    /// <summary>
    /// Creates an RGBA color from 8-bit channel values.
    /// </summary>
    /// <param name="r">Red channel from 0 to 255.</param>
    /// <param name="g">Green channel from 0 to 255.</param>
    /// <param name="b">Blue channel from 0 to 255.</param>
    /// <param name="a">Alpha channel from 0 to 255.</param>
    public static ColorRgba FromBytes(byte r, byte g, byte b, byte a = 255) => new(r / 255f, g / 255f, b / 255f, a / 255f);

    /// <summary>
    /// Parses #RGB, #RGBA, #RRGGBB or #RRGGBBAA notation.
    /// </summary>
    /// <param name="value">HEX color string, optionally prefixed with #.</param>
    /// <exception cref="FormatException">The input is not a supported HEX color.</exception>
    public static ColorRgba FromHex(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        return TryFromHex(value, out ColorRgba color)
            ? color
            : throw new FormatException("'" + value + "' is not a valid #RGB, #RGBA, #RRGGBB or #RRGGBBAA color.");
    }

    /// <summary>
    /// Parses #RGB, #RGBA, #RRGGBB or #RRGGBBAA notation without throwing, which keeps
    /// per-keystroke validation of a HEX entry free of exceptions.
    /// </summary>
    /// <param name="value">HEX color string, optionally prefixed with #.</param>
    /// <param name="color">The parsed color, or the default value when parsing fails.</param>
    /// <returns><see langword="true"/> when <paramref name="value"/> is a supported HEX color.</returns>
    public static bool TryFromHex(string? value, out ColorRgba color)
    {
        color = default;

        if (string.IsNullOrWhiteSpace(value)) return false;

        string hex = value.Trim();

        if (hex.StartsWith('#')) hex = hex[1..];
        if (hex.Contains('#')) return false;

        if (hex.Length is 3 or 4) hex = string.Concat(hex.Select(c => new string(c, 2)));
        if (hex.Length == 6) hex += "FF";
        if (hex.Length != 8 || !uint.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint rgba)) return false;

        color = FromBytes((byte)(rgba >> 24), (byte)(rgba >> 16), (byte)(rgba >> 8), (byte)rgba);

        return true;
    }

    /// <summary>
    /// Formats the color as #RRGGBB or #RRGGBBAA.
    /// </summary>
    /// <param name="includeAlpha">Whether to include the alpha channel.</param>
    public string ToHex(bool includeAlpha = false)
    {
        byte r = (byte)MathF.Round(R * 255);
        byte g = (byte)MathF.Round(G * 255);
        byte b = (byte)MathF.Round(B * 255);
        byte a = (byte)MathF.Round(A * 255);

        return includeAlpha ? $"#{r:X2}{g:X2}{b:X2}{a:X2}" : $"#{r:X2}{g:X2}{b:X2}";
    }

    /// <summary>
    /// Gets relative linear-light luminance using the sRGB/Rec. 709 coefficients.
    /// </summary>
    public float Luminance => 0.2126f * Linearize(R) + 0.7152f * Linearize(G) + 0.0722f * Linearize(B);

    /// <summary>
    /// Converts the color to HSV and returns hue degrees, saturation and value.
    /// </summary>
    public (float Hue, float Saturation, float Value) ToHsv()
    {
        float max = MathF.Max(R, MathF.Max(G, B));
        float min = MathF.Min(R, MathF.Min(G, B));
        float delta = max - min;
        float h = GetHue(delta, max, min);

        if (h < 0) h += 360;

        return (h, max == 0 ? 0 : delta / max, max);
    }

    /// <summary>
    /// Converts the color to HSL and returns hue degrees, saturation and lightness.
    /// </summary>
    public (float Hue, float Saturation, float Lightness) ToHsl()
    {
        float max = MathF.Max(R, MathF.Max(G, B));
        float min = MathF.Min(R, MathF.Min(G, B));
        float delta = max - min;
        float l = (max + min) / 2f;
        float s = delta == 0 ? 0 : delta / (1 - MathF.Abs(2 * l - 1));
        float h = GetHue(delta, max, min);

        return (h < 0 ? h + 360 : h, s, l);
    }

    /// <summary>
    /// Creates a color from HSV components.
    /// </summary>
    /// <param name="hue">Hue angle in degrees.</param>
    /// <param name="saturation">Saturation from 0 to 1.</param>
    /// <param name="value">Value/brightness from 0 to 1.</param>
    /// <param name="alpha">Alpha from 0 to 1.</param>
    public static ColorRgba FromHsv(float hue, float saturation, float value, float alpha = 1)
    {
        hue = ((hue % 360) + 360) % 360;
        saturation = Clamp01(saturation);
        value = Clamp01(value);

        float c = value * saturation;
        float x = c * (1 - MathF.Abs((hue / 60f % 2) - 1));
        float m = value - c;

        (float r, float g, float b) = hue switch
        {
            < 60 => (c, x, 0f),
            < 120 => (x, c, 0f),
            < 180 => (0f, c, x),
            < 240 => (0f, x, c),
            < 300 => (x, 0f, c),
            _ => (c, 0f, x)
        };

        return new(r + m, g + m, b + m, alpha);
    }

    /// <summary>
    /// Creates a color from HSL components.
    /// </summary>
    /// <param name="hue">Hue angle in degrees.</param>
    /// <param name="saturation">Saturation from 0 to 1.</param>
    /// <param name="lightness">Lightness from 0 to 1.</param>
    /// <param name="alpha">Alpha from 0 to 1.</param>
    public static ColorRgba FromHsl(float hue, float saturation, float lightness, float alpha = 1)
    {
        hue = ((hue % 360) + 360) % 360;
        saturation = Clamp01(saturation);
        lightness = Clamp01(lightness);

        float c = (1 - MathF.Abs(2 * lightness - 1)) * saturation;
        float x = c * (1 - MathF.Abs((hue / 60f % 2) - 1));
        float m = lightness - c / 2;

        (float r, float g, float b) = hue switch
        {
            < 60 => (c, x, 0f),
            < 120 => (x, c, 0f),
            < 180 => (0f, c, x),
            < 240 => (0f, x, c),
            < 300 => (x, 0f, c),
            _ => (c, 0f, x)
        };

        return new(r + m, g + m, b + m, alpha);
    }

    /// <summary>
    /// Returns the same RGB channels with the supplied alpha value.
    /// </summary>
    public ColorRgba WithAlpha(float alpha) => new(R, G, B, alpha);

    /// <summary>
    /// Returns a newly clamped copy of this color.
    /// </summary>
    public ColorRgba Clamp() => new(R, G, B, A);

    /// <summary>
    /// Linearly interpolates two RGBA colors with the amount clamped to 0–1.
    /// </summary>
    public static ColorRgba Lerp(ColorRgba a, ColorRgba b, float amount)
    {
        amount = Clamp01(amount);

        return new(
            a.R + (b.R - a.R) * amount,
            a.G + (b.G - a.G) * amount,
            a.B + (b.B - a.B) * amount,
            a.A + (b.A - a.A) * amount);
    }

    internal static float Clamp01(float value) => Math.Clamp(float.IsFinite(value) ? value : 0f, 0f, 1f);
    internal static float Linearize(float value) => value <= 0.04045f ? value / 12.92f : MathF.Pow((value + 0.055f) / 1.055f, 2.4f);
    internal static float EncodeSrgb(float value) => value <= 0.0031308f ? value * 12.92f : 1.055f * MathF.Pow(MathF.Max(0, value), 1 / 2.4f) - 0.055f;

    private float GetHue(float delta, float max, float min) =>
        delta == 0
            ? 0
            : max == R
                ? 60 * (((G - B) / delta) % 6)
                : max == G
                    ? 60 * ((B - R) / delta + 2)
                    : 60 * ((R - G) / delta + 4);

    /// <inheritdoc />
    public override string ToString() => ToHex(A < 1);
}
