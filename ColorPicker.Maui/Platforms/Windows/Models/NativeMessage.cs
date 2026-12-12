using System.Runtime.InteropServices;

namespace ColorPicker.Maui.Platforms.Windows.Models
{
    /// <summary>
    /// Represents the Windows message structure used by native input and window hooks.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeMessage
    {
        /// <summary>
        /// Gets or sets the window handle that receives the native message.
        /// </summary>
        public IntPtr Window;
        /// <summary>
        /// Gets or sets the native Windows message identifier.
        /// </summary>
        public uint Message;
        /// <summary>
        /// Gets or sets the WPARAM value supplied with the native message.
        /// </summary>
        public UIntPtr WParam;
        /// <summary>
        /// Gets or sets the LPARAM value supplied with the native message.
        /// </summary>
        public IntPtr LParam;
        /// <summary>
        /// Gets or sets the time at which the native message was posted.
        /// </summary>
        public uint Time;
        /// <summary>
        /// Gets or sets the screen coordinates associated with the native message.
        /// </summary>
        public NativePoint Point;
    }
}
