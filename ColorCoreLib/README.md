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

## Gradient normalization contract

Call `ColorGradient.Normalize()` at input/import boundaries before repeated sampling when the incoming stop collection is not already normalized.

The method returns a new immutable gradient and:
- orders stops by offset and clamps offsets to the inclusive range 0–1;
- for an empty stop list, creates a black-to-white gradient at offsets 0 and 1;
- for one stop, preserves its clamped offset and color, then adds a missing endpoint at 0 and/or 1 using that color. A stop at an interior offset therefore becomes three stops;
- for multiple stops, adds a missing endpoint by extending the nearest endpoint color;
- clamps `CenterX` and `CenterY` and ensures a positive radius.

`Sample` and `SampleAt` do not normalize on every call. They are designed for allocation-free per-pixel sampling, so normalize once at the import or mutation boundary rather than inside a render loop.
