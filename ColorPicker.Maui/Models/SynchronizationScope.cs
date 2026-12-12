using IKP.ThemeLibs.ColorPicker.Controls;

namespace ColorPicker.Maui.Models
{
    /// <summary>
    /// Temporarily records and restores the color picker synchronization state.
    /// </summary>
    internal readonly struct SynchronizationScope : IDisposable
    {
        private readonly ColorPickerView owner;
        private readonly bool previousState;

        public SynchronizationScope(ColorPickerView owner)
        {
            this.owner = owner;
            previousState = owner.isSynchronizing;
            owner.isSynchronizing = true;
        }

        /// <summary>
        /// Restores the synchronization state that was active before this scope was created.
        /// </summary>
        public void Dispose() => owner.isSynchronizing = previousState;
    }
}
