using ColorCoreLib.Enums;
using ColorCoreLib.Models;

namespace ColorCoreLib.Services;

/// <summary>
/// Color-effect, gradient-effect, compositing and named-preset operations.
/// </summary>
public static class ColorEffects
{
    /// <summary>
    /// Applies an immutable effect configuration to one RGBA color.
    /// </summary>
    public static ColorRgba Apply(this ColorRgba source, ColorEffectSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        ColorRgba c = source;
        (float Hue, float Saturation, float Value) hsv = c.ToHsv();

        if (settings.HueRotationDegrees != 0) c = ColorRgba.FromHsv(hsv.Hue + settings.HueRotationDegrees, hsv.Saturation, hsv.Value, c.A);
        if (settings.Saturation != 1 || settings.Vibrance != 0)
        {
            (float Hue, float Saturation, float Lightness) hsl = c.ToHsl();
            float vibranceFactor = 1 + settings.Vibrance * (1 - hsl.Saturation);
            c = ColorRgba.FromHsl(hsl.Hue, hsl.Saturation * settings.Saturation * vibranceFactor, hsl.Lightness, c.A);
        }

        float exposureFactor = MathF.Pow(2, settings.Exposure);
        float r = c.R * exposureFactor + settings.Brightness;
        float g = c.G * exposureFactor + settings.Brightness;
        float b = c.B * exposureFactor + settings.Brightness;

        r = (r - 0.5f) * settings.Contrast + 0.5f;
        g = (g - 0.5f) * settings.Contrast + 0.5f;
        b = (b - 0.5f) * settings.Contrast + 0.5f;

        float temp = settings.Temperature;
        float tint = settings.Tint;

        r += temp * 0.18f - tint * 0.06f;
        g += tint * 0.10f;
        b -= temp * 0.18f + tint * 0.06f;

        if (settings.RedFromRed != 1 || settings.RedFromGreen != 0 || settings.RedFromBlue != 0 ||
            settings.GreenFromRed != 0 || settings.GreenFromGreen != 1 || settings.GreenFromBlue != 0 ||
            settings.BlueFromRed != 0 || settings.BlueFromGreen != 0 || settings.BlueFromBlue != 1)
        {
            float rr = r * settings.RedFromRed + g * settings.RedFromGreen + b * settings.RedFromBlue;
            float gg = r * settings.GreenFromRed + g * settings.GreenFromGreen + b * settings.GreenFromBlue;
            float bb = r * settings.BlueFromRed + g * settings.BlueFromGreen + b * settings.BlueFromBlue;

            r = rr; g = gg; b = bb;
        }

        float gamma = Math.Clamp(settings.Gamma, 0.01f, 10f);

        r = MathF.Pow(MathF.Max(0, r), 1f / gamma);
        g = MathF.Pow(MathF.Max(0, g), 1f / gamma);
        b = MathF.Pow(MathF.Max(0, b), 1f / gamma);
        c = new (r, g, b, c.A);

        if (settings.GrayscaleAmount > 0)
        {
            float gray = ColorRgba.EncodeSrgb(c.Luminance);
            c = ColorRgba.Lerp(c, new (gray, gray, gray, c.A), settings.GrayscaleAmount);
        }
        if (settings.SepiaAmount > 0)
        {
            ColorRgba sepia = new (
                0.393f * c.R + 0.769f * c.G + 0.189f * c.B,
                0.349f * c.R + 0.686f * c.G + 0.168f * c.B,
                0.272f * c.R + 0.534f * c.G + 0.131f * c.B, c.A);

            c = ColorRgba.Lerp(c, sepia, settings.SepiaAmount);
        }
        if (settings.Colorize is { } colorize) c = ColorRgba.Lerp(c, new (colorize.R, colorize.G, colorize.B, c.A), settings.ColorizeAmount);
        if (settings.InvertAmount > 0) c = ColorRgba.Lerp(c, new(1 - c.R, 1 - c.G, 1 - c.B, c.A), settings.InvertAmount);
        if (settings.PosterizeLevels >= 2)
        {
            float levels = Math.Clamp(MathF.Round(settings.PosterizeLevels, MidpointRounding.AwayFromZero), 2, 256);
            c = new (Posterize(c.R, levels), Posterize(c.G, levels), Posterize(c.B, levels), c.A);
        }
        if (settings.Threshold >= 0)
        {
            float v = c.Luminance >= settings.Threshold ? 1f : 0f;
            c = new (v, v, v, c.A);
        }

        return c.WithAlpha(c.A * settings.Opacity);
    }

    /// <summary>
    /// Applies the selected effect configuration to every gradient stop.
    /// </summary>
    public static ColorGradient Apply(this ColorGradient gradient, ColorEffectSettings settings) =>
        gradient with { Stops = gradient.Normalize().Stops.Select(s => s with { Color = Apply(s.Color, settings) }).ToArray() };

    /// <summary>
    /// Blends a source color over a destination using the selected artistic blend mode.
    /// </summary>
    public static ColorRgba Blend(this ColorRgba source, ColorRgba destination, ColorBlendMode mode, float opacity = 1)
    {
        float sourceAlpha = source.A * ColorRgba.Clamp01(opacity);
        float destinationAlpha = destination.A;
        float outputAlpha = sourceAlpha + destinationAlpha * (1 - sourceAlpha);

        if (outputAlpha <= 0) return ColorRgba.Transparent;

        float blendRed = mode == ColorBlendMode.Normal ? source.R : mode.BlendChannel(source.R, destination.R);
        float blendGreen = mode == ColorBlendMode.Normal ? source.G : mode.BlendChannel(source.G, destination.G);
        float blendBlue = mode == ColorBlendMode.Normal ? source.B : mode.BlendChannel(source.B, destination.B);

        float destinationContribution = destinationAlpha * (1 - sourceAlpha);
        float sourceOnlyContribution = sourceAlpha * (1 - destinationAlpha);
        float overlapContribution = sourceAlpha * destinationAlpha;

        return new ColorRgba(
            (source.R * sourceOnlyContribution + blendRed * overlapContribution + destination.R * destinationContribution) / outputAlpha,
            (source.G * sourceOnlyContribution + blendGreen * overlapContribution + destination.G * destinationContribution) / outputAlpha,
            (source.B * sourceOnlyContribution + blendBlue * overlapContribution + destination.B * destinationContribution) / outputAlpha,
            outputAlpha);
    }

    /// <summary>
    /// Gets the effect settings associated with a named visual preset.
    /// </summary>
    public static ColorEffectSettings Preset(ColorPreset preset) => preset switch
    {
        ColorPreset.Warm => new() { Temperature = 0.35f, Saturation = 1.08f, Contrast = 1.04f },
        ColorPreset.Cool => new() { Temperature = -0.35f, Tint = 0.08f, Saturation = 1.05f },
        ColorPreset.Vintage => new() { SepiaAmount = 0.25f, Contrast = 0.88f, Saturation = 0.78f, Brightness = 0.025f },
        ColorPreset.Cinematic => new() { Contrast = 1.2f, Saturation = 0.86f, Temperature = -0.08f, Exposure = -0.12f },
        ColorPreset.Neon => new() { Saturation = 1.8f, Contrast = 1.25f, Vibrance = 0.25f },
        ColorPreset.Pastel => new() { Saturation = 0.55f, Brightness = 0.13f, Contrast = 0.9f },
        ColorPreset.Monochrome => new() { GrayscaleAmount = 1, Contrast = 1.12f },
        ColorPreset.Infrared => new() { RedFromRed = 0.2f, RedFromGreen = 1.4f, RedFromBlue = 0.8f, GreenFromRed = 0.8f, GreenFromGreen = 0.15f, GreenFromBlue = 0.05f, BlueFromRed = 1.2f, BlueFromGreen = 0.1f, BlueFromBlue = 0.05f },
        ColorPreset.Duotone => new() { GrayscaleAmount = 1, Colorize = new ColorRgba(0.18f, 0.12f, 0.42f), ColorizeAmount = 0.65f },
        ColorPreset.Invert => new() { InvertAmount = 1 },
        _ => new()
    };

    private static float Posterize(float channel, float levels) => MathF.Round(channel * (levels - 1), MidpointRounding.AwayFromZero) / (levels - 1);

    private static float BlendChannel(this ColorBlendMode mode, float sources, float destination) => mode switch
    {
        ColorBlendMode.Multiply => sources * destination,
        ColorBlendMode.Screen => 1 - (1 - sources) * (1 - destination),
        ColorBlendMode.Overlay => destination <= 0.5f ? 2 * sources * destination : 1 - 2 * (1 - sources) * (1 - destination),
        ColorBlendMode.SoftLight => sources <= 0.5f ? destination - (1 - 2 * sources) * destination * (1 - destination) : destination + (2 * sources - 1) * (MathF.Sqrt(destination) - destination),
        ColorBlendMode.HardLight => sources <= 0.5f ? 2 * sources * destination : 1 - 2 * (1 - sources) * (1 - destination),
        ColorBlendMode.Darken => MathF.Min(sources, destination),
        ColorBlendMode.Lighten => MathF.Max(sources, destination),
        ColorBlendMode.Add => MathF.Min(1, sources + destination),
        ColorBlendMode.Subtract => MathF.Max(0, destination - sources),
        ColorBlendMode.Difference => MathF.Abs(destination - sources),
        ColorBlendMode.Exclusion => sources + destination - 2 * sources * destination,
        ColorBlendMode.ColorBurn => sources <= 0 ? 0 : 1 - MathF.Min(1, (1 - destination) / sources),
        ColorBlendMode.ColorDodge => sources >= 1 ? 1 : MathF.Min(1, destination / (1 - sources)),
        _ => sources
    };
}
