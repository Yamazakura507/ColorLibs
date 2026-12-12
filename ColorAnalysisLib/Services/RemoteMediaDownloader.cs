using ColorAnalysisLib.Models;
using System.Buffers;

namespace ColorAnalysisLib.Services;

/// <summary>
/// Downloads remote media with an explicit scheme, redirect and byte-size policy.
/// </summary>
internal sealed class RemoteMediaDownloader : IDisposable
{
    private const long MaximumMediaBytes = 512L * 1024 * 1024;
    private const int CopyBufferSize = 81920;

    private static readonly Lazy<HttpClient> SharedClient = new(() => new HttpClient { Timeout = TimeSpan.FromMinutes(10) });

    private readonly HttpClient httpClient;
    private readonly bool ownsHttpClient;

    public RemoteMediaDownloader(HttpClient? httpClient = null)
    {
        this.httpClient = httpClient ?? SharedClient.Value;
        ownsHttpClient = false;
    }

    /// <summary>
    /// Releases resources owned by the downloader without disposing the shared HTTP client.
    /// </summary>
    public void Dispose()
    {
        if (ownsHttpClient) httpClient.Dispose();
    }

    /// <summary>
    /// Downloads an HTTP or HTTPS media resource to a bounded temporary file and returns its owner.
    /// </summary>
    public async Task<DownloadedMediaFile> DownloadAsync(string url, bool treatAsAudio, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);

        Uri uri = new(url, UriKind.Absolute);

        EnsureHttpScheme(uri, nameof(url));

        string? tempPath = null;

        try
        {
            using HttpResponseMessage response = await httpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

            response.EnsureSuccessStatusCode();

            Uri finalUri = response.RequestMessage?.RequestUri ?? uri;

            EnsureHttpScheme(finalUri, nameof(url));

            if (uri.Scheme == Uri.UriSchemeHttps && finalUri.Scheme != Uri.UriSchemeHttps) throw new InvalidDataException("Недопустимый переход с HTTPS на HTTP при перенаправлении.");
            if (response.Content.Headers.ContentLength is long contentLength && contentLength > MaximumMediaBytes) throw CreateSizeLimitException();

            string contentType = response.Content.Headers.ContentType?.MediaType?.ToLowerInvariant() ?? string.Empty;
            string extension = GetFileExtension(uri, response, contentType);

            tempPath = Path.Combine(Path.GetTempPath(), $"ikp-download-{Guid.NewGuid():N}" + (treatAsAudio ? ".media" : extension));

            await CopyBoundedAsync(response.Content, tempPath, cancellationToken);

            return new DownloadedMediaFile(tempPath, contentType);
        }
        catch
        {
            DeleteTemporaryFile(tempPath);

            throw;
        }
    }

    private static void EnsureHttpScheme(Uri uri, string parameterName)
    {
        if (uri.Scheme is not ("http" or "https")) throw new ArgumentException("Поддерживаются только HTTP- и HTTPS-адреса.", parameterName);
    }

    private static string GetFileExtension(Uri uri, HttpResponseMessage response, string contentType)
    {
        string extension = Path.GetExtension(uri.AbsolutePath);

        if (string.IsNullOrWhiteSpace(extension) || extension.Length > 10)
        {
            string? dispositionName =
                response.Content.Headers.ContentDisposition?.FileNameStar ??
                response.Content.Headers.ContentDisposition?.FileName;
            extension = Path.GetExtension(dispositionName ?? string.Empty);
        }

        if (string.IsNullOrWhiteSpace(extension))
        {
            extension = contentType switch
            {
                "video/mp4" => ".mp4",
                "video/webm" => ".webm",
                "video/quicktime" => ".mov",
                "audio/mpeg" => ".mp3",
                "audio/wav" or "audio/x-wav" => ".wav",
                "audio/flac" => ".flac",
                "audio/ogg" => ".ogg",
                "audio/mp4" => ".m4a",
                "image/png" => ".png",
                "image/jpeg" => ".jpg",
                "image/webp" => ".webp",
                _ => ".bin"
            };
        }

        return extension;
    }

    private static async Task CopyBoundedAsync(HttpContent content, string destinationPath, CancellationToken cancellationToken)
    {
        await using Stream input = await content.ReadAsStreamAsync(cancellationToken);
        await using FileStream output = new(
            destinationPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            CopyBufferSize,
            useAsync: true);

        byte[] buffer = ArrayPool<byte>.Shared.Rent(CopyBufferSize);
        long totalBytes = 0;

        try
        {
            int bytesRead;

            while ((bytesRead = await input.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken)) > 0)
            {
                totalBytes += bytesRead;

                if (totalBytes > MaximumMediaBytes) throw CreateSizeLimitException();

                await output.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private static InvalidDataException CreateSizeLimitException() => new($"Размер удалённого медиа превышает лимит {MaximumMediaBytes / (1024 * 1024)} МБ.");

    private static void DeleteTemporaryFile(string? path)
    {
        if (path is null) return;

        try
        {
            File.Delete(path);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
