using HardwareCapabilitiesLib.Models;

namespace HardwareCapabilitiesLib.Extensions
{
    /// <summary>
    /// Provides extension methods for querying display and hardware capabilities.
    /// </summary>
    internal static class HardwareCapabilitiesExtensions
    {
        internal static string? GetDriverVendor(this IReadOnlyList<GpuAdapter> adapters)
        {
            string names = string.Join(" ", adapters.Select(a => a.Name));

            if (names.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase)) return "NVIDIA";
            if (names.Contains("AMD", StringComparison.OrdinalIgnoreCase) ||
                names.Contains("Radeon", StringComparison.OrdinalIgnoreCase)) return "AMD";
            if (names.Contains("Intel", StringComparison.OrdinalIgnoreCase)) return "Intel";

            return adapters.Count > 0 ? "Производитель не определён" : null;
        }

        internal static string? GetDriverSupportUrl(this string? vendor) => vendor switch
        {
            "NVIDIA" => "https://www.nvidia.com/Download/index.aspx",
            "AMD" => "https://www.amd.com/en/support/download/drivers.html",
            "Intel" => "https://www.intel.com/content/www/us/en/download-center/home.html",
            "Производитель не определён" => "ms-settings:windowsupdate",
            _ => null
        };
    }
}
