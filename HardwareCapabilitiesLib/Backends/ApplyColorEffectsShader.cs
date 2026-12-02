using ComputeSharp;

namespace HardwareCapabilitiesLib.Backends
{
    /// <summary>
    /// Per-pixel shader implementing the ColorCoreLib color-effect pipeline.
    /// All settings are passed as shader constants and one color is processed per invocation.
    /// </summary>
    [ThreadGroupSize(DefaultThreadGroupSizes.X)]
    [GeneratedComputeShaderDescriptor]
    internal readonly partial struct ApplyColorEffectsShader(
        ReadWriteBuffer<Float4> colors,
        float brightness,
        float contrast,
        float saturation,
        float vibrance,
        float hueRotation,
        float gamma,
        float exposure,
        float temperature,
        float tint,
        float opacity,
        float sepiaAmount,
        float grayscaleAmount,
        float invertAmount,
        float posterizeLevels,
        float threshold,
        bool hasColorize,
        Float3 colorize,
        float colorizeAmount,
        float redFromRed,
        float redFromGreen,
        float redFromBlue,
        float greenFromRed,
        float greenFromGreen,
        float greenFromBlue,
        float blueFromRed,
        float blueFromGreen,
        float blueFromBlue) : IComputeShader
    {
        /// <inheritdoc />
        public void Execute()
        {
            Float4 source = colors[ThreadIds.X];
            float r = source.X;
            float g = source.Y;
            float b = source.Z;
            float a = source.W;

            if (hueRotation != 0)
            {
                Float3 hsv = RgbToHsv(r, g, b);
                Float3 rotated = HsvToRgb(hsv.X + hueRotation, hsv.Y, hsv.Z);
                r = Hlsl.Saturate(rotated.X);
                g = Hlsl.Saturate(rotated.Y);
                b = Hlsl.Saturate(rotated.Z);
            }

            if (saturation != 1 || vibrance != 0)
            {
                Float3 hsl = RgbToHsl(r, g, b);
                float vibranceFactor = 1 + vibrance * (1 - hsl.Y);
                Float3 saturated = HslToRgb(hsl.X, Hlsl.Saturate(hsl.Y * saturation * vibranceFactor), hsl.Z);
                r = Hlsl.Saturate(saturated.X);
                g = Hlsl.Saturate(saturated.Y);
                b = Hlsl.Saturate(saturated.Z);
            }

            float exposureFactor = Hlsl.Pow(2, exposure);
            r = (r * exposureFactor + brightness - 0.5f) * contrast + 0.5f;
            g = (g * exposureFactor + brightness - 0.5f) * contrast + 0.5f;
            b = (b * exposureFactor + brightness - 0.5f) * contrast + 0.5f;

            r += temperature * 0.18f - tint * 0.06f;
            g += tint * 0.10f;
            b -= temperature * 0.18f + tint * 0.06f;

            float rr = r * redFromRed + g * redFromGreen + b * redFromBlue;
            float gg = r * greenFromRed + g * greenFromGreen + b * greenFromBlue;
            float bb = r * blueFromRed + g * blueFromGreen + b * blueFromBlue;
            r = rr;
            g = gg;
            b = bb;

            float safeGamma = Hlsl.Min(10, Hlsl.Max(0.01f, gamma));
            r = Hlsl.Pow(Hlsl.Max(0, r), 1 / safeGamma);
            g = Hlsl.Pow(Hlsl.Max(0, g), 1 / safeGamma);
            b = Hlsl.Pow(Hlsl.Max(0, b), 1 / safeGamma);
            r = Hlsl.Saturate(r);
            g = Hlsl.Saturate(g);
            b = Hlsl.Saturate(b);

            float grayAmount = Hlsl.Saturate(grayscaleAmount);

            if (grayAmount > 0)
            {
                float linearR = Linearize(r);
                float linearG = Linearize(g);
                float linearB = Linearize(b);
                float gray = Hlsl.Dot(new Float3(linearR, linearG, linearB), new Float3(0.2126f, 0.7152f, 0.0722f));
                r = Hlsl.Saturate(r + (gray - r) * grayAmount);
                g = Hlsl.Saturate(g + (gray - g) * grayAmount);
                b = Hlsl.Saturate(b + (gray - b) * grayAmount);
            }

            float safeSepiaAmount = Hlsl.Saturate(sepiaAmount);

            if (safeSepiaAmount > 0)
            {
                float sepiaR = Hlsl.Saturate(0.393f * r + 0.769f * g + 0.189f * b);
                float sepiaG = Hlsl.Saturate(0.349f * r + 0.686f * g + 0.168f * b);
                float sepiaB = Hlsl.Saturate(0.272f * r + 0.534f * g + 0.131f * b);
                r = Hlsl.Saturate(r + (sepiaR - r) * safeSepiaAmount);
                g = Hlsl.Saturate(g + (sepiaG - g) * safeSepiaAmount);
                b = Hlsl.Saturate(b + (sepiaB - b) * safeSepiaAmount);
            }

            if (hasColorize)
            {
                float safeColorizeAmount = Hlsl.Saturate(colorizeAmount);
                r = Hlsl.Saturate(r + (colorize.X - r) * safeColorizeAmount);
                g = Hlsl.Saturate(g + (colorize.Y - g) * safeColorizeAmount);
                b = Hlsl.Saturate(b + (colorize.Z - b) * safeColorizeAmount);
            }

            float safeInvertAmount = Hlsl.Saturate(invertAmount);

            if (safeInvertAmount > 0)
            {
                r = Hlsl.Saturate(r + (1 - 2 * r) * safeInvertAmount);
                g = Hlsl.Saturate(g + (1 - 2 * g) * safeInvertAmount);
                b = Hlsl.Saturate(b + (1 - 2 * b) * safeInvertAmount);
            }

            if (posterizeLevels >= 2)
            {
                float levels = Hlsl.Min(256, Hlsl.Max(2, Hlsl.Floor(posterizeLevels + 0.5f)));
                r = Hlsl.Floor(r * (levels - 1) + 0.5f) / (levels - 1);
                g = Hlsl.Floor(g * (levels - 1) + 0.5f) / (levels - 1);
                b = Hlsl.Floor(b * (levels - 1) + 0.5f) / (levels - 1);
            }

            if (threshold >= 0)
            {
                float linearR = Linearize(r);
                float linearG = Linearize(g);
                float linearB = Linearize(b);
                float luminance = Hlsl.Dot(new Float3(linearR, linearG, linearB), new Float3(0.2126f, 0.7152f, 0.0722f));
                float binary = luminance >= threshold ? 1 : 0;
                r = binary;
                g = binary;
                b = binary;
            }

            colors[ThreadIds.X] = new Float4(Hlsl.Saturate(r), Hlsl.Saturate(g), Hlsl.Saturate(b), Hlsl.Saturate(a * opacity));
        }

        private static float Linearize(float value) => value <= 0.04045f ? value / 12.92f : Hlsl.Pow((value + 0.055f) / 1.055f, 2.4f);

        private static Float3 RgbToHsv(float r, float g, float b)
        {
            float maximum = Hlsl.Max(r, Hlsl.Max(g, b));
            float minimum = Hlsl.Min(r, Hlsl.Min(g, b));
            float delta = maximum - minimum;
            float hue = 0;

            if (delta > 0)
            {
                if (maximum == r) hue = 60 * (((g - b) / delta) % 6);
                else if (maximum == g) hue = 60 * ((b - r) / delta + 2);
                else hue = 60 * ((r - g) / delta + 4);
            }
            if (hue < 0) hue += 360;

            return new Float3(hue, maximum <= 0 ? 0 : delta / maximum, maximum);
        }

        private static Float3 HsvToRgb(float hue, float saturation, float value)
        {
            hue = ((hue % 360) + 360) % 360;
            float chroma = value * saturation;
            float segment = hue / 60;
            float x = chroma * (1 - Hlsl.Abs((segment % 2) - 1));
            float r = 0, g = 0, b = 0;

            if (segment < 1) 
            { 
                r = chroma; 
                g = x; 
            }
            else if (segment < 2) 
            { 
                r = x; 
                g = chroma; 
            }
            else if (segment < 3) 
            { 
                g = chroma; 
                b = x; 
            }
            else if (segment < 4) 
            { 
                g = x; 
                b = chroma; 
            }
            else if (segment < 5) 
            { 
                r = x; 
                b = chroma; 
            }
            else 
            { 
                r = chroma; 
                b = x; 
            }

            float m = value - chroma;

            return new Float3(r + m, g + m, b + m);
        }

        private static Float3 RgbToHsl(float r, float g, float b)
        {
            float maximum = Hlsl.Max(r, Hlsl.Max(g, b));
            float minimum = Hlsl.Min(r, Hlsl.Min(g, b));
            float delta = maximum - minimum;
            float lightness = (maximum + minimum) * 0.5f;
            float saturation = delta == 0 ? 0 : delta / (1 - Hlsl.Abs(2 * lightness - 1));
            float hue = 0;

            if (delta > 0)
            {
                if (maximum == r) hue = 60 * (((g - b) / delta) % 6);
                else if (maximum == g) hue = 60 * ((b - r) / delta + 2);
                else hue = 60 * ((r - g) / delta + 4);
            }
            if (hue < 0) hue += 360;

            return new Float3(hue, saturation, lightness);
        }

        private static Float3 HslToRgb(float hue, float saturation, float lightness)
        {
            hue = ((hue % 360) + 360) % 360;
            float chroma = (1 - Hlsl.Abs(2 * lightness - 1)) * saturation;
            float segment = hue / 60;
            float x = chroma * (1 - Hlsl.Abs((segment % 2) - 1));
            float r = 0, g = 0, b = 0;

            if (segment < 1) 
            { 
                r = chroma; 
                g = x; 
            }
            else if (segment < 2) 
            { 
                r = x; 
                g = chroma; 
            }
            else if (segment < 3) 
            { 
                g = chroma; 
                b = x; 
            }
            else if (segment < 4) 
            { 
                g = x; 
                b = chroma; 
            }
            else if (segment < 5) 
            { 
                r = x; 
                b = chroma; 
            }
            else 
            { 
                r = chroma; 
                b = x; 
            }

            float m = lightness - chroma * 0.5f;

            return new Float3(r + m, g + m, b + m);
        }
    }
}
