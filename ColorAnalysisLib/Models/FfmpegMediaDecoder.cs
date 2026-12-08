using System.Runtime.InteropServices;
using ColorAnalysisLib.Exceptions;
using ColorAnalysisLib.Extensions;

namespace ColorAnalysisLib.Models;

/// <summary>
/// Decodes media through an installed FFmpeg executable.
/// </summary>
public sealed class FfmpegMediaDecoder
{
    private const int MaximumAudioDurationSeconds = 20 * 60;

    /// <summary>
    /// Gets or sets an explicit FFmpeg executable path, taking precedence over PATH.
    /// </summary>
    public string? ExecutablePath { get; set; }

    /// <summary>
    /// Gets whether an FFmpeg executable can currently be resolved.
    /// </summary>
    public bool IsAvailable => ResolveExecutable() is not null;

    /// <summary>
    /// Finds FFmpeg from the explicit path, FFMPEG_PATH or the system PATH.
    /// </summary>
    public string? ResolveExecutable()
    {
        if (!string.IsNullOrWhiteSpace(ExecutablePath) && File.Exists(ExecutablePath)) return ExecutablePath;

        string? configured = Environment.GetEnvironmentVariable("FFMPEG_PATH");

        if (!string.IsNullOrWhiteSpace(configured) && File.Exists(configured)) return configured;

        string path = Environment.GetEnvironmentVariable("PATH") ?? "";

        foreach (var directory in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            string candidate = Path.Combine(directory.Trim('"'), OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg");

            if (File.Exists(candidate)) return candidate;
        }

        return null;
    }

    /// <summary>
    /// Extracts a bounded sequence of resized PNG frames from a video file.
    /// </summary>
    public async ValueTask<IReadOnlyList<byte[]>> ExtractVideoFramesAsync(
        string inputPath, 
        int maximumFrames = 12,
        TimeSpan? interval = null, 
        CancellationToken cancellationToken = default)
    {
        inputPath.EnsureInput();

        string executable = RequireFfmpeg();
        string temp = Path.Combine(Path.GetTempPath(), "IKP.ThemeLibs", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);

        try
        {
            string pattern = Path.Combine(temp, "frame-%04d.png");
            double seconds = Math.Clamp((interval ?? TimeSpan.FromSeconds(2)).TotalSeconds, 0.25, 30);

            await executable.RunAsync(
                [
                    "-hide_banner", 
                    "-loglevel", 
                    "error", 
                    "-i", 
                    inputPath, 
                    "-an",
                    "-vf",
                     $"fps=1/{seconds.ToString(System.Globalization.CultureInfo.InvariantCulture)},scale=480:-2",
                     "-frames:v", 
                    Math.Clamp(maximumFrames, 1, 60).ToString(), "-y", pattern
                ], cancellationToken);

            List<byte[]> results = new ();

            foreach (string file in Directory.GetFiles(temp, "frame-*.png").OrderBy(p => p))
            {
                results.Add(await File.ReadAllBytesAsync(file, cancellationToken));
            }

            if (results.Count == 0) throw new MediaDecoderException("FFmpeg не смог извлечь кадры из указанного видео.");

            return results;
        }
        finally 
        {
            temp.TryDeleteDirectory(); 
        }
    }

    /// <summary>
    /// Extracts one resized PNG frame near the requested playback position.
    /// </summary>
    public async ValueTask<byte[]> ExtractVideoFrameAtAsync(string inputPath, TimeSpan position, CancellationToken cancellationToken = default)
    {
        inputPath.EnsureInput();
        string executable = RequireFfmpeg();
        string temp = Path.Combine(Path.GetTempPath(), "IKP.ThemeLibs", $"{Guid.NewGuid():N}.png");

        Directory.CreateDirectory(Path.GetDirectoryName(temp)!);

        try
        {
            string seek = Math.Max(0d, position.TotalSeconds).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);

            await executable.RunAsync(
                [
                    "-hide_banner", "-loglevel", "error",
                    "-ss", seek, "-i", inputPath,
                    "-an", "-frames:v", "1",
                    "-vf", "scale=480:-2",
                    "-f", "image2", "-vcodec", "png", "-y", temp
                ],
                cancellationToken);

            if (!File.Exists(temp) || new FileInfo(temp).Length == 0)
                throw new MediaDecoderException($"FFmpeg не смог извлечь кадр на позиции {seek} с.");

            return await File.ReadAllBytesAsync(temp, cancellationToken);
        }
        finally
        {
            temp.TryDeleteFile();
        }
    }

    /// <summary>
    /// Decodes audio to mono 32-bit floating-point PCM samples.
    /// </summary>
    public async ValueTask<float[]> DecodeAudioSamplesAsync(string inputPath, int sampleRate = 22050, CancellationToken cancellationToken = default)
    {
        if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate));

        inputPath.EnsureInput();

        string executable = RequireFfmpeg();
        string temp = Path.Combine(Path.GetTempPath(), $"ikp-audio-{Guid.NewGuid():N}.f32");

        try
        {
            await executable.RunAsync(
                [
                    "-hide_banner", 
                    "-loglevel", 
                    "error",
                    "-i", 
                    inputPath,
                    "-t",
                    MaximumAudioDurationSeconds.ToString(),
                    "-vn", 
                    "-ac", 
                    "1",
                     "-ar", 
                    sampleRate.ToString(), 
                    "-f", 
                    "f32le", 
                    "-acodec", 
                    "pcm_f32le", 
                    "-y", 
                    temp
                ], cancellationToken);

            long maximumBytes = (long)sampleRate * MaximumAudioDurationSeconds * sizeof(float);
            FileInfo outputInfo = new(temp);

            if (outputInfo.Length > maximumBytes) throw new MediaDecoderException("FFmpeg создал PCM-файл больше установленного лимита длительности.");
            if (outputInfo.Length % sizeof(float) != 0) throw new MediaDecoderException("PCM-файл содержит неполный 32-битный аудиосэмпл.");

            int sampleCount = checked((int)(outputInfo.Length / sizeof(float)));
            float[] samples = new float[sampleCount];
            using FileStream input = new(temp, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: false);

            input.ReadExactly(MemoryMarshal.AsBytes(samples.AsSpan()));

            return samples;
        }
        finally 
        {
            temp.TryDeleteFile(); 
        }
    }

    /// <summary>
    /// Muxes separate downloaded video and audio streams into a single output file.
    /// </summary>
    public async ValueTask MuxAudioVideoAsync(string videoPath, string audioPath, string outputPath, CancellationToken cancellationToken = default)
    {
        videoPath.EnsureInput(); 
        audioPath.EnsureInput();
        await RequireFfmpeg().RunAsync(
            [
                "-hide_banner", 
                "-loglevel", 
                "error", 
                "-i", 
                videoPath, 
                "-i", 
                audioPath,
                "-c", 
                "copy", 
                "-shortest", 
                "-y", 
                outputPath
            ], cancellationToken);
    }

    private string RequireFfmpeg() => ResolveExecutable() ?? throw new MediaDecoderException("FFmpeg не найден. Установите FFmpeg и добавьте ffmpeg.exe в PATH либо задайте переменную FFMPEG_PATH.");
}
