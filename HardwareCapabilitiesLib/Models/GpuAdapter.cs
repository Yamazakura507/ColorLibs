namespace HardwareCapabilitiesLib.Models;

/// <summary>
/// Display adapter discovered through the operating system display-device API.
/// </summary>
/// <param name="Name">Human-readable adapter name reported by the driver.</param>
/// <param name="DeviceId">System device identifier, when available.</param>
/// <param name="IsPrimary">Whether the adapter is marked as the primary display adapter.</param>
/// <param name="IsAttachedToDesktop">Whether the adapter is currently attached to the desktop.</param>
public sealed record GpuAdapter(string Name, string DeviceId, bool IsPrimary, bool IsAttachedToDesktop);
