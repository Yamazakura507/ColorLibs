using ColorAnalysisLib.Models;
using System.Buffers;
using System.Net;
using System.Net.Sockets;

namespace ColorAnalysisLib.Services;

/// <summary>
/// Downloads remote media with an explicit scheme, redirect, endpoint and byte-size policy.
/// </summary>
internal sealed class RemoteMediaDownloader : IDisposable
{
    private const long MaximumMediaBytes = 512L * 1024 * 1024;
    private const int CopyBufferSize = 81920;
    private const int MaximumRedirects = 5;

    private static readonly Lazy<HttpClient> SharedClient = new(CreateSharedClient);

    private readonly HttpClient httpClient;

    /// <summary>
    /// Creates a downloader. A supplied client remains caller-owned and must have automatic redirects disabled.
    /// </summary>
    public RemoteMediaDownloader(HttpClient? httpClient = null)
    {
        this.httpClient = httpClient ?? SharedClient.Value;
    }

    /// <summary>
    /// Releases downloader-local resources. The shared and caller-supplied clients are not owned by this instance.
    /// </summary>
    public void Dispose()
    {
    }

    /// <summary>
    /// Downloads an HTTP or HTTPS media resource to a bounded temporary file and returns its owner.
    /// Every redirect target is revalidated before the next request.
    /// </summary>
    public async Task<DownloadedMediaFile> DownloadAsync(string url, bool treatAsAudio, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);

        Uri requestUri = new(url, UriKind.Absolute);
        EnsureHttpScheme(requestUri, nameof(url));

        string? tempPath = null;

        try
        {
            HttpResponseMessage response = await SendFollowingValidatedRedirectsAsync(requestUri, cancellationToken);

            using (response)
            {
                response.EnsureSuccessStatusCode();

                Uri finalUri = response.RequestMessage?.RequestUri ?? requestUri;

                EnsureHttpScheme(finalUri, nameof(url));

                if (response.Content.Headers.ContentLength is long contentLength && contentLength > MaximumMediaBytes) throw CreateSizeLimitException();

                string contentType = response.Content.Headers.ContentType?.MediaType?.ToLowerInvariant() ?? string.Empty;
                string extension = GetFileExtension(finalUri, response, contentType);

                tempPath = Path.Combine(Path.GetTempPath(), $"ikp-download-{Guid.NewGuid():N}" + (treatAsAudio ? ".media" : extension));

                await CopyBoundedAsync(response.Content, tempPath, cancellationToken);

                return new DownloadedMediaFile(tempPath, contentType);
            }
        }
        catch
        {
            DeleteTemporaryFile(tempPath);
            throw;
        }
    }

    private async Task<HttpResponseMessage> SendFollowingValidatedRedirectsAsync(Uri initialUri, CancellationToken cancellationToken)
    {
        Uri currentUri = initialUri;

        for (int redirectCount = 0; ; redirectCount++)
        {
            await EnsurePublicEndpointAsync(currentUri, cancellationToken);

            using HttpRequestMessage request = new(HttpMethod.Get, currentUri);
            HttpResponseMessage response = await httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            if (!IsRedirect(response.StatusCode))
            {
                Uri responseUri = response.RequestMessage?.RequestUri ?? currentUri;

                if (!responseUri.Equals(currentUri))
                {
                    response.Dispose();

                    throw new InvalidDataException("Переданный HttpClient самостоятельно обработал перенаправление. Для безопасной загрузки отключите автоматические перенаправления.");
                }

                return response;
            }

            Uri? location = response.Headers.Location;

            if (location is null)
            {
                response.Dispose();

                throw new InvalidDataException("Сервер вернул перенаправление без адреса назначения.");
            }

            if (redirectCount >= MaximumRedirects)
            {
                response.Dispose();

                throw new InvalidDataException($"Количество перенаправлений превысило лимит {MaximumRedirects}.");
            }

            Uri nextUri = location.IsAbsoluteUri ? location : new Uri(currentUri, location);

            try
            {
                EnsureHttpScheme(nextUri, nameof(initialUri));

                if (currentUri.Scheme == Uri.UriSchemeHttps && nextUri.Scheme != Uri.UriSchemeHttps)
                    throw new InvalidDataException("Недопустимый переход с HTTPS на HTTP при перенаправлении.");
            }
            catch
            {
                response.Dispose();

                throw;
            }

            response.Dispose();

            currentUri = nextUri;
        }
    }

    private static bool IsRedirect(HttpStatusCode statusCode) => (int)statusCode is 301 or 302 or 303 or 307 or 308;

    private static HttpClient CreateSharedClient()
    {
        SocketsHttpHandler handler = new()
        {
            AllowAutoRedirect = false,
            UseProxy = false,
            ConnectTimeout = TimeSpan.FromSeconds(15),
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            ConnectCallback = ConnectToPublicEndpointAsync
        };

        return new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(10) };
    }

    private static async ValueTask<Stream> ConnectToPublicEndpointAsync(
        SocketsHttpConnectionContext context,
        CancellationToken cancellationToken)
    {
        IPAddress[] addresses = await ResolvePublicAddressesAsync(context.DnsEndPoint.Host, cancellationToken);
        Exception? lastError = null;

        foreach (IPAddress address in addresses)
        {
            Socket socket = new(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp)
            {
                NoDelay = true
            };

            try
            {
                await socket.ConnectAsync(new IPEndPoint(address, context.DnsEndPoint.Port), cancellationToken);

                return new NetworkStream(socket, ownsSocket: true);
            }
            catch (SocketException exception)
            {
                socket.Dispose();

                lastError = exception;
            }
            catch
            {
                socket.Dispose();

                throw;
            }
        }

        throw new HttpRequestException("Не удалось подключиться к общедоступному адресу медиа-сервера.", lastError);
    }

    private static async Task EnsurePublicEndpointAsync(Uri uri, CancellationToken cancellationToken)
    {
        EnsureHttpScheme(uri, nameof(uri));

        if (!string.IsNullOrEmpty(uri.UserInfo)) throw new InvalidDataException("URL с встроенными учётными данными не поддерживается.");

        _ = await ResolvePublicAddressesAsync(uri.DnsSafeHost, cancellationToken);
    }

    private static async Task<IPAddress[]> ResolvePublicAddressesAsync(string host, CancellationToken cancellationToken)
    {
        IPAddress[] addresses;

        if (IPAddress.TryParse(host, out IPAddress? literalAddress))
        {
            addresses = [literalAddress];
        }
        else
        {
            addresses = await Dns.GetHostAddressesAsync(host, cancellationToken);
        }

        if (addresses.Length == 0 || addresses.Any(address => !IsPublicAddress(address)))
            throw new InvalidDataException($"Адрес '{host}' разрешается в непубличную или зарезервированную сеть. Загрузка заблокирована.");

        return addresses
            .Distinct()
            .OrderBy(address => address.AddressFamily == AddressFamily.InterNetworkV6 ? 0 : 1)
            .ToArray();
    }

    private static bool IsPublicAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();

        byte[] bytes = address.GetAddressBytes();

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            uint value = ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | bytes[3];

            (uint Network, int PrefixLength)[] blockedRanges =
            [
                (0x00000000, 8),  // "This" network
                (0x0A000000, 8),  // Private
                (0x64400000, 10), // Shared address space
                (0x7F000000, 8),  // Loopback
                (0xA9FE0000, 16), // Link-local, including cloud metadata endpoints
                (0xAC100000, 12), // Private
                (0xC0000000, 24), // IETF protocol assignments and reserved special-use range
                (0xC0000200, 24), // Documentation
                (0xC0586300, 24), // Deprecated 6to4 relay anycast
                (0xC0A80000, 16), // Private
                (0xC6120000, 15), // Benchmarking
                (0xC6336400, 24), // Documentation
                (0xCB007100, 24), // Documentation
                (0xE0000000, 4),  // Multicast
                (0xF0000000, 4)   // Reserved and broadcast
            ];

            foreach ((uint network, int prefixLength) in blockedRanges)
            {
                uint mask = uint.MaxValue << (32 - prefixLength);

                if ((value & mask) == (network & mask)) return false;
            }

            return true;
        }

        if (address.AddressFamily != AddressFamily.InterNetworkV6) return false;

        if (address.Equals(IPAddress.IPv6Any) ||
            IPAddress.IsLoopback(address) ||
            address.IsIPv6LinkLocal ||
            address.IsIPv6SiteLocal ||
            address.IsIPv6Multicast) return false;

        // Accept global-unicast 2000::/3 only. Exclude special-purpose,
        // benchmarking, documentation and transition ranges.
        if ((bytes[0] & 0xE0) != 0x20) return false;

        if (bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] == 0x00 && bytes[3] == 0x00) return false; // Teredo 2001:0000::/32
        if (bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] == 0x00 && bytes[3] == 0x02 && bytes[4] == 0x00 && bytes[5] == 0x00) return false; // Benchmarking 2001:0002::/48
        if (bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] == 0x00 && (bytes[3] & 0xF0) is 0x10 or 0x20) return false; // ORCHID 2001:0010::/28 and ORCHIDv2 2001:0020::/28
        if (bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] == 0x0D && bytes[3] == 0xB8) return false; // Documentation 2001:db8::/32
        if (bytes[0] == 0x20 && bytes[1] == 0x02) return false; // 6to4 2002::/16

        return true;
    }

    private static void EnsureHttpScheme(Uri uri, string parameterName)
    {
        if (!uri.IsAbsoluteUri || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("Поддерживаются только абсолютные HTTP- и HTTPS-адреса.", parameterName);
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

    private static InvalidDataException CreateSizeLimitException() =>
        new($"Размер удалённого медиа превышает лимит {MaximumMediaBytes / (1024 * 1024)} МБ.");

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
