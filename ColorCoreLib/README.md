# ColorCoreLib

Platform-neutral color primitives and algorithms for .NET 10.

- RGBA float channels with HEX, HSV and HSL conversion.
- Designer harmony generation through `ColorHarmonyExtensions.GetHarmony`: complementary, analogous, triadic, split-complementary, tetradic and monochromatic palettes.
- `ColorComplementaryExtensions` for hue-wheel complement, RGB negative, triadic colors and complementary gradients.
- Contrast ratio and contrast correction.
- Linear/sRGB/HSL/OKLab interpolation.
- Linear, radial, conic, diamond, reflected and spiral gradient sampling.
- Brightness, contrast, hue, saturation, vibrance, exposure, gamma, temperature, tint, sepia, grayscale, invert, posterize, threshold, colorize and channel-matrix effects.
- Normal/multiply/screen/overlay/soft-light/hard-light/darken/lighten/add/subtract/difference/exclusion/burn/dodge blend modes.
- Random color and harmonious random-gradient generators with constraints.

For performance, call `Normalize()` at input/import boundaries before sampling a gradient repeatedly. `Sample`/`SampleAt` are designed for allocation-free per-pixel sampling.