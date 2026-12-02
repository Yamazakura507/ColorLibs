using IKP.ThemeLibs.ColorPicker.Resources;
using IKP.ThemeLibs.ColorPicker.Resources.ExtensionResources;
using ResourcesLib.Resolvers;

namespace ColorPicker.Maui.Resources.ExtensionResources
{
    /// <summary>
    /// Shared resolver for semantic ColorPicker image resources.
    /// </summary>
    public static class ColorPickerImages
    {
        /// <summary>
        /// Resolves an image resource by its public key.
        /// </summary>
        public static ImageSource Get(string key)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);

            string file = key switch
            {
                ColorPickerImageKeys.ColorMode => "color_mode.svg",
                ColorPickerImageKeys.GradientMode => "gradient_mode.svg",
                ColorPickerImageKeys.AddStop => "add_stop.svg",
                ColorPickerImageKeys.RemoveStop => "remove_stop.svg",
                ColorPickerImageKeys.Advanced => "sliders.svg",
                ColorPickerImageKeys.Eyedropper => "eyedropper.svg",
                ColorPickerImageKeys.Save => "save.svg",
                ColorPickerImageKeys.Swap => "swap.svg",
                ColorPickerImageKeys.Palette => "palette.svg",
                ColorPickerImageKeys.Repeat => "repeat.svg",
                ColorPickerImageKeys.Reflect => "reflect.svg",
                ColorPickerImageKeys.GradientLinear => "gradient_linear.svg",
                ColorPickerImageKeys.GradientRadial => "gradient_radial.svg",
                ColorPickerImageKeys.GradientConic => "gradient_conic.svg",
                ColorPickerImageKeys.GradientDiamond => "gradient_diamond.svg",
                ColorPickerImageKeys.GradientReflected => "gradient_reflected.svg",
                ColorPickerImageKeys.GradientSpiral => "gradient_spiral.svg",
                ColorPickerImageKeys.InterpolationSrgb => "interpolation_srgb.svg",
                ColorPickerImageKeys.InterpolationLinear => "interpolation_linear.svg",
                ColorPickerImageKeys.InterpolationHsl => "interpolation_hsl.svg",
                ColorPickerImageKeys.InterpolationOklab => "interpolation_oklab.svg",
                ColorPickerImageKeys.HarmonyComplementary => "harmony_complementary.svg",
                ColorPickerImageKeys.HarmonyAnalogous => "harmony_analogous.svg",
                ColorPickerImageKeys.HarmonyTriadic => "harmony_triadic.svg",
                ColorPickerImageKeys.HarmonySplitComplementary => "harmony_split.svg",
                ColorPickerImageKeys.HarmonyTetradic => "harmony_tetradic.svg",
                ColorPickerImageKeys.HarmonyMonochromatic => "harmony_monochromatic.svg",
                ColorPickerImageKeys.PresetWarm => "preset_warm.svg",
                ColorPickerImageKeys.PresetVintage => "preset_vintage.svg",
                ColorPickerImageKeys.PresetNeon => "preset_neon.svg",
                ColorPickerImageKeys.PresetMonochrome => "preset_monochrome.svg",
                ColorPickerImageKeys.PresetInvert => "preset_invert.svg",
                ColorPickerImageKeys.Random => "random.svg",
                ColorPickerImageKeys.GradientApply => "gradient_apply.svg",
                ColorPickerImageKeys.Check => "check.svg",
                _ => throw new KeyNotFoundException($"Неизвестный ресурс изображения ColorPicker: '{key}'.")
            };

            return ImageResourceResolver.Get(key, file, ColorPickerDefaultResourceDictionary.Instance);
        }
    }
}
