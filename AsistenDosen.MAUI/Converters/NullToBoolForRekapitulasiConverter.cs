using System;
using System.Globalization;
using Microsoft.Maui.Controls;

namespace AsistenDosen.MAUI.Converters
{
    public class NullToBoolForRekapitulasiConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var text = value?.ToString();
            System.Diagnostics.Debug.WriteLine($"[DEBUG] Rekapitulasi.KeteranganKP value = '{text}'");

            // True hanya kalau ADA isi (bukan null/kosong)
            return !string.IsNullOrWhiteSpace(text);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
