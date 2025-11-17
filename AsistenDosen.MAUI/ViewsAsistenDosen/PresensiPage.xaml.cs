using System;
using Microsoft.Maui.Controls;

namespace AsistenDosen.MAUI.ViewsAsistenDosen
{
    public partial class PresensiPage : ContentPage
    {
        private readonly IDispatcherTimer _timer;

        public PresensiPage()
        {
            InitializeComponent();

            // Set tanggal sekarang (pakai format lokal Indonesia)
            var culture = new System.Globalization.CultureInfo("id-ID");
            TanggalLabel.Text = DateTime.Now.ToString("dddd, dd MMMM yyyy", culture);

            // Buat timer untuk jam real-time
            _timer = Application.Current.Dispatcher.CreateTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += (s, e) =>
            {
                JamLabel.Text = DateTime.Now.ToString("HH:mm:ss");
            };
            _timer.Start();
        }

        private async void OnCheckInClicked(object sender, EventArgs e)
        {
            // Navigasi ke halaman Check-In
            await Navigation.PushAsync(new CheckInPage());
        }

        private async void OnCheckOutClicked(object sender, EventArgs e)
        {
            // Navigasi ke halaman Check-Out
            await Navigation.PushAsync(new CheckOutPage());
        }
    }
}
