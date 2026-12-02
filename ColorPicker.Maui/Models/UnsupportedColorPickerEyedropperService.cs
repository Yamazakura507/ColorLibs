using ColorCoreLib.Models;
using ColorPicker.Maui.Interfaces;

namespace ColorPicker.Maui.Models
{
    /// <summary>
    /// Explicit unsupported-platform implementation.
    /// </summary>
    internal sealed class UnsupportedColorPickerEyedropperService(string reason) : IColorPickerEyedropperService
    {
        /// <inheritdoc />
        public bool IsSupported => false;

        /// <inheritdoc />
        public string? UnsupportedReason => reason;

        /// <inheritdoc />
        public Task<ColorRgba?> PickColorAsync(CancellationToken cancellationToken = default) => Task.FromResult<ColorRgba?>(null);
    }
}
