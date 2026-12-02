using System.Numerics;

namespace ColorAnalysisLib.Extensions
{
    internal static class Fft
    {
        public static void Transform(this Complex[] data)
        {
            int n = data.Length;

            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;

                for (; (j & bit) != 0; bit >>= 1) j ^= bit;

                j ^= bit;

                if (i < j) (data[i], data[j]) = (data[j], data[i]);
            }

            for (var length = 2; length <= n; length <<= 1)
            {
                double angle = -2 * Math.PI / length;
                Complex root = Complex.FromPolarCoordinates(1, angle);

                for (int start = 0; start < n; start += length)
                {
                    Complex factor = Complex.One;

                    for (int j = 0; j < length / 2; j++)
                    {
                        Complex even = data[start + j];
                        Complex odd = data[start + j + length / 2] * factor;
                        data[start + j] = even + odd;
                        data[start + j + length / 2] = even - odd;
                        factor *= root;
                    }
                }
            }
        }
    }
}
