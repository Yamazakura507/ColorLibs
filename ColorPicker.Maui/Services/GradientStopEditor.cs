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

    public IReadOnlyList<CoreGradientStop> Stops => stops;
    public int Count => stops.Count;
    public int SelectedIndex { get; private set; }

    public ColorRgba SelectedColor => stops.Count == 0 ? ColorRgba.Black : stops[Math.Clamp(SelectedIndex, 0, stops.Count - 1)].Color;

    public IReadOnlyList<CoreGradientStop> Snapshot() => stops.ToArray();

    public void Replace(IReadOnlyList<CoreGradientStop> source, int maximum)
    {
        ArgumentNullException.ThrowIfNull(source);

        stops.Clear();
        stops.AddRange(FitStops(source, maximum));

        SelectedIndex = Math.Clamp(SelectedIndex, 0, Math.Max(0, stops.Count - 1));
    }

    public bool FitMaximum(int maximum)
    {
        if (stops.Count <= maximum) return false;

        IReadOnlyList<CoreGradientStop> limited = FitStops(stops, maximum);

        stops.Clear();
        stops.AddRange(limited);

        SelectedIndex = Math.Clamp(SelectedIndex, 0, stops.Count - 1);

        return true;
    }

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

    public bool Select(int index)
    {
        if (index < 0 || index >= stops.Count) return false;

        SelectedIndex = index;

        return true;
    }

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

    public bool RemoveAt(int index)
    {
        if (stops.Count <= 2 || index < 0 || index >= stops.Count) return false;

        stops.RemoveAt(index);

        SelectedIndex = Math.Clamp(index, 0, stops.Count - 1);

        return true;
    }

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
