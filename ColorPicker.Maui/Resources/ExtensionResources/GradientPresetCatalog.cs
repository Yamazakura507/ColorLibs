using ColorCoreLib.Enums;
using ColorCoreLib.Models;
using CoreGradientStop = ColorCoreLib.Models.GradientStop;

namespace ColorPicker.Maui.Resources.ExtensionResources;

/// <summary>
/// Provides the built-in gradient presets available to the color picker.
/// </summary>
internal static class GradientPresetCatalog
{
    internal static IReadOnlyList<(string Name, ColorGradient Gradient)> CreateDefaults() =>
        new (string Name, ColorGradient Gradient)[]
        {
            ("Закат", new ColorGradient
            {
                Type = GradientType.Linear,
                AngleDegrees = 32,
                Interpolation = ColorInterpolation.Oklab,
                Stops = new CoreGradientStop[]
                {
                    new(0f, ColorRgba.FromHex("#38205F")),
                    new(0.38f, ColorRgba.FromHex("#B23A72")),
                    new(0.72f, ColorRgba.FromHex("#F07845")),
                    new(1f, ColorRgba.FromHex("#FFD479"))
                }
            }),
            ("Океан", new ColorGradient
            {
                Type = GradientType.Radial,
                CenterX = 0.48f, CenterY = 0.46f, Radius = 0.78f,
                Interpolation = ColorInterpolation.Oklab,
                Stops = new CoreGradientStop[]
                {
                    new(0f, ColorRgba.FromHex("#D9F7FF")),
                    new(0.34f, ColorRgba.FromHex("#47B5D1")),
                    new(0.72f, ColorRgba.FromHex("#126782")),
                    new(1f, ColorRgba.FromHex("#092B45"))
                }
            }),
            ("Аврора", new ColorGradient
            {
                Type = GradientType.Conic,
                AngleDegrees = 218, CenterX = 0.5f, CenterY = 0.5f,
                Interpolation = ColorInterpolation.Oklab,
                Stops = new CoreGradientStop[]
                {
                    new(0f, ColorRgba.FromHex("#122B58")),
                    new(0.24f, ColorRgba.FromHex("#35C9A5")),
                    new(0.48f, ColorRgba.FromHex("#93E5AB")),
                    new(0.72f, ColorRgba.FromHex("#8C63C7")),
                    new(1f, ColorRgba.FromHex("#122B58"))
                }
            }),
            ("Лес", new ColorGradient
            {
                Type = GradientType.Diamond,
                CenterX = 0.52f, CenterY = 0.5f, Radius = 0.86f,
                Interpolation = ColorInterpolation.LinearRgb,
                Stops = new CoreGradientStop[]
                {
                    new(0f, ColorRgba.FromHex("#D9ED92")),
                    new(0.42f, ColorRgba.FromHex("#548C52")),
                    new(1f, ColorRgba.FromHex("#173C35"))
                }
            }),
            ("Конфетти", new ColorGradient
            {
                Type = GradientType.Reflected,
                AngleDegrees = 42, Interpolation = ColorInterpolation.Hsl, Reflect = true,
                Stops = new CoreGradientStop[]
                {
                    new(0f, ColorRgba.FromHex("#FF5D8F")),
                    new(0.32f, ColorRgba.FromHex("#FFB86B")),
                    new(0.66f, ColorRgba.FromHex("#8E7CFF")),
                    new(1f, ColorRgba.FromHex("#4EDBD2"))
                }
            }),
            ("Туманность", new ColorGradient
            {
                Type = GradientType.Spiral,
                AngleDegrees = 115, CenterX = 0.46f, CenterY = 0.54f, Radius = 0.9f,
                Interpolation = ColorInterpolation.Oklab,
                Stops = new CoreGradientStop[]
                {
                    new(0f, ColorRgba.FromHex("#F6C8FF")),
                    new(0.28f, ColorRgba.FromHex("#A66CFF")),
                    new(0.62f, ColorRgba.FromHex("#543B9B")),
                    new(1f, ColorRgba.FromHex("#10172F"))
                }
            })
        };
}
