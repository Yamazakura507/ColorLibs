namespace HardwareCapabilitiesLib.Enums;

/// <summary>
/// Recommended quality profile based on available processor and memory resources.
/// </summary>
public enum ProcessingQuality
{
    /// <summary>
    /// Conservative memory and processing budget for low-resource systems.
    /// </summary>
    Economy,
    /// <summary>
    /// Balanced image size and parallelism.
    /// </summary>
    Balanced,
    /// <summary>
    /// Higher image resolution and processing workload.
    /// </summary>
    High,
    /// <summary>
    /// Maximum recommended image budget for high-resource systems with a compute provider.
    /// </summary>
    Ultra
}
