using System.Runtime.InteropServices;
using ColorCoreLib.Models;
using ComputeSharp;
using HardwareCapabilitiesLib.Interfaces;

namespace HardwareCapabilitiesLib.Backends;

/// <summary>
/// Real Direct3D 12 compute backend powered by ComputeSharp.
/// It never treats WARP/software rendering as hardware acceleration.
/// </summary>
public sealed class DirectX12GpuColorAccelerator : IColorComputeAccelerator, IDisposable
{
    private readonly GraphicsDevice device;
    private readonly object sync = new();
    private volatile bool available = true;
    private string? failureReason;
    private bool disposed;

    private DirectX12GpuColorAccelerator(GraphicsDevice device)
    {
        this.device = device;
    }

    /// <inheritdoc />
    public string Name => $"{device.Name} · Direct3D 12 / ComputeSharp";

    /// <inheritdoc />
    public bool IsAvailable => available && !disposed && device.IsHardwareAccelerated;

    /// <inheritdoc />
    public string? FailureReason => failureReason;

    /// <summary>
    /// Attempts to create the first adapter that ComputeSharp reports as hardware accelerated
    /// and that successfully supports its minimum Direct3D 12 compute feature level.
    /// </summary>
    public static DirectX12GpuColorAccelerator? TryCreate()
    {
        if (!OperatingSystem.IsWindows()) return null;

        try
        {
            GraphicsDevice? selected = null;

            foreach (GraphicsDevice candidate in GraphicsDevice.QueryDevices(static info => info.IsHardwareAccelerated))
            {
                if (candidate.IsHardwareAccelerated && selected is null) selected = candidate;
                else candidate.Dispose();
            }

            return selected is null ? null : new DirectX12GpuColorAccelerator(selected);
        }
        catch (Exception exception) when (
            exception is NotSupportedException or InvalidOperationException or
            DllNotFoundException or EntryPointNotFoundException or
            BadImageFormatException or COMException)
        {
            return null;
        }
    }

    /// <summary>
    /// Checks whether Direct3D can create its default device and whether that device is
    /// a software fallback. The returned state is diagnostic only and is never registered
    /// as a hardware accelerator.
    /// </summary>
    public static bool IsSoftwareFallbackAvailable()
    {
        if (!OperatingSystem.IsWindows()) return false;

        try
        {
            using GraphicsDevice fallback = GraphicsDevice.GetDefault();

            return !fallback.IsHardwareAccelerated;
        }
        catch
        {
            return false;
        }
    }

    /// <inheritdoc />
    public bool CanProcess(ColorEffectSettings settings) => IsAvailable;

    /// <inheritdoc />
    public async ValueTask<ColorRgba[]> ApplyAsync(
        ReadOnlyMemory<ColorRgba> colors,
        ColorEffectSettings settings,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ObjectDisposedException.ThrowIf(disposed, this);
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsAvailable) throw new InvalidOperationException(FailureReason ?? "Direct3D 12 hardware compute is unavailable.");
        if (colors.IsEmpty) return [];

        try
        {
            return await Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();

                lock (sync)
                {
                    ObjectDisposedException.ThrowIf(disposed, this);

                    if (!IsAvailable) throw new InvalidOperationException("The Direct3D 12 device is no longer available.");

                    ReadOnlySpan<ColorRgba> input = colors.Span;
                    Float4[] transfer = new Float4[input.Length];
                    Float4[] output = new Float4[input.Length];

                    for (int index = 0; index < input.Length; index++)
                    {
                        ColorRgba color = input[index];
                        transfer[index] = new Float4(color.R, color.G, color.B, color.A);
                    }

                    using ReadWriteBuffer<Float4> buffer = device.AllocateReadWriteBuffer(transfer);

                    ColorRgba colorize = settings.Colorize ?? ColorRgba.Transparent;
                    ApplyColorEffectsShader shader = new (
                        buffer,
                        settings.Brightness, settings.Contrast,
                        settings.Saturation, settings.Vibrance, settings.HueRotationDegrees,
                        settings.Gamma, settings.Exposure, settings.Temperature, settings.Tint,
                        settings.Opacity, settings.SepiaAmount, settings.GrayscaleAmount,
                        settings.InvertAmount, settings.PosterizeLevels, settings.Threshold,
                        settings.Colorize is not null,
                        new Float3(colorize.R, colorize.G, colorize.B),
                        settings.ColorizeAmount,
                        settings.RedFromRed, settings.RedFromGreen, settings.RedFromBlue,
                        settings.GreenFromRed, settings.GreenFromGreen, settings.GreenFromBlue,
                        settings.BlueFromRed, settings.BlueFromGreen, settings.BlueFromBlue);

                    device.For(buffer.Length, shader);

                    cancellationToken.ThrowIfCancellationRequested();

                    buffer.CopyTo(output);

                    ColorRgba[] result = new ColorRgba[output.Length];

                    for (int index = 0; index < output.Length; index++)
                    {
                        Float4 color = output[index];
                        result[index] = new ColorRgba(color.X, color.Y, color.Z, color.W);
                    }

                    return result;
                }
            }, cancellationToken);
        }
        catch (OperationCanceledException) 
        { 
            throw; 
        }
        catch (Exception exception)
        {
            failureReason = $"Direct3D 12 compute был отключён после ошибки устройства: {exception.Message}";
            available = false;

            throw;
        }
    }

    /// <summary>
    /// Releases the Direct3D device and its underlying native resources.
    /// </summary>
    public void Dispose()
    {
        if (disposed) return;

        lock (sync)
        {
            if (disposed) return;

            disposed = true;
            available = false;

            device.Dispose();
        }
    }
}
