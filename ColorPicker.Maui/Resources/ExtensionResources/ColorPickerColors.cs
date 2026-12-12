using ColorCoreLib.Models;
using ResourcesLib.Extensions;

namespace IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;

/// <summary>
/// Typed access to built-in and application-overridden ColorPicker color resources.
/// Application resources take precedence over the component's default ResourceDictionary.
/// </summary>
public static class ColorPickerColors
{
    /// <summary>
    /// Resolves a MAUI color from application resources or the library defaults.
    /// </summary>
    /// <param name="key">Semantic color resource key.</param>
    /// <returns>The resolved MAUI color.</returns>
    /// <exception cref="KeyNotFoundException">The key does not reference a color resource.</exception>
    public static Color Get(string key) => Get<Color>(key);

    /// <summary>
    /// Retrieves a color-picker resource by key and converts it to the requested type.
    /// </summary>
    public static T Get<T>(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        if (ResourceDictionaryExtensions.TryFindApplicationResource(key, out object? value) && value is T applicationVal) return applicationVal;
        if (ColorPickerDefaultResourceDictionary.Instance.TryFindResource(key, out value) && value is T defaultVal) return defaultVal;

        throw new KeyNotFoundException($"ColorPicker resource '{key}' was not found.");
    }

    /// <summary>
    /// Resolves either the light or dark semantic color according to the active application theme.
    /// </summary>
    /// <param name="lightKey">Resource key used in light theme.</param>
    /// <param name="darkKey">Resource key used in dark theme.</param>
    /// <returns>The color for the currently requested theme.</returns>
    public static Color ForTheme(string lightKey, string darkKey) => Get(Application.Current?.RequestedTheme == AppTheme.Dark ? darkKey : lightKey);

    /// <summary>
    /// Converts a resolved MAUI color to the platform-neutral RGBA model used by ColorCoreLib.
    /// </summary>
    /// <param name="key">Semantic color resource key.</param>
    /// <returns>The resolved RGBA color.</returns>
    public static ColorRgba GetColorRgba(string key)
    {
        Color color = Get(key);

        return new ColorRgba(color.Red, color.Green, color.Blue, color.Alpha);
    }

    /// <summary>
    /// Gets the first colors from the built-in designer palette.
    /// </summary>
    /// <param name="count">Number of palette entries, clamped to 1–16.</param>
    /// <returns>Resolved palette colors in their declared order.</returns>
    public static Color[] GetPalette(int count = 16)
    {
        count = Math.Clamp(count, 1, 16);

        return Enumerable.Range(1, count)
            .Select(index => Get($"ColorPicker.Palette.{index:00}"))
            .ToArray();
    }

    /// <summary>
    /// Gets the built-in palette in ColorCoreLib RGBA form.
    /// </summary>
    /// <param name="count">Number of palette entries, clamped to 1–16.</param>
    /// <returns>Platform-neutral RGBA colors.</returns>
    public static ColorRgba[] GetPaletteRgba(int count = 16) =>
        GetPalette(count).Select(color => new ColorRgba(color.Red, color.Green, color.Blue, color.Alpha)).ToArray();
}
