using ColorCoreLib.Enums;
using ColorCoreLib.Models;
using ColorPicker.Maui.Models;
using CoreGradientStop = ColorCoreLib.Models.GradientStop;

namespace ColorPicker.Maui.Services;

/// <summary>
/// Owns user-saved gradients and their collection policies, independently of MAUI views.
/// Built-in designer presets are intentionally not stored here.
/// </summary>
internal sealed class SavedGradientCollection
{
    private readonly List<SavedGradientEntry> entries = [];

    /// <summary>
    /// Gets the number of saved gradient entries.
    /// </summary>
    public int Count => entries.Count;

    /// <summary>
    /// Gets the saved gradient entries with their associated metadata.
    /// </summary>
    public IReadOnlyList<SavedGradientEntry> Entries => entries;

    /// <summary>
    /// Gets the saved gradients without their entry metadata.
    /// </summary>
    public IReadOnlyList<ColorGradient> Gradients => entries.Select(entry => entry.Gradient).ToArray();

    /// <summary>
    /// Applies a FIFO capacity, evicting the oldest entries when it decreases.
    /// </summary>
    public void SetCapacity(int capacity)
    {
        capacity = Math.Clamp(capacity, 0, 256);

        while (entries.Count > capacity) entries.RemoveAt(0);
    }

    /// <summary>
    /// Fits every saved gradient to a new stop limit without changing its metadata.
    /// </summary>
    public void FitStopCount(int maximumStops, Func<IReadOnlyList<CoreGradientStop>, int, IReadOnlyList<CoreGradientStop>> fitStops)
    {
        ArgumentNullException.ThrowIfNull(fitStops);

        maximumStops = Math.Clamp(maximumStops, 2, 32);

        for (int index = 0; index < entries.Count; index++)
        {
            SavedGradientEntry entry = entries[index];
            IReadOnlyList<CoreGradientStop> fittedStops = fitStops(entry.Gradient.Stops, maximumStops);
            entries[index] = entry with { Gradient = entry.Gradient with { Stops = fittedStops } };
        }
    }

    /// <summary>
    /// Saves an immutable snapshot, moves an equivalent existing gradient to newest,
    /// and evicts the oldest entries when capacity is reached.
    /// </summary>
    public bool Save(ColorGradient gradient, int capacity)
    {
        ArgumentNullException.ThrowIfNull(gradient);

        capacity = Math.Clamp(capacity, 0, 256);

        if (capacity == 0) return false;

        ColorGradient snapshot = gradient with { Stops = gradient.Stops.ToArray() };
        int existing = entries.FindIndex(entry => AreEquivalent(entry.Gradient, snapshot));

        if (existing >= 0) entries.RemoveAt(existing);

        while (entries.Count >= capacity) entries.RemoveAt(0);

        entries.Add(new SavedGradientEntry("Мой градиент", snapshot));

        return true;
    }

    /// <summary>
    /// Replaces the collection from imported gradients, retaining only the newest
    /// entries fitting capacity and normalizing/fitting all incoming models.
    /// </summary>
    public void Replace(
        IEnumerable<ColorGradient> gradients,
        int capacity,
        int maximumStops,
        Func<IReadOnlyList<CoreGradientStop>, int, IReadOnlyList<CoreGradientStop>> fitStops,
        Func<GradientType, string> getTypeName)
    {
        ArgumentNullException.ThrowIfNull(gradients);
        ArgumentNullException.ThrowIfNull(fitStops);
        ArgumentNullException.ThrowIfNull(getTypeName);

        capacity = Math.Clamp(capacity, 0, 256);
        maximumStops = Math.Clamp(maximumStops, 2, 32);

        entries.Clear();

        foreach (ColorGradient gradient in gradients)
        {
            ArgumentNullException.ThrowIfNull(gradient);

            if (capacity == 0) break;
            if (entries.Count >= capacity) entries.RemoveAt(0);

            ColorGradient normalized = gradient.Normalize();
            ColorGradient fitted = normalized with
            {
                Stops = fitStops(normalized.Stops, maximumStops)
            };

            entries.Add(new SavedGradientEntry($"{getTypeName(fitted.Type)} · {fitted.Stops.Count} цветов", fitted));
        }
    }

    private static bool AreEquivalent(ColorGradient left, ColorGradient right) =>
        left.Type == right.Type &&
        left.Interpolation == right.Interpolation &&
        left.AngleDegrees == right.AngleDegrees &&
        left.CenterX == right.CenterX &&
        left.CenterY == right.CenterY &&
        left.Radius == right.Radius &&
        left.Repeat == right.Repeat &&
        left.Reflect == right.Reflect &&
        left.Stops.SequenceEqual(right.Stops);
}
