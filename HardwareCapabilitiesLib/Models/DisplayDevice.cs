using System.Runtime.InteropServices;

namespace HardwareCapabilitiesLib.Models
{
    /// <summary>
    /// Represents the native Windows display-device structure returned by EnumDisplayDevices.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct DisplayDevice
    {
        /// <summary>
        /// Stores the native display-device structure size required by EnumDisplayDevices.
        /// </summary>
        public int Cb;

        /// <summary>
        /// Stores the GDI device name returned by the Windows display enumeration API.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] 
        public string DeviceName;

        /// <summary>
        /// Stores the human-readable display-device description returned by Windows.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] 
        public string DeviceString;

        /// <summary>
        /// Stores the display-device state flags returned by Windows.
        /// </summary>
        public int StateFlags;

        /// <summary>
        /// Stores the device identifier returned by the Windows display enumeration API.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] 
        public string DeviceId;

        /// <summary>
        /// Stores the registry key associated with the display device.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] 
        public string DeviceKey;
    }
}
