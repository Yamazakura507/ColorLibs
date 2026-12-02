namespace HardwareCapabilitiesLib.Enums;

/// <summary>
/// Execution backend selected for a color-processing batch.
/// </summary>
public enum ProcessingBackend
{
    /// <summary>
    /// Parallel CPU implementation.
    /// </summary>
    Cpu,
    /// <summary>
    /// Registered hardware compute provider.
    /// </summary>
    Gpu
}
