using AsistenDosen.MAUI.Services;
using Microsoft.Maui.Controls;
using System;
using System.Text.Json;
using System.Threading.Tasks;

namespace AsistenDosen.MAUI.ViewsAsistenDosen
{
    public partial class HomePageAsistenDosen : ContentPage
    {
        private readonly UserService _userService;
        private readonly System.Timers.Timer timer;
        private readonly HttpClient httpClient;

        public HomePageAsistenDosen()
        {
            InitializeComponent();
            _userService = new UserService();
            httpClient = new HttpClient();

            // --- Load nama user ---
            string nim = Preferences.Get("NIM", null);
            if (!string.IsNullOrEmpty(nim))
            {
                _ = LoadNamaAsync(nim);
                _ = LoadDashboardAsync(nim);
            }
            else
                welcomeLabel.Text = "Selamat Datang!";

            // --- Timer update tanggal & jam ---
            timer = new System.Timers.Timer(1000);
            timer.Elapsed += Timer_Elapsed;
            timer.Start();
        }


        private async Task LoadNamaAsync(string nim)
        {
            try
            {
                var nama = await _userService.GetNamaByNimAsync(nim);
                welcomeLabel.Text = !string.IsNullOrEmpty(nama) ? $"Selamat Datang, {nama} 👋" : "Selamat Datang!";
            }
            catch (Exception ex)
            {
                welcomeLabel.Text = $"Terjadi kesalahan: {ex.Message}";
            }
        }

        private async Task LoadDashboardAsync(string nim)
        {
            try
            {
                string url = $"https://localhost:44356/api/asistendosen/dashboard/asisten/{nim}";
                var response = await httpClient.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                {
                    reminderLabel.Text = "Gagal load dashboard";
                    return;
                }

                var json = await response.Content.ReadAsStringAsync();
                var doc = JsonDocument.Parse(json);

                var data = doc.RootElement.GetProperty("data");

                int jumlahJadwalHariIni = data.GetProperty("jumlahJadwalHariIni").GetInt32();
                int jumlahPertemuanMingguIni = data.GetProperty("jumlahPertemuanMingguIni").GetInt32();
                string statusPresensiTerakhir = data.GetProperty("statusPresensiTerakhir").GetString();
                string reminderHariIni = data.GetProperty("reminderHariIni").GetString();

                // Update UI di main thread
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    jadwalHariIniLabel.Text = jumlahJadwalHariIni.ToString();
                    pertemuanMingguIniLabel.Text = jumlahPertemuanMingguIni.ToString();
                    statusPresensiLabel.Text = statusPresensiTerakhir;
                    reminderLabel.Text = reminderHariIni;
                });
            }
            catch (Exception ex)
            {
                reminderLabel.Text = $"Terjadi kesalahan: {ex.Message}";
            }
        }

        private void Timer_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                tanggalLabel.Text = DateTime.Now.ToString("dddd, dd MMMM yyyy");
                jamLabel.Text = DateTime.Now.ToString("HH:mm:ss");
            });
        }

        #region Navigasi Tombol
        private async void OnJadwalClicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new JadwalMengajar());
        }

        private async void OnPresensiClicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new PresensiPage());
        }

        private async void OnRekapClicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new Rekapitulasi());
        }
        #endregion

        protected override void OnAppearing()
        {
            base.OnAppearing();
            timer.Start();

            string nim = Preferences.Get("NIM", null);
            if (!string.IsNullOrEmpty(nim))
                _ = LoadDashboardAsync(nim);
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
        }
    }
}
