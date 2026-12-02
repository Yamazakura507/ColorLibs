using System.Runtime.InteropServices;

namespace HardwareCapabilitiesLib.Models
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct DisplayDevice
    {
        public int Cb;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] 
        public string DeviceName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] 
        public string DeviceString;

        public int StateFlags;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] 
        public string DeviceId;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] 
        public string DeviceKey;
    }
}
