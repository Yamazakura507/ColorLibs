using System.Runtime.InteropServices;

namespace ColorPicker.Maui.Platforms.Windows.Models
{
    /// <summary>
    /// Represents an integer point in Windows screen coordinates.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct NativePoint
    {
        /// <summary>
        /// Gets or sets the horizontal screen coordinate.
        /// </summary>
        public int X;
        /// <summary>
        /// Gets or sets the vertical screen coordinate.
        /// </summary>
        public int Y;
    }
}
