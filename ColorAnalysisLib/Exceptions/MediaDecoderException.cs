namespace ColorAnalysisLib.Exceptions
{
    /// <summary>
    /// Indicates that a media decoder or external media tool failed to process a source.
    /// </summary>
    public sealed class MediaDecoderException(string message) : Exception(message);
}
