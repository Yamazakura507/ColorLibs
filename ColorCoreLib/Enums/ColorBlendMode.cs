namespace ColorCoreLib.Enums;

/// <summary>
/// Porter-Duff-inspired and artistic RGB blend modes for compositing colors.
/// </summary>
public enum ColorBlendMode
{
    /// <summary>
    /// Use the top color unchanged.
    /// </summary>
    Normal,
    /// <summary>
    /// Multiply the channels.
    /// </summary>
    Multiply,
    /// <summary>
    /// Invert, multiply and invert again.
    /// </summary>
    Screen,
    /// <summary>
    /// Piecewise multiply/screen based on the base color.
    /// </summary>
    Overlay,
    /// <summary>
    /// Soft contrast blend.
    /// </summary>
    SoftLight,
    /// <summary>
    /// Hard contrast blend.
    /// </summary>
    HardLight,
    /// <summary>
    /// Choose the darker channel.
    /// </summary>
    Darken,
    /// <summary>
    /// Choose the lighter channel.
    /// </summary>
    Lighten,
    /// <summary>
    /// Add channels.
    /// </summary>
    Add,
    /// <summary>
    /// Subtract the top color from the base color.
    /// </summary>
    Subtract,
    /// <summary>
    /// Absolute channel difference.
    /// </summary>
    Difference,
    /// <summary>
    /// Exclusion blend with reduced contrast.
    /// </summary>
    Exclusion,
    /// <summary>
    /// Color burn blend.
    /// </summary>
    ColorBurn,
    /// <summary>
    /// Color dodge blend.
    /// </summary>
    ColorDodge
}
