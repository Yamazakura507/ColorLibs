using System.Runtime.InteropServices;

namespace ColorPicker.Maui.Platforms.Windows.Models
{
    /// <summary>
    /// Represents the native data returned by a low-level Windows mouse hook.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct MouseHookData
    {
        /// <summary>
        /// Gets or sets the pointer position associated with the low-level mouse event.
        /// </summary>
        public NativePoint Point;
        /// <summary>
        /// Gets or sets the additional mouse-event data, such as the wheel delta.
        /// </summary>
        public uint MouseData;
        /// <summary>
        /// Gets or sets the mouse hook flags describing the event.
        /// </summary>
        public uint Flags;
        /// <summary>
        /// Gets or sets the timestamp supplied with the mouse hook event.
        /// </summary>
        public uint Time;
        /// <summary>
        /// Gets or sets the additional application-defined information supplied by the mouse hook.
        /// </summary>
        public UIntPtr ExtraInfo;
    }
}
