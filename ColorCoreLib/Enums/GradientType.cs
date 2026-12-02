namespace ColorCoreLib.Enums;

/// <summary>
/// Geometry used to map two-dimensional coordinates to a one-dimensional gradient position.
/// </summary>
public enum GradientType
{
    /// <summary>
    /// Projection along a configured direction.
    /// </summary>
    Linear,
    /// <summary>
    /// Distance from a configured center.
    /// </summary>
    Radial,
    /// <summary>
    /// Angle around a configured center.
    /// </summary>
    Conic,
    /// <summary>
    /// Manhattan/diamond distance from a center.
    /// </summary>
    Diamond,
    /// <summary>
    /// Mirrored linear projection.
    /// </summary>
    Reflected,
    /// <summary>
    /// Angular projection combined with radial distance.
    /// </summary>
    Spiral
}
