using HardwareCapabilitiesLib.Enums;

namespace HardwareCapabilitiesLib.Models;

/// <summary>
/// Snapshot of the system's CPU, memory, display adapters and actual compute backends.
/// </summary>
public sealed record HardwareCapabilitiesReport(
    string OperatingSystem,
    string Architecture,
    int LogicalProcessors,
    long AvailableMemoryBytes,
    IReadOnlyList<GpuAdapter> GpuAdapters,
    bool GpuDetected,
    bool GpuComputeAvailable,
    string? GpuComputeProvider,
    ProcessingQuality RecommendedQuality,
    int RecommendedParallelism,
    long RecommendedImagePixelLimit,
    string Diagnostics,
    string GpuComputeStatus = "Не проверено",
    string? DriverSupportUrl = null,
    string? RecommendedDriverVendor = null,
    bool SoftwareFallbackDetected = false);
