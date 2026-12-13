using ColorCoreLib.Models;
using System.ComponentModel;
using System.Globalization;

namespace ColorCoreLib.Converters
{
    /// <summary>
    /// Converts hexadecimal color strings into <see cref="ColorRgba"/> values.
    /// </summary>
    public class ColorRgbaTypeConverter : TypeConverter
    {
        /// <summary>
        /// Determines whether the converter supports converting values from the specified source type.
        /// </summary>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
            => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

        /// <summary>
        /// Converts a supported source value into a ColorRgba instance.
        /// </summary>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            if (value is string hex) return ColorRgba.FromHex(hex);

            return base.ConvertFrom(context, culture, value);
        }
    }
}
