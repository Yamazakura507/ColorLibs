namespace ColorAnalysisLib.Models
{
    /// <summary>
    /// Owns a downloaded temporary media file and deletes it when analysis is complete.
    /// </summary>
    internal sealed class DownloadedMediaFile(string path, string contentType) : IDisposable
    {
        public string Path { get; } = path;
        public string ContentType { get; } = contentType;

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
