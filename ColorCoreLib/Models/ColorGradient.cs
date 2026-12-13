using ColorCoreLib.Enums;
using ColorCoreLib.Services;

namespace ColorCoreLib.Models;

/// <summary>
/// Immutable multi-stop gradient model with one- and two-dimensional sampling support.
/// Normalize imported gradients before repeated sampling when their stops are not already sorted.
/// </summary>
public sealed record ColorGradient
{
    /// <summary>
    /// Ordered gradient stops. A valid gradient has at least two stops covering offsets 0–1.
    /// </summary>
    public IReadOnlyList<GradientStop> Stops { get; init; } = [new(0, ColorRgba.Black), new(1, ColorRgba.White)];

    /// <summary>
    /// Geometry used to map a point to a gradient position.
    /// </summary>
    public GradientType Type { get; init; } = GradientType.Linear;

    /// <summary>
    /// Color space used between adjacent stops.
    /// </summary>
    public ColorInterpolation Interpolation { get; init; } = ColorInterpolation.Srgb;

    /// <summary>
    /// Direction in degrees for gradient types that use an angle.
    /// </summary>
    public float AngleDegrees { get; init; }

    /// <summary>
    /// Normalized horizontal gradient center.
    /// </summary>
    public float CenterX { get; init; } = 0.5f;

    /// <summary>
    /// Normalized vertical gradient center.
    /// </summary>
    public float CenterY { get; init; } = 0.5f;

    /// <summary>
    /// Positive geometry radius in normalized surface units.
    /// </summary>
    public float Radius { get; init; } = 0.5f;

    /// <summary>
    /// Whether samples wrap around after reaching either end.
    /// </summary>
    public bool Repeat { get; init; }

    /// <summary>
    /// Whether samples reflect back across the endpoints.
    /// </summary>
    public bool Reflect { get; init; }

    /// <summary>
    /// Sorts stops, clamps offsets and center coordinates, supplies endpoint stops,
    /// and ensures at least two entries. Empty input becomes black-to-white. A single
    /// input stop retains its offset and color; missing endpoints extend that color.
    /// </summary>
    public ColorGradient Normalize()
    {
        List<GradientStop> stops = (Stops ?? Array.Empty<GradientStop>())
            .OrderBy(s => s.Offset)
            .Select(s => new GradientStop(ColorRgba.Clamp01(s.Offset), s.Color))
            .ToList();

        if (stops.Count == 0) stops = [new(0, ColorRgba.Black), new(1, ColorRgba.White)];
        if (stops.Count == 1) stops.Add(new(1, stops[0].Color));
        if (stops[0].Offset > 0) stops.Insert(0, new(0, stops[0].Color));
        if (stops[^1].Offset < 1) stops.Add(new(1, stops[^1].Color));

        return this with
        {
            Stops = stops,
            CenterX = ColorRgba.Clamp01(CenterX),
            CenterY = ColorRgba.Clamp01(CenterY),
            Radius = MathF.Max(0.0001f, float.IsFinite(Radius) ? Radius : 0.5f)
        };
    }

    /// <summary>
    /// Samples the gradient at a one-dimensional position.
    /// </summary>
    /// <param name="position">Gradient position. Repeat and Reflect rules are applied before interpolation.</param>
    public ColorRgba Sample(float position)
    {
        float t = position;

        if (Repeat) t = ((t % 1) + 1) % 1;
        else if (Reflect)
        {
            t = MathF.Abs(t % 2);

            if (t > 1) t = 2 - t;
        }
        else t = ColorRgba.Clamp01(t);

        IReadOnlyList<GradientStop> stops = Stops;

        if (stops.Count == 0) return ColorRgba.Transparent;
        if (stops.Count == 1 || t <= stops[0].Offset) return stops[0].Color;

        for (int i = 1; i < stops.Count; i++)
        {
            if (t <= stops[i].Offset)
            {
                GradientStop previous = stops[i - 1];
                GradientStop next = stops[i];

                float range = next.Offset - previous.Offset;

                return ColorMath.Interpolate(
                    previous.Color,
                    next.Color,
                    range <= 0 ? 0 : (t - previous.Offset) / range,
                    Interpolation);
            }
        }

        return stops[^1].Color;
    }

    /// <summary>
    /// Samples a gradient at a normalized two-dimensional coordinate.
    /// </summary>
    /// <param name="x">Horizontal coordinate, normally 0–1.</param>
    /// <param name="y">Vertical coordinate, normally 0–1.</param>
    public ColorRgba SampleAt(float x, float y)
    {
        float dx = x - CenterX;
        float dy = y - CenterY;
        float angle = AngleDegrees * MathF.PI / 180f;
        float value = Type switch
        {
            GradientType.Radial => MathF.Sqrt(dx * dx + dy * dy) / Radius,
            GradientType.Conic or GradientType.Spiral => (((MathF.Atan2(dy, dx) - angle) % MathF.Tau) + MathF.Tau) % MathF.Tau / MathF.Tau,
            GradientType.Diamond => (MathF.Abs(dx) + MathF.Abs(dy)) / Radius,
            GradientType.Reflected => MathF.Abs((x - 0.5f) * MathF.Cos(angle) + (y - 0.5f) * MathF.Sin(angle)) * 2,
            _ => ((x - 0.5f) * MathF.Cos(angle) + (y - 0.5f) * MathF.Sin(angle) + 0.5f)
        };

        if (Type == GradientType.Spiral) value += MathF.Sqrt(dx * dx + dy * dy) / Radius * 0.25f;

        return Sample(value);
    }
}
