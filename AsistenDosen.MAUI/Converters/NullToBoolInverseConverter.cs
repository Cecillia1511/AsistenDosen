using System;
using System.Globalization;
using Microsoft.Maui.Controls;

namespace AsistenDosen.MAUI.Converters
{
    public class NullToBoolInverseConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // True kalau ADA isi (bukan null/kosong)
            System.Diagnostics.Debug.WriteLine($"[DEBUG] KeteranganKP value = {value}");
            return !(value == null || string.IsNullOrWhiteSpace(value.ToString()));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
