using ColorCoreLib.Models;

namespace HardwareCapabilitiesLib.Interfaces;

/// <summary>
/// Describes a color-effect backend capable of processing batches of colors.
/// </summary>
public interface IColorComputeAccelerator
{
    /// <summary>
    /// Gets the backend display name.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Gets whether the backend is currently available.
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>
    /// Gets the latest runtime failure, if the device was lost or disabled.
    /// </summary>
    string? FailureReason { get; }

    /// <summary>
    /// Returns whether the backend supports the complete requested effect configuration.
    /// </summary>
    bool CanProcess(ColorEffectSettings settings);

    /// <summary>
    /// Applies the requested effect to a color batch.
    /// </summary>
    ValueTask<ColorRgba[]> ApplyAsync(
        ReadOnlyMemory<ColorRgba> colors,
        ColorEffectSettings settings,
        CancellationToken cancellationToken = default);
}
