using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace AsistenDosen.MAUI.ViewsAsistenDosen
{
    public partial class CheckOutPage : ContentPage
    {
        private readonly string _baseUrl = "https://localhost:44356/api";
        private string _nim = string.Empty;
        private List<JadwalAsdosDto> _jadwalList = new();

        public CheckOutPage()
        {
            InitializeComponent();
            LoadTanggalWaktu();
            _ = LoadUserSessionAsync();
        }

        private void LoadTanggalWaktu()
        {
            lblTanggal.Text = $"Tanggal: {DateTime.Now:dddd, dd MMMM yyyy}";
            lblWaktu.Text = $"Waktu: {DateTime.Now:HH:mm:ss}";
        }

        private async Task LoadUserSessionAsync()
        {
            try
            {
                _nim = Preferences.Get("NIM", string.Empty);
                System.Diagnostics.Debug.WriteLine($"[DEBUG] NIM saat ini: {_nim}");

                if (string.IsNullOrEmpty(_nim))
                {
                    await DisplayAlert("Error", "NIM tidak ditemukan di session login.", "OK");
                    await Navigation.PopAsync();
                    return;
                }

                await LoadApprovedJadwal();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Gagal memuat sesi login: {ex.Message}", "OK");
            }
        }

        private async Task LoadApprovedJadwal()
        {
            try
            {
                using var client = new HttpClient();
                var response = await client.GetAsync($"{_baseUrl}/asistendosen/approved-jadwal/{_nim}");

                if (!response.IsSuccessStatusCode)
                {
                    await DisplayAlert("Gagal", "Tidak dapat mengambil data jadwal.", "OK");
                    return;
                }

                var result = await response.Content.ReadFromJsonAsync<ApiResponses<List<JadwalAsdosDto>>>();
                if (result?.Data == null || result.Data.Count == 0)
                {
                    await DisplayAlert("Info", "Belum ada jadwal yang di-approve.", "OK");
                    return;
                }

                _jadwalList = result.Data;

                pickerJadwal.ItemsSource = _jadwalList;
                pickerJadwal.ItemDisplayBinding = new Binding("DisplayText");
                pickerJadwal.SelectedIndexChanged += OnJadwalSelected;
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Terjadi kesalahan: {ex.Message}", "OK");
            }
        }

        private void OnJadwalSelected(object sender, EventArgs e)
        {
            if (pickerJadwal.SelectedItem is JadwalAsdosDto selected)
            {
                System.Diagnostics.Debug.WriteLine($"[DEBUG] Partner untuk {selected.NamaMK}: {selected.PartnerNama}");

                // Kalau partner cuma 1, isi langsung & disable picker
                pickerPartner.ItemsSource = new List<string> { selected.PartnerNama ?? "-" };
                pickerPartner.SelectedIndex = 0;
                pickerPartner.IsEnabled = false;
            }
        }


        private async void OnCheckOutClicked(object sender, EventArgs e)
        {
            if (pickerJadwal.SelectedItem is not JadwalAsdosDto selectedJadwal)
            {
                await DisplayAlert("Peringatan", "Pilih jadwal terlebih dahulu.", "OK");
                return;
            }

            if (string.IsNullOrWhiteSpace(txtMateri.Text))
            {
                await DisplayAlert("Peringatan", "Isi materi yang diajarkan.", "OK");
                return;
            }

            var partnerNama = pickerPartner.SelectedItem?.ToString() ?? "-";

            // ✅ Tambahkan logika KeteranganKP
            string? keteranganKP = chkKelasPengganti.IsChecked ? "Kelas Pengganti" : null;

            var checkOutData = new
            {
                NIM = _nim,
                Jadwal_ID = selectedJadwal.Jadwal_ID,
                Materi = txtMateri.Text.Trim(),
                Partner = partnerNama,
                KeteranganKP = keteranganKP   // dikirim hanya kalau dicentang
            };

            try
            {
                using var client = new HttpClient();
                var response = await client.PostAsJsonAsync($"{_baseUrl}/asistendosen/presensi/checkout", checkOutData);
                var result = await response.Content.ReadFromJsonAsync<ApiResponses<object>>();

                if (response.IsSuccessStatusCode)
                {
                    await DisplayAlert("Sukses", result?.Message ?? "✅ Check-out berhasil!", "OK");
                    await Navigation.PopAsync();
                }
                else
                {
                    await DisplayAlert("Gagal", result?.Message ?? "❌ Check-out gagal!", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Terjadi kesalahan: {ex.Message}", "OK");
            }
        }

    }
}
