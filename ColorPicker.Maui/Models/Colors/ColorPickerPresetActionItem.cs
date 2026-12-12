using ColorCoreLib.Enums;

namespace ColorPicker.Maui.Models.Colors
{
    /// <summary>
    /// Represents an action tile that applies a named color preset.
    /// </summary>
    /// <param name="AutomationId">Stable automation identifier used by UI tests.</param>
    /// <param name="Description">Accessible description shown to users and assistive technology.</param>
    /// <param name="IconSource">Icon displayed for the preset action.</param>
    /// <param name="Preset">Preset to apply, or null when the tile triggers a non-preset action.</param>
    public sealed record ColorPickerPresetActionItem(string AutomationId, string Description, ImageSource IconSource, ColorPreset? Preset);
}
