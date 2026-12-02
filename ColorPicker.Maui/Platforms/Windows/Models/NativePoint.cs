using System.Runtime.InteropServices;

namespace ColorPicker.Maui.Platforms.Windows.Models
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct NativePoint
    {
        public int X;
        public int Y;
    }
}
