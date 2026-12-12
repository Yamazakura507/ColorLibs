using System.ComponentModel;

namespace ColorPicker.Maui.Models.Abstract
{
    /// <summary>
    /// Represents observable picker item data used by the library.
    /// </summary>
    public abstract class ObservablePickerItem : INotifyPropertyChanged
    {
        /// <summary>
        /// Occurs when property changed changes or is raised.
        /// </summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// Assigns a value to a backing field and raises PropertyChanged only when the value changes.
        /// </summary>
        protected bool SetProperty<T>(ref T field, T value, string propertyName)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;

            field = value;

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

            return true;
        }
    }
}
