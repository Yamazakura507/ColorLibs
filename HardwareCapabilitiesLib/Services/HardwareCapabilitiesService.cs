#if WINDOWS
using HardwareCapabilitiesLib.Backends;
#endif
using HardwareCapabilitiesLib.Enums;
using HardwareCapabilitiesLib.Extensions;
using HardwareCapabilitiesLib.Interfaces;
using HardwareCapabilitiesLib.Models;
using System.Runtime.InteropServices;

namespace HardwareCapabilitiesLib.Services;

/// <summary>
/// Discovers the available hardware and the actual registered compute backend.
/// Display-adapter detection and Direct3D compute capability are reported separately.
/// </summary>
public sealed class HardwareCapabilitiesService : IDisposable
{
    private readonly IReadOnlyList<IColorComputeAccelerator> accelerators;
    private readonly IDisposable[] ownedAccelerators;
    private int disposeState;

    /// <summary>
    /// Creates the service and, on Windows, probes the Direct3D 12 backend by default.
    /// </summary>
    /// <param name="accelerators">Optional caller-supplied providers. They remain caller-owned unless ownership is explicitly transferred.</param>
    /// <param name="ownsAccelerators">Whether this service takes ownership of the supplied providers.</param>
    public HardwareCapabilitiesService(IEnumerable<IColorComputeAccelerator>? accelerators = null, bool ownsAccelerators = false)
    {
        IColorComputeAccelerator[] registered = (accelerators ?? CreateDefaultAccelerators())
            .Distinct<IColorComputeAccelerator>(ReferenceEqualityComparer.Instance)
            .ToArray();

        this.accelerators = registered.Where(accelerator => accelerator.IsAvailable).ToArray();
        ownedAccelerators = (accelerators is null || ownsAccelerators)
            ? registered.OfType<IDisposable>().ToArray()
            : [];
    }

    /// <summary>
    /// Gets the compute providers registered by this service instance.
    /// </summary>
    public IReadOnlyList<IColorComputeAccelerator> Accelerators => accelerators;

    /// <summary>
    /// Gets the CPU parallelism limit without probing display adapters or compute devices.
    /// </summary>
    public int RecommendedParallelism => Math.Max(1, Environment.ProcessorCount - 1);

    /// <summary>
    /// Disposes registered compute providers that own native graphics devices.
    /// </summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposeState, 1) != 0) return;

        foreach (IDisposable accelerator in ownedAccelerators) accelerator.Dispose();
    }

    /// <summary>
    /// Creates built-in platform compute providers where the target framework supports them.
    /// </summary>
    public static IReadOnlyList<IColorComputeAccelerator> CreateDefaultAccelerators()
    {
        #if WINDOWS
        DirectX12GpuColorAccelerator? directX = DirectX12GpuColorAccelerator.TryCreate();

        return directX is null ? [] : [directX];
        #else
        return [];
        #endif
    }

    /// <summary>
    /// Gets a fresh snapshot of hardware and compute capabilities.
    /// </summary>
    public HardwareCapabilitiesReport GetReport()
    {
        long memory = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;

        if (memory <= 0) memory = Environment.WorkingSet;

        int cpu = Environment.ProcessorCount;
        const long gib = 1024L * 1024L * 1024L;
        IReadOnlyList<GpuAdapter> adapters = GetDisplayAdapters();
        IColorComputeAccelerator? accelerator = accelerators.FirstOrDefault(a => a.IsAvailable);

        bool gpuDetected = adapters.Count > 0;
        bool gpuComputeAvailable = accelerator is not null;
        string? vendor = adapters.GetDriverVendor();
        string? driverUrl = vendor.GetDriverSupportUrl();
        bool softwareFallback = false;

        string computeStatus;
        string diagnostics;

        if (accelerator is not null)
        {
            computeStatus = $"Аппаратный Direct3D 12 compute активен: {accelerator.Name}";
            diagnostics = accelerator.FailureReason ?? "Пакетная обработка доступна на выделенном или интегрированном GPU.";
        }
        else if (gpuDetected)
        {
            computeStatus = "Видеоустройство обнаружено, но аппаратный Direct3D 12 compute не создан.";
            diagnostics = "Встроенный конвейер использует CPU. Обычно требуется обновить графический драйвер производителя и перезапустить приложение. Простая установка DirectX не гарантирует поддержку D3D12 compute.";
            #if WINDOWS
            softwareFallback = DirectX12GpuColorAccelerator.IsSoftwareFallbackAvailable();

            if (softwareFallback) computeStatus += " Системный WARP доступен только как программный fallback, это не аппаратное ускорение.";
            #endif
        }
        else
        {
            computeStatus = "Совместимый графический адаптер не обнаружен.";
            diagnostics = "Обработка будет выполняться на CPU.";
        }

        ProcessingQuality quality = accelerator is not null && cpu >= 8 && memory >= 12L * gib
            ? ProcessingQuality.Ultra
            : cpu >= 8 && memory >= 8L * gib
                ? ProcessingQuality.High
                : cpu >= 4 && memory >= 4L * gib
                    ? ProcessingQuality.Balanced
                    : ProcessingQuality.Economy;

        long pixelLimit = quality switch
        {
            ProcessingQuality.Ultra => 64_000_000L,
            ProcessingQuality.High => 32_000_000L,
            ProcessingQuality.Balanced => 12_000_000L,
            _ => 4_000_000L
        };

        string platformText = RuntimeInformation.FrameworkDescription + "; " + RuntimeInformation.OSDescription;

        return new HardwareCapabilitiesReport(
            platformText,
            RuntimeInformation.ProcessArchitecture.ToString(),
            cpu,
            memory,
            adapters,
            gpuDetected,
            gpuComputeAvailable,
            accelerator?.Name,
            quality,
            Math.Max(1, cpu - 1),
            pixelLimit,
            diagnostics,
            computeStatus,
            driverUrl,
            vendor,
            softwareFallback);
    }

    private static IReadOnlyList<GpuAdapter> GetDisplayAdapters()
    {
        if (!OperatingSystem.IsWindows()) return [];

        List<GpuAdapter> result = [];

        try
        {
            for (uint index = 0; index < 32; index++)
            {
                DisplayDevice info = new()
                {
                    Cb = Marshal.SizeOf<DisplayDevice>()
                };

                if (!EnumDisplayDevices(null, index, ref info, 0)) break;
                if (string.IsNullOrWhiteSpace(info.DeviceString)) continue;

                result.Add(new GpuAdapter(
                    info.DeviceString.Trim(),
                    info.DeviceId?.Trim() ?? "",
                    (info.StateFlags & 0x4) != 0,
                    (info.StateFlags & 0x1) != 0));
            }
        }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }

        return result
            .GroupBy(adapter => string.IsNullOrWhiteSpace(adapter.DeviceId) ? adapter.Name : adapter.DeviceId, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToArray();
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "EnumDisplayDevicesW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayDevices(string? device, uint deviceNumber, ref DisplayDevice displayDevice, uint flags);
}
