namespace ColorAnalysisLib.Models
{
    /// <summary>
    /// Owns a downloaded temporary media file and deletes it when analysis is complete.
    /// </summary>
    internal sealed class DownloadedMediaFile(string path, string contentType) : IDisposable
    {
        /// <summary>
        /// Gets the path of the downloaded temporary media file.
        /// </summary>
        public string Path { get; } = path;
        /// <summary>
        /// Gets the media type reported by the remote response.
        /// </summary>
        public string ContentType { get; } = contentType;

        /// <summary>
        /// Deletes the temporary media file owned by this instance.
        /// </summary>
        public void Dispose()
        {
            try
            {
                File.Delete(Path);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
