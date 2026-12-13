namespace ColorAnalysisLib.Models;

/// <summary>
/// Compact pre-analyzed audio spectrum indexed by playback time.
/// </summary>
public sealed class AudioSpectrumTrack
{
    private readonly float[] values;

    internal AudioSpectrumTrack(int sampleRate, int hopSize, int bandCount, float[] values)
    {
        SampleRate = sampleRate;
        HopSize = hopSize;
        BandCount = bandCount;
        this.values = values;
    }

    /// <summary>
    /// Gets the sample rate.
    /// </summary>
    public int SampleRate { get; }
    /// <summary>
    /// Gets the hop size.
    /// </summary>
    public int HopSize { get; }
    /// <summary>
    /// Gets the band count.
    /// </summary>
    public int BandCount { get; }
    /// <summary>
    /// Gets the number of analyzed spectrum frames.
    /// </summary>
    public int FrameCount => values.Length / BandCount;
    /// <summary>
    /// Gets the total playback duration represented by the analyzed spectrum.
    /// </summary>
    public TimeSpan Duration => TimeSpan.FromSeconds((double)FrameCount * HopSize / SampleRate);

    /// <summary>
    /// Copies an interpolated spectrum for the requested playback position into a caller-owned buffer.
    /// </summary>
    public void CopySpectrum(TimeSpan position, Span<float> destination)
    {
        if (destination.Length < BandCount) throw new ArgumentException("Destination must contain at least BandCount values.", nameof(destination));
        if (FrameCount == 0)
        {
            destination[..BandCount].Clear();

            return;
        }

        double frame = Math.Clamp(position.TotalSeconds * SampleRate / HopSize, 0d, FrameCount - 1d);
        int first = (int)frame;
        int second = Math.Min(first + 1, FrameCount - 1);
        float amount = (float)(frame - first);
        int offsetA = first * BandCount;
        int offsetB = second * BandCount;

        for (int band = 0; band < BandCount; band++)
        {
            destination[band] = values[offsetA + band] + (values[offsetB + band] - values[offsetA + band]) * amount;
        }
    }
}
