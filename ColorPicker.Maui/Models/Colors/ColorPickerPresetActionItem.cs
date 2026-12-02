using ColorCoreLib.Enums;

namespace ColorPicker.Maui.Models.Colors
{
    public sealed record ColorPickerPresetActionItem(string AutomationId, string Description, ImageSource IconSource, ColorPreset? Preset);
}
