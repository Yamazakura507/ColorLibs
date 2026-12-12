using System.Numerics;
using ColorAnalysisLib.Extensions;
using ColorAnalysisLib.Models;

namespace ColorAnalysisLib.Services;

/// <summary>
/// Builds a compact, time-aligned spectrum track using the FFT implementation already used by ColorAnalyzer.
/// </summary>
public static class AudioSpectrumAnalyzer
{
    /// <summary>
    /// Analyzes the supplied audio samples and produces a spectrum track for visualization.
    /// </summary>
    public static AudioSpectrumTrack Analyze(
        ReadOnlySpan<float> samples,
        int sampleRate = 11025,
        int bandCount = 32,
        int fftSize = 1024,
        int hopSize = 512)
    {
        if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate));
        if (bandCount is < 4 or > 64) throw new ArgumentOutOfRangeException(nameof(bandCount));
        if (fftSize < 256 || (fftSize & (fftSize - 1)) != 0) throw new ArgumentOutOfRangeException(nameof(fftSize));
        if (hopSize <= 0 || hopSize > fftSize) throw new ArgumentOutOfRangeException(nameof(hopSize));
        if (samples.Length < fftSize) throw new InvalidDataException("Audio is shorter than one FFT window.");

        double[] window = Enumerable.Range(0, fftSize)
            .Select(i => 0.5d - 0.5d * Math.Cos(2d * Math.PI * i / (fftSize - 1)))
            .ToArray();
        int frameCount = 1 + (samples.Length - fftSize) / hopSize;
        float[] output = new float[checked(frameCount * bandCount)];
        Complex[] fft = new Complex[fftSize];
        double[] energy = new double[bandCount];
        double globalMax = 0;
        double minFrequency = 35d;
        double maxFrequency = Math.Max(minFrequency + 1, sampleRate / 2d);

        for (int frame = 0, offset = 0; frame < frameCount; frame++, offset += hopSize)
        {
            Array.Clear(energy);

            for (int i = 0; i < fftSize; i++) fft[i] = new Complex(samples[offset + i] * window[i], 0);

            fft.Transform();

            for (int bin = 1; bin < fftSize / 2; bin++)
            {
                double frequency = (double)bin * sampleRate / fftSize;

                if (frequency < minFrequency) continue;

                int band = Math.Clamp((int)(Math.Log(frequency / minFrequency) /
                    Math.Log(maxFrequency / minFrequency) * bandCount), 0, bandCount - 1);
                double magnitude = fft[bin].Magnitude / fftSize;
                energy[band] += magnitude * magnitude;
            }

            for (int band = 0; band < bandCount; band++)
            {
                double value = Math.Sqrt(energy[band]);
                output[frame * bandCount + band] = (float)value;
                globalMax = Math.Max(globalMax, value);
            }
        }

        if (globalMax > 0)
        {
            for (int i = 0; i < output.Length; i++) output[i] = (float)Math.Sqrt(Math.Clamp(output[i] / globalMax, 0d, 1d));
        }

        return new AudioSpectrumTrack(sampleRate, hopSize, bandCount, output);
    }
}
