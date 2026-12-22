using System;
using System.Globalization;
using System.Windows.Data;

namespace CurrentDataProcessing.Converters
{
    public sealed class EnumEqualsConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Equals(value, parameter);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is bool isChecked && isChecked
                ? parameter
                : Binding.DoNothing;
        }
    }
}
