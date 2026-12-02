using ColorCoreLib.Models;

namespace ColorCoreLib.Services;

/// <summary>
/// Generates constrained random colors, harmony palettes and multi-stop gradients.
/// </summary>
public static class RandomColorGenerator
{
    /// <summary>
    /// Generates a color using the default criteria.
    /// </summary>
    public static ColorRgba RandomColor(Random? random = null) => new ColorRandomCriteria().Generate(random);

    /// <summary>
    /// Generates a color that satisfies the supplied criteria.
    /// </summary>
    public static ColorRgba Generate(this ColorRandomCriteria? criteria, Random? random = null)
    {
        criteria ??= new();
        random ??= Random.Shared;

        criteria.Validate();

        for (int attempt = 0; attempt < 96; attempt++)
        {
            float hue = random.NextRange(criteria.MinHue, criteria.MaxHue);
            float saturation = random.NextRange(criteria.MinSaturation, criteria.MaxSaturation);
            float value = random.NextRange(criteria.MinValue, criteria.MaxValue);
            float alpha = random.NextRange(criteria.MinAlpha, criteria.MaxAlpha);
            ColorRgba candidate = ColorRgba.FromHsv(hue, saturation, value, alpha);

            if (criteria.AvoidedColors.All(c => c.Distance(candidate) >= criteria.MinimumDistanceFromAvoidedColors)) return candidate;
        }

        if (criteria.PreferredColors.Count > 0) 
            return criteria.PreferredColors.OrderByDescending(c => 
                criteria.AvoidedColors.Count == 0 ? 1f : criteria.AvoidedColors.Min(a => a.Distance(c))).First();

        return ColorRgba.FromHsv((criteria.MinHue + criteria.MaxHue) / 2,
            (criteria.MinSaturation + criteria.MaxSaturation) / 2,
            (criteria.MinValue + criteria.MaxValue) / 2,
            (criteria.MinAlpha + criteria.MaxAlpha) / 2);
    }

    /// <summary>
    /// Generates a gradient using the default criteria.
    /// </summary>
    public static ColorGradient RandomGradient(Random? random = null) => new GradientRandomCriteria().GenerateGradient(random);

    /// <summary>
    /// Generates a gradient with the requested geometry, stop count, interpolation and color constraints.
    /// </summary>
    public static ColorGradient GenerateGradient(this GradientRandomCriteria? criteria, Random? random = null)
    {
        criteria ??= new();
        random ??= Random.Shared;

        int count = Math.Clamp(criteria.StopCount, 2, 32);

        List<ColorRgba> colors = new (count);

        if (criteria.Harmonious)
        {
            ColorRgba baseColor = criteria.ColorCriteria.Generate(random);
            float baseHue = baseColor.ToHsl().Hue;
            float step = 360f / Math.Max(3, count + 1);

            for (int i = 0; i < count; i++)
            {
                (float Hue, float Saturation, float Lightness) hsl = baseColor.ToHsl();

                colors.Add(
                    ColorRgba.FromHsl(baseHue + i * step + random.NextRange(-12, 12),
                    Math.Clamp(hsl.Saturation + random.NextRange(-0.12f, 0.12f), 0, 1),
                    Math.Clamp(hsl.Lightness + random.NextRange(-0.15f, 0.15f), 0.12f, 0.96f)));
            }
        }
        else
        {
            for (var i = 0; i < count; i++) colors.Add(criteria.ColorCriteria.Generate(random));
        }

        return colors.CreateGradient(criteria.Type, random.NextRange(criteria.MinAngle, criteria.MaxAngle), criteria.Interpolation);
    }

    private static float NextRange(this Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);

    private static void Validate(this ColorRandomCriteria c)
    {
        if (c.MinHue > c.MaxHue || c.MinSaturation > c.MaxSaturation || c.MinValue > c.MaxValue || c.MinAlpha > c.MaxAlpha)
            throw new ArgumentException("Minimum random-color criteria cannot exceed maximum values.", nameof(c));
        if (c.MinSaturation < 0 || c.MaxSaturation > 1 || c.MinValue < 0 || c.MaxValue > 1 ||
            c.MinAlpha < 0 || c.MaxAlpha > 1 || c.MinimumDistanceFromAvoidedColors < 0)
                throw new ArgumentOutOfRangeException(nameof(c), "Saturation, value and alpha must be between 0 and 1.");
    }
}
