using AsistenDosen.MAUI.ViewModels;
using Microsoft.Maui.Storage;
using System;
using System.Diagnostics;

namespace AsistenDosen.MAUI.ViewsAsistenDosen
{
    public partial class JadwalMengajar : ContentPage
    {
        private readonly JadwalMengajarViewModel _viewModel;

        public JadwalMengajar()
        {
            InitializeComponent();
            _viewModel = new JadwalMengajarViewModel();
            BindingContext = _viewModel;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            try
            {
                string nim = Preferences.Get("NIM", null);
                string nama = Preferences.Get("nama", null);

                if (!string.IsNullOrEmpty(nim))
                {
                    Debug.WriteLine($"[JadwalMengajar] Login terdeteksi: {nama} ({nim})");
                    Debug.WriteLine($"[CEK PREFS] Nama = {nama ?? "null"}, NIM = {nim ?? "null"}");
                    await _viewModel.InitializeAsync(nama, nim);
                }
                else
                {
                    Debug.WriteLine("[JadwalMengajar] ⚠️ Tidak ada data NIM di Preferences!");
                    await DisplayAlert("Error", "Data login tidak ditemukan. Silakan login ulang.", "OK");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[JadwalMengajar] ❌ Error: {ex.Message}");
            }
        }
    }
}
