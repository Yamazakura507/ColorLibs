using ColorCoreLib.Models;

namespace ColorPicker.Maui.Interfaces
{
    /// <summary>
    /// Platform service that samples a color from a point selected by the user.
    /// </summary>
    public interface IColorPickerEyedropperService
    {
        /// <summary>
        /// Gets whether this platform provides screen-color sampling.
        /// </summary>
        bool IsSupported { get; }

        /// <summary>
        /// Gets a localized explanation when screen sampling is not available.
        /// </summary>
        string? UnsupportedReason { get; }

        /// <summary>
        /// Starts interactive screen sampling. A null result means the user cancelled.
        /// </summary>
        Task<ColorRgba?> PickColorAsync(CancellationToken cancellationToken = default);
    }
}
