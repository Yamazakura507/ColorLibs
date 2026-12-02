using System.Runtime.InteropServices;

namespace ColorPicker.Maui.Platforms.Windows.Models
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct MouseHookData
    {
        public NativePoint Point;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInfo;
    }
}
