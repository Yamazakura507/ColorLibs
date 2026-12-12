using ColorPicker.Maui.Interfaces;
using ColorPicker.Maui.Models;

namespace ColorPicker.Maui.Services;

/// <summary>
/// Creates the platform-specific color eyedropper implementation.
/// </summary>
public static class ColorPickerEyedropper
{
    /// <summary>
    /// Creates the screen-color sampling service for the current target platform.
    /// </summary>
    public static IColorPickerEyedropperService Create()
    {
        #if WINDOWS
        return new ColorPicker.Maui.Platforms.Windows.WindowsEyedropperService();
        #elif ANDROID
        return new UnsupportedColorPickerEyedropperService(
            "Глобальная пипетка на Android требует отдельного разрешения MediaProjection. " +
            "В этой версии выбор точки экрана поддерживается в Windows.");
        #else
        return new UnsupportedColorPickerEyedropperService(
            "Пипетка для выбора произвольной точки экрана не реализована на этой платформе.");
        #endif
    }
}
