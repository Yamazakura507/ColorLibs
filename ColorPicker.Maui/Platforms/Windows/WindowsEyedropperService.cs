using System.ComponentModel;
using System.Runtime.InteropServices;
using ColorCoreLib.Models;
using ColorPicker.Maui.Interfaces;
using ColorPicker.Maui.Platforms.Windows.Models;

namespace ColorPicker.Maui.Platforms.Windows;

/// <summary>
/// Windows desktop eyedropper. It installs temporary low-level mouse and keyboard hooks,
/// samples the desktop pixel at the next left click and treats Escape as cancellation.
/// The click is swallowed so it does not activate the window underneath the selected point.
/// </summary>
internal sealed class WindowsEyedropperService : IColorPickerEyedropperService
{
    private const int WhMouseLl = 14;
    private const int WhKeyboardLl = 13;
    private const uint WmLeftButtonDown = 0x0201;
    private const uint WmKeyDown = 0x0100;
    private const uint WmSysKeyDown = 0x0104;
    private const uint WmQuit = 0x0012;
    private const uint VkEscape = 0x1B;
    private const uint PmNoRemove = 0x0000;
    private const uint InvalidColor = 0xFFFFFFFF;

    /// <inheritdoc />
    public bool IsSupported => OperatingSystem.IsWindows();

    /// <inheritdoc />
    public string? UnsupportedReason => null;

    private delegate IntPtr HookProcedure(int code, IntPtr wParam, IntPtr lParam);

    /// <inheritdoc />
    public Task<ColorRgba?> PickColorAsync(CancellationToken cancellationToken = default)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("The desktop eyedropper is available only on Windows.");

        cancellationToken.ThrowIfCancellationRequested();

        TaskCompletionSource<ColorRgba?> completion = new (TaskCreationOptions.RunContinuationsAsynchronously);
        Thread thread = new (() => RunMessageLoop(completion, cancellationToken))
        {
            IsBackground = true,
            Name = "ColorPicker desktop eyedropper"
        };

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();

        return completion.Task;
    }

    private static void RunMessageLoop(TaskCompletionSource<ColorRgba?> completion, CancellationToken cancellationToken)
    {
        IntPtr mouseHook = IntPtr.Zero;
        IntPtr keyboardHook = IntPtr.Zero;
        HookProcedure? mouseProcedure = null;
        HookProcedure? keyboardProcedure = null;
        uint threadId = GetCurrentThreadId();
        int completionState = 0;

        try
        {
            PeekMessage(out _, IntPtr.Zero, 0, 0, PmNoRemove);

            IntPtr module = GetModuleHandle(null);

            if (module == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(), "Не удалось получить модуль приложения для пипетки.");

            mouseProcedure = (code, message, data) =>
            {
                if (code >= 0 && unchecked((uint)message.ToInt64()) == WmLeftButtonDown)
                {
                    if (Interlocked.CompareExchange(ref completionState, 1, 0) == 0)
                    {
                        try
                        {
                            MouseHookData click = Marshal.PtrToStructure<MouseHookData>(data);

                            completion.TrySetResult(ReadScreenPixel(click.Point.X, click.Point.Y));
                        }
                        catch (Exception exception)
                        {
                            completion.TrySetException(exception);
                        }

                        PostThreadMessage(threadId, WmQuit, UIntPtr.Zero, IntPtr.Zero);
                    }

                    return new IntPtr(1);
                }

                return CallNextHookEx(mouseHook, code, message, data);
            };

            keyboardProcedure = (code, message, data) =>
            {
                uint messageCode = unchecked((uint)message.ToInt64());

                if (code >= 0 && messageCode is WmKeyDown or WmSysKeyDown)
                {
                    KeyboardHookData key = Marshal.PtrToStructure<KeyboardHookData>(data);

                    if (key.VirtualKeyCode == VkEscape && Interlocked.CompareExchange(ref completionState, 1, 0) == 0)
                    {
                        completion.TrySetResult(null);

                        PostThreadMessage(threadId, WmQuit, UIntPtr.Zero, IntPtr.Zero);

                        return new IntPtr(1);
                    }
                }

                return CallNextHookEx(keyboardHook, code, message, data);
            };

            mouseHook = SetWindowsHookEx(WhMouseLl, mouseProcedure, module, 0);

            if (mouseHook == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(), "Не удалось включить перехват щелчка мыши для пипетки.");

            keyboardHook = SetWindowsHookEx(WhKeyboardLl, keyboardProcedure, module, 0);

            if (keyboardHook == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(), "Не удалось включить клавиатурную отмену пипетки.");

            using CancellationTokenRegistration registration = cancellationToken.Register(() =>
            {
                if (Interlocked.CompareExchange(ref completionState, 1, 0) == 0)
                {
                    completion.TrySetCanceled(cancellationToken);

                    PostThreadMessage(threadId, WmQuit, UIntPtr.Zero, IntPtr.Zero);
                }
            });

            while (true)
            {
                int result = GetMessage(out var message, IntPtr.Zero, 0, 0);

                if (result == 0) break;
                if (result < 0) throw new Win32Exception(Marshal.GetLastWin32Error(), "Ошибка цикла сообщений пипетки.");

                TranslateMessage(ref message);
                DispatchMessage(ref message);
            }

            if (!completion.Task.IsCompleted) completion.TrySetResult(null);
        }
        catch (Exception exception)
        {
            completion.TrySetException(exception);
        }
        finally
        {
            if (keyboardHook != IntPtr.Zero) UnhookWindowsHookEx(keyboardHook);
            if (mouseHook != IntPtr.Zero) UnhookWindowsHookEx(mouseHook);

            GC.KeepAlive(mouseProcedure);
            GC.KeepAlive(keyboardProcedure);
        }
    }

    private static ColorRgba ReadScreenPixel(int x, int y)
    {
        IntPtr screenDc = GetDC(IntPtr.Zero);

        if (screenDc == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(), "Не удалось получить контекст рабочего стола.");

        try
        {
            uint pixel = GetPixel(screenDc, x, y);

            if (pixel == InvalidColor) throw new Win32Exception(Marshal.GetLastWin32Error(), $"Не удалось прочитать цвет точки экрана ({x}, {y}).");

            // COLORREF is 0x00BBGGRR.
            byte red = (byte)(pixel & 0xFF);
            byte green = (byte)((pixel >> 8) & 0xFF);
            byte blue = (byte)((pixel >> 16) & 0xFF);

            return ColorRgba.FromBytes(red, green, blue);
        }
        finally
        {
            ReleaseDC(IntPtr.Zero, screenDc);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int hookType, HookProcedure callback, IntPtr module, uint threadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetMessage(out NativeMessage message, IntPtr window, uint minimum, uint maximum);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool TranslateMessage(ref NativeMessage message);

    [DllImport("user32.dll")]
    private static extern IntPtr DispatchMessage(ref NativeMessage message);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PeekMessage(out NativeMessage message, IntPtr window, uint minimum, uint maximum, uint remove);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostThreadMessage(uint threadId, uint message, UIntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetDC(IntPtr window);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int ReleaseDC(IntPtr window, IntPtr deviceContext);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern uint GetPixel(IntPtr deviceContext, int x, int y);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? moduleName);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();
}
