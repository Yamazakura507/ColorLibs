namespace ColorCoreLib.Models;

/// <summary>
/// Immutable settings for the color-effect pipeline. Most effect amounts use 0 for disabled
/// and 1 for full strength; Contrast and Gamma use 1 as their neutral value.
/// </summary>
public sealed record ColorEffectSettings
{
    /// <summary>
    /// Brightness offset in normalized RGB units.
    /// </summary>
    public float Brightness { get; init; }
    /// <summary>
    /// Contrast multiplier; 1 is neutral.
    /// </summary>
    public float Contrast { get; init; } = 1f;
    /// <summary>
    /// HSL saturation multiplier; 1 is neutral.
    /// </summary>
    public float Saturation { get; init; } = 1f;
    /// <summary>
    /// Additional saturation applied preferentially to less saturated colors.
    /// </summary>
    public float Vibrance { get; init; }
    /// <summary>
    /// Hue rotation in degrees.
    /// </summary>
    public float HueRotationDegrees { get; init; }
    /// <summary>
    /// Gamma correction exponent; 1 is neutral.
    /// </summary>
    public float Gamma { get; init; } = 1f;
    /// <summary>
    /// Exposure adjustment in photographic stops.
    /// </summary>
    public float Exposure { get; init; }
    /// <summary>
    /// Warm/cool color temperature adjustment.
    /// </summary>
    public float Temperature { get; init; }
    /// <summary>
    /// Green/magenta tint adjustment.
    /// </summary>
    public float Tint { get; init; }
    /// <summary>
    /// Opacity multiplier; 1 is fully opaque relative to the source alpha.
    /// </summary>
    public float Opacity { get; init; } = 1f;
    /// <summary>
    /// Strength of the sepia transformation.
    /// </summary>
    public float SepiaAmount { get; init; }
    /// <summary>
    /// Strength of grayscale conversion.
    /// </summary>
    public float GrayscaleAmount { get; init; }
    /// <summary>
    /// Strength of RGB inversion.
    /// </summary>
    public float InvertAmount { get; init; }
    /// <summary>
    /// Posterization level count; values below 2 disable the effect.
    /// </summary>
    public float PosterizeLevels { get; init; }
    /// <summary>
    /// Linear-luminance threshold; negative values disable thresholding.
    /// </summary>
    public float Threshold { get; init; } = -1f;
    /// <summary>
    /// Optional target color used by the colorize effect.
    /// </summary>
    public ColorRgba? Colorize { get; init; }
    /// <summary>
    /// Strength of the colorize effect.
    /// </summary>
    public float ColorizeAmount { get; init; }
    /// <summary>
    /// Red output channel's input red coefficient.
    /// </summary>
    public float RedFromRed { get; init; } = 1f;
    /// <summary>
    /// Red output channel's input green coefficient.
    /// </summary>
    public float RedFromGreen { get; init; }
    /// <summary>
    /// Red output channel's input blue coefficient.
    /// </summary>
    public float RedFromBlue { get; init; }
    /// <summary>
    /// Green output channel's input red coefficient.
    /// </summary>
    public float GreenFromRed { get; init; }
    /// <summary>
    /// Green output channel's input green coefficient.
    /// </summary>
    public float GreenFromGreen { get; init; } = 1f;
    /// <summary>
    /// Green output channel's input blue coefficient.
    /// </summary>
    public float GreenFromBlue { get; init; }
    /// <summary>
    /// Blue output channel's input red coefficient.
    /// </summary>
    public float BlueFromRed { get; init; }
    /// <summary>
    /// Blue output channel's input green coefficient.
    /// </summary>
    public float BlueFromGreen { get; init; }
    /// <summary>
    /// Blue output channel's input blue coefficient.
    /// </summary>
    public float BlueFromBlue { get; init; } = 1f;
}
