using System.Diagnostics;
using ColorAnalysisLib.Extensions;
using ColorAnalysisLib.Exceptions;
using ColorAnalysisLib.Services;
using ColorCoreLib.Models;
#if WINDOWS
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
#endif
using SkiaSharp;
using YoutubeExplode;
using YoutubeExplode.Videos.Streams;
using System.Buffers;

namespace ColorAnalysisLib.Models;

/// <summary>
/// Extracts or derives color palettes and gradients from media files, URLs and arbitrary data.
/// </summary>
public sealed class ColorAnalyzer : IDisposable
{
    internal const int MaximumEncodedImageBytes = 32 * 1024 * 1024;
    internal const long MaximumDecodedImagePixels = 16_777_216;

    private static readonly HashSet<string> ImageExtensions = [".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp", ".tif", ".tiff"];
    private static readonly HashSet<string> VideoExtensions = [".mp4", ".mkv", ".mov", ".avi", ".webm", ".wmv", ".m4v"];
    private static readonly HashSet<string> AudioExtensions = [".mp3", ".wav", ".flac", ".aac", ".m4a", ".ogg", ".opus", ".wma"];
    private readonly FfmpegMediaDecoder mediaDecoder;
    private readonly RemoteMediaDownloader remoteMediaDownloader;

    /// <summary>
    /// Creates an analyzer with optional custom FFmpeg and HTTP services.
    /// </summary>
    /// <remarks>
    /// The default HTTP client enforces public-endpoint resolution and validates every redirect.
    /// When injecting a custom <see cref="HttpClient"/>, configure its handler with automatic
    /// redirects disabled; the downloader validates each redirect itself and cannot override
    /// automatic redirects performed inside a caller-owned handler. A custom handler also bypasses
    /// the default handler's DNS-to-socket IP pinning; use one only for trusted URLs or when it
    /// independently enforces the same public-endpoint and DNS-rebinding policy.
    /// </remarks>
    public ColorAnalyzer(FfmpegMediaDecoder? mediaDecoder = null, HttpClient? httpClient = null)
    {
        this.mediaDecoder = mediaDecoder ?? new FfmpegMediaDecoder();
        remoteMediaDownloader = new RemoteMediaDownloader(httpClient);
    }

    /// <summary>
    /// Gets the media decoder used for local and downloaded video/audio sources.
    /// </summary>
    public FfmpegMediaDecoder MediaDecoder => mediaDecoder;

    /// <summary>
    /// Releases analyzer-local download state. The shared default client and any caller-supplied client remain externally owned.
    /// </summary>
    public void Dispose() => remoteMediaDownloader.Dispose();

    /// <summary>
    /// Analyzes a local image, video, audio file, Wallpaper Engine directory or arbitrary byte file.
    /// </summary>
    public async ValueTask<ColorAnalysisResult> AnalyzeFileAsync(string path, int desiredColors = 6, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (Directory.Exists(path)) return await AnalyzeWallpaperEngineAsync(path, desiredColors, cancellationToken);

        string extension = Path.GetExtension(path).ToLowerInvariant();

        if (ImageExtensions.Contains(extension)) return await AnalyzeImageAsync(path, desiredColors, cancellationToken);
        if (VideoExtensions.Contains(extension)) return await AnalyzeVideoAsync(path, desiredColors, cancellationToken: cancellationToken);
        if (AudioExtensions.Contains(extension)) return await AnalyzeAudioAsync(path, desiredColors, cancellationToken);

        byte[] bytes = await File.ReadAllBytesAsync(path, cancellationToken);

        return bytes.AnalyzeArbitraryBytes(desiredColors, Path.GetFileName(path));
    }

    /// <summary>
    /// Extracts a dominant palette from an image file.
    /// </summary>
    public async ValueTask<ColorAnalysisResult> AnalyzeImageAsync(string path, int desiredColors = 6, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        FileInfo file = new(path);

        if (!file.Exists) throw new FileNotFoundException("Медиафайл не найден.", path);
        if (file.Length > MaximumEncodedImageBytes) throw CreateImageSizeLimitException();

        await using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.Asynchronous | FileOptions.SequentialScan);

        return await AnalyzeImageAsync(stream, desiredColors, Path.GetFileName(path), cancellationToken);
    }

    /// <summary>
    /// Extracts a dominant palette from an image stream.
    /// </summary>
    public ValueTask<ColorAnalysisResult> AnalyzeImageAsync(
        Stream stream, 
        int desiredColors = 6,
        string source = "stream", 
        CancellationToken cancellationToken = default) => ReadAndAnalyzeImageAsync(stream, desiredColors, source, cancellationToken);

    private async ValueTask<ColorAnalysisResult> ReadAndAnalyzeImageAsync(Stream stream, int colors, string source, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(stream);

        if (!stream.CanRead) throw new ArgumentException("Поток не поддерживает чтение.", nameof(stream));

        using MemoryStream memory = new();
        byte[] buffer = ArrayPool<byte>.Shared.Rent(81920);

        try
        {
            int bytesRead;

            while ((bytesRead = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), token)) > 0)
            {
                if (memory.Length + bytesRead > MaximumEncodedImageBytes) throw CreateImageSizeLimitException();

                await memory.WriteAsync(buffer.AsMemory(0, bytesRead), token);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        return await AnalyzeImageAsync(memory.ToArray(), colors, source, token);
    }

    /// <summary>
    /// Extracts a dominant palette from encoded image bytes.
    /// </summary>
    public Task<ColorAnalysisResult> AnalyzeImageAsync(
        byte[] imageBytes, 
        int desiredColors = 6,
        string source = "image bytes", 
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(imageBytes);

        if (imageBytes.Length == 0) throw new ArgumentException("Изображение пустое.", nameof(imageBytes));
        if (imageBytes.Length > MaximumEncodedImageBytes) throw CreateImageSizeLimitException();

        return Task.Run(() => imageBytes.AnalyzeBitmap(desiredColors, source), cancellationToken);
    }

    /// <summary>
    /// Samples frames from a video and aggregates their dominant colors.
    /// </summary>
    public async ValueTask<ColorAnalysisResult> AnalyzeVideoAsync(
        string path, 
        int desiredColors = 6,
        int maximumFrames = 12, 
        CancellationToken cancellationToken = default)
    {
        Stopwatch timer = Stopwatch.StartNew();
        IReadOnlyList<byte[]> frames = await mediaDecoder.ExtractVideoFramesAsync(path, maximumFrames, cancellationToken: cancellationToken);
        List<ColorRgba> colors = new ();
        int frameCount = 0;

        foreach (byte[] frame in frames)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using SKBitmap bitmap = SKBitmap.Decode(frame);

            if (bitmap is null || bitmap.IsEmpty) continue;

            colors.AddRange(bitmap.ExtractPalette(Math.Clamp(desiredColors, 2, 16)).Select(c => c.Color));

            frameCount++;
        }

        if (colors.Count == 0) throw new InvalidDataException("Видеофайл не содержит декодируемых кадров.");

        List<ColorRgba> palette = colors.ReduceColors(desiredColors);

        timer.Stop();

        return palette.CreateResult(
            Path.GetFileName(path), 
            "Video frames + weighted color clustering", 
            timer.Elapsed,
            new Dictionary<string, double> { ["frames"] = frameCount, ["requestedFrames"] = maximumFrames });
    }

    /// <summary>
    /// Builds a color palette from the audio spectrum using FFT frequency bands.
    /// </summary>
    public async Task<ColorAnalysisResult> AnalyzeAudioAsync(string path, int desiredColors = 8, CancellationToken cancellationToken = default)
    {
        float[] samples = await mediaDecoder.DecodeAudioSamplesAsync(path, cancellationToken: cancellationToken);

        return samples.AnalyzeAudioSamples(22050, desiredColors, Path.GetFileName(path));
    }

    /// <summary>
    /// Downloads a YouTube audio-only or video stream and extracts its palette.
    /// </summary>
    public async Task<ColorAnalysisResult> AnalyzeYouTubeAsync(
        string url, 
        bool audioOnly = false,
        int desiredColors = 8, 
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);

        string temp = Path.Combine(Path.GetTempPath(), $"ikp-youtube-{Guid.NewGuid():N}");

        Directory.CreateDirectory(temp);

        try
        {
            using YoutubeClient youtube = new ();
            StreamManifest manifest = await youtube.Videos.Streams.GetManifestAsync(url, cancellationToken);

            if (audioOnly)
            {
                IStreamInfo audio = manifest.GetAudioOnlyStreams().GetWithHighestBitrate()
                    ?? throw new MediaDecoderException("Видеоролик не содержит доступного аудиопотока.");
                string audioPath = Path.Combine(temp, "audio." + audio.Container.Name);

                await youtube.Videos.Streams.DownloadAsync(audio, audioPath, cancellationToken: cancellationToken);

                return await AnalyzeAudioAsync(audioPath, desiredColors, cancellationToken);
            }

            IVideoStreamInfo muxed = manifest.GetMuxedStreams().GetWithHighestVideoQuality();

            string videoPath;

            if (muxed is not null)
            {
                videoPath = Path.Combine(temp, "video." + muxed.Container.Name);

                await youtube.Videos.Streams.DownloadAsync(muxed, videoPath, cancellationToken: cancellationToken);
            }
            else
            {
                IVideoStreamInfo video = manifest.GetVideoOnlyStreams().GetWithHighestVideoQuality() ?? throw new MediaDecoderException("YouTube не предоставил совместимый видеопоток.");
                IStreamInfo audio = manifest.GetAudioOnlyStreams().GetWithHighestBitrate() ?? throw new MediaDecoderException("YouTube не предоставил аудиопоток для объединения.");
                string videoPart = Path.Combine(temp, "video." + video.Container.Name);
                string audioPart = Path.Combine(temp, "audio." + audio.Container.Name);
                videoPath = Path.Combine(temp, "combined.mp4");

                await youtube.Videos.Streams.DownloadAsync(video, videoPart, cancellationToken: cancellationToken);
                await youtube.Videos.Streams.DownloadAsync(audio, audioPart, cancellationToken: cancellationToken);
                await mediaDecoder.MuxAudioVideoAsync(videoPart, audioPart, videoPath, cancellationToken);
            }

            ColorAnalysisResult result = await AnalyzeVideoAsync(videoPath, desiredColors, cancellationToken: cancellationToken);

            return result with 
            { 
                Source = url, 
                Method = "YouTube stream download + FFmpeg frame sampling" 
            };
        }
        finally 
        { 
            try 
            { 
                Directory.Delete(temp, true); 
            } catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { } 
        }
    }

    /// <summary>
    /// Downloads and analyzes a direct media URL or delegates YouTube URLs to the YouTube analyzer.
    /// </summary>
    public async Task<ColorAnalysisResult> AnalyzeUrlAsync(
        string url,
        bool treatAsAudio = false,
        int desiredColors = 8,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);

        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) || uri.Scheme is not ("http" or "https"))
            throw new ArgumentException("Поддерживаются только абсолютные HTTP- и HTTPS-адреса.", nameof(url));

        if (IsYouTubeHost(uri.Host)) return await AnalyzeYouTubeAsync(url, treatAsAudio, desiredColors, cancellationToken);

        using DownloadedMediaFile media = await remoteMediaDownloader.DownloadAsync(url, treatAsAudio, cancellationToken);

        if (treatAsAudio || media.ContentType.StartsWith("audio/", StringComparison.Ordinal))
            return await AnalyzeAudioAsync(media.Path, desiredColors, cancellationToken);

        if (media.ContentType.StartsWith("video/", StringComparison.Ordinal))
            return await AnalyzeVideoAsync(media.Path, desiredColors, cancellationToken: cancellationToken);

        if (media.ContentType.StartsWith("image/", StringComparison.Ordinal))
            return await AnalyzeImageAsync(media.Path, desiredColors, cancellationToken);

        return await AnalyzeFileAsync(media.Path, desiredColors, cancellationToken);
    }

    private static InvalidDataException CreateImageSizeLimitException() =>
        new($"Размер закодированного изображения превышает лимит {MaximumEncodedImageBytes / (1024 * 1024)} МБ.");

    private static bool IsYouTubeHost(string host) =>
        host.Equals("youtube.com", StringComparison.OrdinalIgnoreCase) ||
        host.EndsWith(".youtube.com", StringComparison.OrdinalIgnoreCase) ||
        host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase);

#if WINDOWS
    /// <summary>
    /// Samples the currently rendered desktop while Wallpaper Engine is running.
    /// The capture is of the visible desktop, not the wallpaper renderer's private surface.
    /// Minimize windows and hide desktop icons before using it for a clean wallpaper palette.
    /// </summary>
    public async Task<ColorAnalysisResult> AnalyzeActiveWallpaperEngineAsync(
        int desiredColors = 8,
        int frameCount = 8, 
        TimeSpan? sampleInterval = null, 
        CancellationToken cancellationToken = default)
    {
        bool running = Process.GetProcessesByName("wallpaper64").Length > 0 || Process.GetProcessesByName("wallpaperservice64").Length > 0;

        if (!running) throw new InvalidOperationException("Wallpaper Engine не обнаружен среди запущенных процессов.");

        Stopwatch timer = Stopwatch.StartNew();
        List<ColorRgba> paletteSamples = new ();
        int samples = Math.Clamp(frameCount, 1, 60);

        for (int frame = 0; frame < samples; frame++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            byte[] bytes = await Task.Run(CaptureVisibleDesktopFrame, cancellationToken);
            ColorAnalysisResult result = 
                await AnalyzeImageAsync(bytes, Math.Clamp(desiredColors, 2, 16), $"Wallpaper Engine desktop frame {frame + 1}", cancellationToken);
            
            paletteSamples.AddRange(result.Palette);

            if (frame + 1 < samples) await Task.Delay(sampleInterval ?? TimeSpan.FromMilliseconds(500), cancellationToken);
        }

        timer.Stop();

        return paletteSamples.ReduceColors(desiredColors).CreateResult(
            "Wallpaper Engine · visible desktop capture",
            "Windows desktop frame sampling + SkiaSharp palette clustering. Visible applications/desktop icons may affect the result.",
            timer.Elapsed, 
            new Dictionary<string, double> 
            { 
                ["capturedFrames"] = samples 
            });
    }

    private static byte[] CaptureVisibleDesktopFrame()
    {
        int left = GetSystemMetrics(76);// SM_XVIRTUALSCREEN
        int top = GetSystemMetrics(77);// SM_YVIRTUALSCREEN
        int width = GetSystemMetrics(78);// SM_CXVIRTUALSCREEN
        int height = GetSystemMetrics(79);// SM_CYVIRTUALSCREEN

        if (width <= 0 || height <= 0) throw new InvalidOperationException("Windows не вернул размеры виртуального экрана.");

        using Bitmap bitmap = new (width, height, PixelFormat.Format24bppRgb);
        using (Graphics graphics = Graphics.FromImage(bitmap)) graphics.CopyFromScreen(new Point(left, top), Point.Empty, new Size(width, height), CopyPixelOperation.SourceCopy);
        using MemoryStream stream = new ();

        bitmap.Save(stream, ImageFormat.Png);

        return stream.ToArray();
    }

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);
#endif

    /// <summary>
    /// Analyzes an exported Wallpaper Engine image/video resource or a directory containing such resources.
    /// </summary>
    public async Task<ColorAnalysisResult> AnalyzeWallpaperEngineAsync(string path, int desiredColors = 8, CancellationToken cancellationToken = default)
    {
        if (File.Exists(path))
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();

            if (VideoExtensions.Contains(ext)) return await AnalyzeVideoAsync(path, desiredColors, cancellationToken: cancellationToken);
            if (ImageExtensions.Contains(ext)) return await AnalyzeImageAsync(path, desiredColors, cancellationToken);
            if (ext == ".pkg") throw new NotSupportedException("Формат scene.pkg Wallpaper Engine является архивом сцены. Для него нужен разбор внутреннего формата или кадр, экспортированный из Wallpaper Engine.");
        }

        if (!Directory.Exists(path)) throw new FileNotFoundException("Путь к обоям или каталогу Wallpaper Engine не найден.", path);

        string? candidate = Directory.EnumerateFiles(path, "*.*", SearchOption.AllDirectories)
            .Where(p => VideoExtensions.Contains(Path.GetExtension(p).ToLowerInvariant()) || ImageExtensions.Contains(Path.GetExtension(p).ToLowerInvariant()))
            .OrderBy(p => VideoExtensions.Contains(Path.GetExtension(p).ToLowerInvariant()) ? 0 : 1)
            .FirstOrDefault();

        if (candidate is null) throw new NotSupportedException("В каталоге не найден доступный видео- или графический ресурс. Сценические/веб-обои Wallpaper Engine требуют экспорта кадра либо отдельного адаптера движка.");
        
        return await AnalyzeFileAsync(candidate, desiredColors, cancellationToken);
    }
}


