using IKP.ThemeLibs.ColorPicker.Controls;

namespace ColorPicker.Maui.Models
{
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

        public void Dispose() => owner.isSynchronizing = previousState;
    }
}
