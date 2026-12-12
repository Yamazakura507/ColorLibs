using System.Runtime.InteropServices;

namespace ColorPicker.Maui.Platforms.Windows.Models
{
    /// <summary>
    /// Represents the native data returned by a low-level Windows keyboard hook.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct KeyboardHookData
    {
        /// <summary>
        /// Gets or sets the virtual-key code reported by the low-level keyboard hook.
        /// </summary>
        public uint VirtualKeyCode;
        /// <summary>
        /// Gets or sets the hardware scan code reported by the low-level keyboard hook.
        /// </summary>
        public uint ScanCode;
        /// <summary>
        /// Gets or sets the keyboard hook flags describing the key event.
        /// </summary>
        public uint Flags;
        /// <summary>
        /// Gets or sets the timestamp supplied with the keyboard hook event.
        /// </summary>
        public uint Time;
        /// <summary>
        /// Gets or sets the additional application-defined information supplied by the keyboard hook.
        /// </summary>
        public UIntPtr ExtraInfo;
    }
}
