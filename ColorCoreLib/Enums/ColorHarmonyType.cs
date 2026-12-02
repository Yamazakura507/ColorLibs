namespace ColorCoreLib.Enums;

/// <summary>
/// Standard designer color-harmony families.
/// </summary>
public enum ColorHarmonyType
{
    /// <summary>
    /// A hue and its opposite.
    /// </summary>
    Complementary,
    /// <summary>
    /// Neighboring hues around the base color.
    /// </summary>
    Analogous,
    /// <summary>
    /// Three evenly spaced hues.
    /// </summary>
    Triadic,
    /// <summary>
    /// A base hue and two hues adjacent to its opposite.
    /// </summary>
    SplitComplementary,
    /// <summary>
    /// Four hues forming a color rectangle.
    /// </summary>
    Tetradic,
    /// <summary>
    /// One hue with varied lightness.
    /// </summary>
    Monochromatic
}
