using ColorCoreLib.Models;
using ColorCoreLib.Services;
using HardwareCapabilitiesLib.Enums;
using HardwareCapabilitiesLib.Interfaces;

namespace HardwareCapabilitiesLib.Services;

/// <summary>
/// Selects a real hardware compute provider for large compatible batches and falls back
/// to the parallel CPU implementation whenever the batch is too small or GPU execution fails.
/// </summary>
public sealed class ColorProcessingPipeline : IDisposable
{
    private const int MinimumGpuBatchSize = 2048;
    private readonly HardwareCapabilitiesService hardware;
    private readonly IReadOnlyList<IColorComputeAccelerator> accelerators;
    private readonly bool ownsHardwareService;

    /// <summary>
    /// Creates a pipeline with automatic Direct3D 12 discovery on Windows.
    /// </summary>
    public ColorProcessingPipeline(
        HardwareCapabilitiesService? hardware = null,
        IEnumerable<IColorComputeAccelerator>? accelerators = null)
    {
        ownsHardwareService = hardware is null && accelerators is null;
        IEnumerable<IColorComputeAccelerator> registered = accelerators ?? hardware?.Accelerators ?? HardwareCapabilitiesService.CreateDefaultAccelerators();
        this.accelerators = registered.Where(accelerator => accelerator.IsAvailable).ToArray();
        this.hardware = hardware ?? new HardwareCapabilitiesService(this.accelerators);
    }

    /// <summary>
    /// Gets the first currently available compute backend.
    /// </summary>
    public ProcessingBackend ActiveBackend => accelerators.Any(accelerator => accelerator.IsAvailable) ? ProcessingBackend.Gpu : ProcessingBackend.Cpu;

    /// <summary>
    /// Releases the internally-created hardware service and its owned compute provider.
    /// Services and accelerators supplied by the caller remain caller-owned.
    /// </summary>
    public void Dispose()
    {
        if (ownsHardwareService) hardware.Dispose();
    }

    /// <summary>
    /// Gets the backend recommended for a specific batch and effect configuration.
    /// </summary>
    public ProcessingBackend GetBackendFor(int colorCount, ColorEffectSettings settings) =>
        colorCount >= MinimumGpuBatchSize &&
        accelerators.Any(accelerator => accelerator.IsAvailable && accelerator.CanProcess(settings)) ? ProcessingBackend.Gpu : ProcessingBackend.Cpu;

    /// <summary>
    /// Applies effects using a supported GPU for sufficiently large batches or parallel CPU fallback.
    /// </summary>
    public async ValueTask<ColorRgba[]> ApplyAsync(
        ReadOnlyMemory<ColorRgba> colors,
        ColorEffectSettings settings,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        cancellationToken.ThrowIfCancellationRequested();

        IColorComputeAccelerator? accelerator = GetBackendFor(colors.Length, settings) == ProcessingBackend.Gpu
            ? accelerators.FirstOrDefault(a => a.IsAvailable && a.CanProcess(settings))
            : null;

        if (accelerator is not null)
        {
            try
            {
                return await accelerator.ApplyAsync(colors, settings, cancellationToken);
            }
            catch (OperationCanceledException) { throw; }
            catch
            {
                // A device can be removed or reset at runtime. CPU fallback keeps the operation reliable.
            }
        }

        ColorRgba[] input = colors.ToArray();
        ColorRgba[] output = new ColorRgba[input.Length];
        int parallelism = hardware.RecommendedParallelism;

        await Task.Run(() => Parallel.For(0, input.Length,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = parallelism,
                CancellationToken = cancellationToken
            },
            index => output[index] = ColorEffects.Apply(input[index], settings)), cancellationToken);

        return output;
    }
}
