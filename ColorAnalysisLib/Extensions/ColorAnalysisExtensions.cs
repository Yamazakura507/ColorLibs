using ColorAnalysisLib.Exceptions;
using ColorAnalysisLib.Models;
using ColorCoreLib.Enums;
using ColorCoreLib.Models;
using ColorCoreLib.Services;
using SkiaSharp;
using System.Diagnostics;
using System.Numerics;

namespace ColorAnalysisLib.Extensions;

/// <summary>
/// Palette extraction, statistical analysis and result-formatting extensions used by ColorAnalyzer.
/// </summary>
public static class ColorAnalysisExtensions
{
    private const int AudioFftSize = 2048;
    private static readonly double[] AudioHannWindow = Enumerable.Range(0, AudioFftSize)
        .Select(index => 0.5d - 0.5d * Math.Cos(2d * Math.PI * index / (AudioFftSize - 1)))
        .ToArray();

    /// <summary>
    /// Calculates the arithmetic RGBA average of an analysis palette.
    /// </summary>
    public static ColorRgba GetAverageColor(this ColorAnalysisResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.Palette.Count == 0) return ColorRgba.Black;

        return new ColorRgba(
            result.Palette.Average(c => c.R), 
            result.Palette.Average(c => c.G),
            result.Palette.Average(c => c.B), 
            result.Palette.Average(c => c.A));
    }

    internal static List<(ColorRgba Color, int Count)> ExtractPalette(this SKBitmap bitmap, int clusters)
    {
        const int maxSamples = 12000;

        int step = Math.Max(1, (int)Math.Sqrt((double)bitmap.Width * bitmap.Height / maxSamples));
        List<(float R, float G, float B)> points = new (Math.Min(maxSamples, bitmap.Width * bitmap.Height));

        for (int y = 0; y < bitmap.Height; y += step)
        {
            for (int x = 0; x < bitmap.Width; x += step)
            {
                SKColor pixel = bitmap.GetPixel(x, y);

                if (pixel.Alpha < 32) continue;

                points.Add((pixel.Red / 255f, pixel.Green / 255f, pixel.Blue / 255f));
            }
        }

        if (points.Count == 0) return [ (new ColorRgba(0, 0, 0), 1) ];

        int k = Math.Min(clusters, points.Count);
        (float R, float G, float B)[] centers = new (float R, float G, float B)[k];

        for (int i = 0; i < k; i++) centers[i] = points[ (int)((long)i * points.Count / k) ];

        int[] labels = new int[points.Count];
        int[] counts = new int[k];
        (double R, double G, double B)[] sums = new (double R, double G, double B)[k];

        for (int iteration = 0; iteration < 16; iteration++)
        {
            Array.Clear(counts);
            Array.Clear(sums);

            for (int i = 0; i < points.Count; i++)
            {
                (float R, float G, float B) point = points[i];
                int best = 0;
                float bestDistance = float.MaxValue;

                for (int c = 0; c < k; c++)
                {
                    float dr = point.R - centers[c].R;
                    float dg = point.G - centers[c].G;
                    float db = point.B - centers[c].B;
                    float distance = dr * dr + dg * dg + db * db;

                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = c;
                    }
                }

                labels[i] = best; counts[best]++;
                sums[best].R += point.R; sums[best].G += point.G; sums[best].B += point.B;
            }
            for (int c = 0; c < k; c++)
            {
                if (counts[c] > 0) centers[c] = ((float)(sums[c].R / counts[c]), (float)(sums[c].G / counts[c]), (float)(sums[c].B / counts[c]));
            }
        }

        return Enumerable.Range(0, k)
            .Where(i => counts[i] > 0)
            .Select(i => (new ColorRgba(centers[i].R, centers[i].G, centers[i].B), counts[i]))
            .OrderByDescending(x => x.Item2)
            .ToList();
    }

    internal static List<ColorRgba> ReduceColors(this IEnumerable<ColorRgba> source, int desiredColors)
    {
        ColorRgba[] colors = source.ToArray();

        if (colors.Length <= desiredColors) return colors.Distinct().ToList();

        List<ColorRgba> selected = new () { colors[0] };

        while (selected.Count < Math.Clamp(desiredColors, 2, 32))
        {
            ColorRgba next = colors.OrderByDescending(c => selected.Min(s => ColorMath.Distance(c, s))).First();

            if (selected.Contains(next)) break;

            selected.Add(next);
        }

        return selected;
    }

    internal static ColorAnalysisResult CreateResult(
        this IReadOnlyList<ColorRgba> palette, 
        string source, 
        string method,
        TimeSpan elapsed, 
        IReadOnlyDictionary<string, double>? metrics = null)
    {
        IReadOnlyList<ColorRgba> colors = palette.Count > 0 ? palette : [ ColorRgba.Black, ColorRgba.White ];
        ColorRgba[] ordered = colors.OrderBy(c => c.Luminance).ToArray();
        ColorGradient gradient = ordered.CreateGradient(GradientType.Linear, 0, ColorInterpolation.Oklab);

        return new ColorAnalysisResult(colors, gradient, source, method, elapsed, metrics);
    }

    internal static ColorAnalysisResult AnalyzeBitmap(this byte[] bytes, int desiredColors, string source)
    {
        if (bytes.Length == 0 || bytes.Length > ColorAnalyzer.MaximumEncodedImageBytes)
            throw new InvalidDataException("Размер закодированного изображения выходит за допустимые пределы.");

        Stopwatch timer = Stopwatch.StartNew();

        using SKData data = SKData.CreateCopy(bytes);
        using SKCodec? codec = SKCodec.Create(data);

        if (codec is null) throw new InvalidDataException("SkiaSharp не смог распознать формат изображения.");

        SKImageInfo sourceInfo = codec.Info;

        if (sourceInfo.IsEmpty) throw new InvalidDataException("Изображение имеет некорректные размеры.");

        long sourcePixels = (long)sourceInfo.Width * sourceInfo.Height;

        if (sourcePixels <= 0) throw new InvalidDataException("Изображение имеет некорректные размеры.");

        SKImageInfo decodeInfo = sourceInfo;

        if (sourcePixels > ColorAnalyzer.MaximumDecodedImagePixels)
        {
            float scale = (float)Math.Sqrt(ColorAnalyzer.MaximumDecodedImagePixels / (double)sourcePixels);
            SKSizeI scaledSize = codec.GetScaledDimensions(scale);

            // Some codecs only support a discrete set of native scales. Try progressively
            // smaller sizes and fail closed if the codec cannot stay inside the pixel budget.
            for (int attempt = 0; (long)scaledSize.Width * scaledSize.Height > ColorAnalyzer.MaximumDecodedImagePixels && attempt < 8; attempt++)
            {
                scale *= 0.9f;
                scaledSize = codec.GetScaledDimensions(scale);
            }

            long scaledPixels = (long)scaledSize.Width * scaledSize.Height;

            if (scaledSize.Width <= 0 || scaledSize.Height <= 0 || scaledPixels > ColorAnalyzer.MaximumDecodedImagePixels || scaledPixels >= sourcePixels)
                throw new InvalidDataException("Кодек не поддерживает безопасное уменьшение изображения до допустимого размера.");

            decodeInfo = sourceInfo.WithSize(scaledSize);
        }

        using SKBitmap? bitmap = SKBitmap.Decode(codec, decodeInfo);

        if (bitmap is null || bitmap.IsEmpty) throw new InvalidDataException("SkiaSharp не смог декодировать изображение.");

        long decodedPixels = (long)bitmap.Width * bitmap.Height;

        if (decodedPixels > ColorAnalyzer.MaximumDecodedImagePixels)
            throw new InvalidDataException("Декодированное изображение превышает допустимый лимит пикселей.");

        List<(ColorRgba Color, int Count)> paletteWithCounts = bitmap.ExtractPalette(Math.Clamp(desiredColors, 2, 32));
        ColorRgba[] palette = paletteWithCounts.Select(c => c.Color).ToArray();

        timer.Stop();

        return palette.CreateResult(
                source,
                "SkiaSharp bounded decode + pixel sampling + k-means clustering", timer.Elapsed,
                new Dictionary<string, double>
                {
                    ["width"] = bitmap.Width,
                    ["height"] = bitmap.Height,
                    ["sourceWidth"] = sourceInfo.Width,
                    ["sourceHeight"] = sourceInfo.Height,
                    ["clusters"] = palette.Length
                });
    }

    internal static ColorAnalysisResult AnalyzeAudioSamples(this float[] samples, int sampleRate, int desiredColors, string source)
    {
        Stopwatch timer = Stopwatch.StartNew();

        if (samples.Length == 0) throw new InvalidDataException("Аудиофайл не содержит декодируемых сэмплов.");

        const int fftSize = AudioFftSize;

        double[] bands = new double[8];
        Complex[] fft = new Complex[fftSize];
        int frames = 0;
        double rms = 0, weightedHz = 0, totalEnergy = 0;
        (float Low, float High)[] limits = 
        [ 
            (20, 60), 
            (60, 120), 
            (120, 250), 
            (250, 500), 
            (500, 1000), 
            (1000, 3000), 
            (3000, 6000), 
            (6000, 11000) 
        ];
        
        for (int offset = 0; offset + fftSize <= samples.Length; offset += fftSize / 2)
        {
            double frameEnergy = 0;

            for (int i = 0; i < fftSize; i++)
            {
                float value = samples[offset + i];
                frameEnergy += value * value;
                fft[i] = new Complex(value * AudioHannWindow[i], 0);
            }

            rms += frameEnergy / fftSize;

            fft.Transform();

            for (int band = 0; band < limits.Length; band++)
            {
                int low = Math.Max(1, (int)(limits[band].Low * fftSize / sampleRate));
                int high = Math.Min(fftSize / 2, (int)(limits[band].High * fftSize / sampleRate));

                for (int bin = low; bin <= high; bin++)
                {
                    double power = fft[bin].Magnitude * fft[bin].Magnitude;
                    bands[band] += power;
                    weightedHz += bin * (double)sampleRate / fftSize * power;
                    totalEnergy += power;
                }
            }

            frames++;
        }

        double max = bands.Max();
        int count = Math.Clamp(desiredColors, 2, 32);
        ColorRgba[] palette = Enumerable.Range(0, count).Select(i =>
        {
            double band = bands[i % bands.Length];
            float strength = max <= 0 ? 0.4f : (float)Math.Sqrt(band / max);

            return ColorRgba.FromHsv(i * 360f / count + strength * 24, 0.48f + 0.5f * strength, 0.22f + 0.76f * strength);
        }).ToArray();

        timer.Stop();

        double centroid = totalEnergy <= 0 ? 0 : weightedHz / totalEnergy;

        return palette.CreateResult(
            source, 
            "FFmpeg PCM decode + 2048-point radix-2 FFT spectral bands", 
            timer.Elapsed,
            new Dictionary<string, double>
            {
                ["sampleRateHz"] = sampleRate,
                ["samples"] = samples.Length,
                ["analysisFrames"] = frames,
                ["rms"] = Math.Sqrt(rms / Math.Max(1, frames)),
                ["spectralCentroidHz"] = centroid
            });
    }

    internal static void TryDeleteDirectory(this string path)
    {
        try 
        { 
            if (Directory.Exists(path)) Directory.Delete(path, true); 
        } catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
    }

    internal static void TryDeleteFile(this string path)
    {
        try 
        {
            if (File.Exists(path)) File.Delete(path); 
        } catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
    }

    internal static void EnsureInput(this string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) throw new FileNotFoundException("Медиафайл не найден.", path);
    }

    internal static async ValueTask RunAsync(this string executable, IEnumerable<string> arguments, CancellationToken token)
    {
        using Process process = new Process();

        process.StartInfo = new ProcessStartInfo
        {
            FileName = executable,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };

        foreach (string argument in arguments) process.StartInfo.ArgumentList.Add(argument);

        try
        {
            if (!process.Start()) throw new MediaDecoderException("Не удалось запустить FFmpeg.");

            Task<string> errorTask = process.StandardError.ReadToEndAsync(token);
            Task<string> outputTask = process.StandardOutput.ReadToEndAsync(token);

            await process.WaitForExitAsync(token);

            string error = await errorTask;
            _ = await outputTask;

            if (process.ExitCode != 0) throw new MediaDecoderException($"FFmpeg завершился с кодом {process.ExitCode}: {error.Trim()}");
        }
        catch (OperationCanceledException)
        {
            try 
            { 
                if (!process.HasExited) process.Kill(entireProcessTree: true); 
            } catch (Exception exception) when (exception is InvalidOperationException or NotSupportedException or System.ComponentModel.Win32Exception) { }

            throw;
        }
    }

    /// <summary>
    /// Creates a statistical palette from byte-channel means, a histogram and Shannon entropy.
    /// </summary>
    public static ColorAnalysisResult AnalyzeArbitraryBytes(this byte[] data, int desiredColors = 6, string source = "arbitrary bytes")
    {
        ArgumentNullException.ThrowIfNull(data);

        if (data.Length == 0) throw new ArgumentException("Массив байтов пуст.", nameof(data));

        long[] sums = new long[3]; 
        long[] counts = new long[3]; 
        int[] histogram = new int[256];

        for (int i = 0; i < data.Length; i++)
        {
            int channel = i % 3;
            sums[channel] += data[i]; counts[channel]++;
            histogram[data[i]]++;
        }

        byte[] mean = Enumerable.Range(0, 3).Select(i => (byte)(sums[i] / Math.Max(1, counts[i]))).ToArray();
        double entropy = 0d;

        foreach (int count in histogram.Where(v => v > 0))
        {
            double p = (double)count / data.Length;

            entropy -= p * Math.Log2(p);
        }

        float hueShift = (float)(entropy / 8d * 120d);
        ColorRgba baseColor = ColorRgba.FromBytes(mean[0], mean[1], mean[2]);
        (float Hue, float Saturation, float Lightness) hsl = baseColor.ToHsl();
        ColorRgba[] palette = Enumerable.Range(0, Math.Clamp(desiredColors, 2, 32))
            .Select(i => 
                ColorRgba.FromHsl(hsl.Hue + hueShift + i * (360f / Math.Clamp(desiredColors, 2, 32)),
                (float)Math.Clamp(hsl.Saturation * (0.35f + entropy / 12d), 0.1d, 1d),
                Math.Clamp(hsl.Lightness * (0.65f + i * 0.35f / Math.Clamp(desiredColors, 2, 32)), 0.08f, 0.95f)))
            .ToArray();

        return palette.CreateResult(
            source, 
            "Byte histogram, channel means and Shannon entropy (statistical mapping)",
            TimeSpan.Zero, 
            new Dictionary<string, double> 
            { 
                ["bytes"] = data.Length, 
                ["shannonEntropyBits"] = entropy 
            });
    }
}
