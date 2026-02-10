using System;
using System.Globalization;
using System.Windows.Data;

namespace WatthaqArchiveSystem.Converters
{
    public class OneBasedIndexConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int zeroBasedIndex)
            {
                return zeroBasedIndex + 1;
            }

            return 0;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
