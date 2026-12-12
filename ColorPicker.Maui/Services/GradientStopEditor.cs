using ColorCoreLib.Models;
using CoreGradientStop = ColorCoreLib.Models.GradientStop;

namespace ColorPicker.Maui.Services;

/// <summary>
/// Owns ordered gradient stops and selection state independently of MAUI controls.
/// The editor performs deterministic model changes; the view remains responsible
/// for pointer handling, preview scheduling and publishing UI events.
/// </summary>
internal sealed class GradientStopEditor
{
    private readonly List<CoreGradientStop> stops = [];

    /// <summary>
    /// Gets the gradient stops in their current sorted order.
    /// </summary>
    public IReadOnlyList<CoreGradientStop> Stops => stops;
    /// <summary>
    /// Gets the number of gradient stops currently managed by the editor.
    /// </summary>
    public int Count => stops.Count;
    /// <summary>
    /// Gets the index of the currently selected gradient stop.
    /// </summary>
    public int SelectedIndex { get; private set; }

    /// <summary>
    /// Gets the selected stop color, or black when the editor has no stops.
    /// </summary>
    public ColorRgba SelectedColor => stops.Count == 0 ? ColorRgba.Black : stops[Math.Clamp(SelectedIndex, 0, stops.Count - 1)].Color;

    /// <summary>
    /// Returns a copy of the current gradient stops.
    /// </summary>
    public IReadOnlyList<CoreGradientStop> Snapshot() => stops.ToArray();

    /// <summary>
    /// Replaces the current stops with a validated list constrained to the specified maximum count.
    /// </summary>
    public void Replace(IReadOnlyList<CoreGradientStop> source, int maximum)
    {
        ArgumentNullException.ThrowIfNull(source);

        stops.Clear();
        stops.AddRange(FitStops(source, maximum));

        SelectedIndex = Math.Clamp(SelectedIndex, 0, Math.Max(0, stops.Count - 1));
    }

    /// <summary>
    /// Reduces the current stop list to the specified maximum count when necessary.
    /// </summary>
    public bool FitMaximum(int maximum)
    {
        if (stops.Count <= maximum) return false;

        IReadOnlyList<CoreGradientStop> limited = FitStops(stops, maximum);

        stops.Clear();
        stops.AddRange(limited);

        SelectedIndex = Math.Clamp(SelectedIndex, 0, stops.Count - 1);

        return true;
    }

    /// <summary>
    /// Finds the index of the gradient stop closest to the supplied normalized offset.
    /// </summary>
    public int FindNearest(float offset)
    {
        int nearestIndex = -1;
        float nearestDistance = float.MaxValue;

        for (int index = 0; index < stops.Count; index++)
        {
            float distance = MathF.Abs(stops[index].Offset - offset);

            if (distance >= nearestDistance) continue;

            nearestDistance = distance;
            nearestIndex = index;
        }

        return nearestIndex;
    }

    /// <summary>
    /// Selects the stop at the specified index when that index is valid.
    /// </summary>
    public bool Select(int index)
    {
        if (index < 0 || index >= stops.Count) return false;

        SelectedIndex = index;

        return true;
    }

    /// <summary>
    /// Updates the selected stop color after clamping its channel values.
    /// </summary>
    public bool SetSelectedColor(ColorRgba color)
    {
        if (stops.Count == 0) return false;

        int index = Math.Clamp(SelectedIndex, 0, stops.Count - 1);
        CoreGradientStop current = stops[index];
        CoreGradientStop updated = current with { Color = color.Clamp() };

        if (current == updated) return false;

        stops[index] = updated;

        return true;
    }

    /// <summary>
    /// Adds a stop at the specified normalized offset using the color sampled from the gradient.
    /// </summary>
    public bool AddAt(float offset, ColorGradient gradient, int maximum)
    {
        ArgumentNullException.ThrowIfNull(gradient);

        if (maximum < 2 || stops.Count >= maximum) return false;

        offset = Math.Clamp(offset, 0.001f, 0.999f);
        CoreGradientStop added = new(offset, gradient.Sample(offset));

        stops.Add(added);
        stops.Sort(static (left, right) => left.Offset.CompareTo(right.Offset));

        SelectedIndex = stops.IndexOf(added);

        return true;
    }

    /// <summary>
    /// Adds a new stop midway between the selected stop and its adjacent stop.
    /// </summary>
    public bool AddBetweenSelected(ColorGradient gradient, int maximum)
    {
        ArgumentNullException.ThrowIfNull(gradient);

        if (maximum < 2 || stops.Count >= maximum || stops.Count < 2) return false;

        int selected = Math.Clamp(SelectedIndex, 0, stops.Count - 1);
        float offset = selected < stops.Count - 1
            ? (stops[selected].Offset + stops[selected + 1].Offset) * 0.5f
            : (stops[selected - 1].Offset + stops[selected].Offset) * 0.5f;

        return AddAt(offset, gradient, maximum);
    }

    /// <summary>
    /// Removes the stop at the specified index when at least two stops would remain.
    /// </summary>
    public bool RemoveAt(int index)
    {
        if (stops.Count <= 2 || index < 0 || index >= stops.Count) return false;

        stops.RemoveAt(index);

        SelectedIndex = Math.Clamp(index, 0, stops.Count - 1);

        return true;
    }

    /// <summary>
    /// Moves the selected stop to a new normalized offset while preserving sorted order.
    /// </summary>
    public bool MoveSelected(float offset)
    {
        if (stops.Count < 2) return false;

        offset = Math.Clamp(offset, 0.001f, 0.999f);
        int selected = Math.Clamp(SelectedIndex, 0, stops.Count - 1);
        CoreGradientStop moved = stops[selected] with { Offset = offset };

        if (moved == stops[selected]) return false;

        stops.RemoveAt(selected);
        stops.Add(moved);
        stops.Sort(static (left, right) => left.Offset.CompareTo(right.Offset));

        SelectedIndex = stops.IndexOf(moved);

        return true;
    }

    /// <summary>
    /// Returns a representative subset of the source stops that does not exceed the requested maximum count.
    /// </summary>
    public static IReadOnlyList<CoreGradientStop> FitStops(IReadOnlyList<CoreGradientStop> source, int maximum)
    {
        ArgumentNullException.ThrowIfNull(source);

        maximum = Math.Max(2, maximum);

        if (source.Count <= maximum) return source.ToArray();

        List<CoreGradientStop> result = new(maximum);

        for (int index = 0; index < maximum; index++)
        {
            int sourceIndex = (int)Math.Round(index * (source.Count - 1d) / (maximum - 1d));

            result.Add(source[sourceIndex]);
        }

        return result;
    }
}
