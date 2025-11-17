using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace AsistenDosen.MAUI.ViewsAsistenDosen
{
    public partial class CheckInPage : ContentPage
    {
        private readonly string _baseUrl = "https://localhost:44356/api";
        private string _nim = string.Empty;
        private List<JadwalAsdosDto> _jadwalList = new();

        public CheckInPage()
        {
            InitializeComponent();
            LoadTanggalWaktu();
            _ = LoadUserSessionAsync();
        }

        private async Task LoadUserSessionAsync()
        {
            try
            {
                _nim = Preferences.Get("NIM", string.Empty);

                System.Diagnostics.Debug.WriteLine($"[DEBUG] === LoadUserSessionAsync() ===");
                System.Diagnostics.Debug.WriteLine($"[DEBUG] NIM dari Preferences: {_nim}");

                if (string.IsNullOrWhiteSpace(_nim))
                {
                    System.Diagnostics.Debug.WriteLine("[WARN] ⚠️ NIM belum tersimpan di Preferences. Pastikan diset di halaman login.");
                    await DisplayAlert("Error", "Data login tidak ditemukan. Silakan login ulang.", "OK");
                    await Navigation.PopAsync();
                    return;
                }

                System.Diagnostics.Debug.WriteLine($"[INFO] ✅ NIM terdeteksi: {_nim}");
                await LoadApprovedJadwal();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ERROR] Gagal memuat user session: {ex.Message}");
                await DisplayAlert("Error", $"Gagal memuat data login: {ex.Message}", "OK");
            }
        }

        private void LoadTanggalWaktu()
        {
            lblTanggal.Text = $"Tanggal: {DateTime.Now:dddd, dd MMMM yyyy}";
            lblWaktu.Text = $"Waktu: {DateTime.Now:HH:mm:ss}";
        }

        private async Task LoadApprovedJadwal()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[DEBUG] Mengambil jadwal approved untuk NIM: {_nim}");

                using var client = new HttpClient();
                var response = await client.GetAsync($"{_baseUrl}/asistendosen/approved-jadwal/{_nim}");

                if (!response.IsSuccessStatusCode)
                {
                    System.Diagnostics.Debug.WriteLine($"[ERROR] Gagal ambil data jadwal. Status: {response.StatusCode}");
                    await DisplayAlert("Gagal", "Tidak dapat mengambil data jadwal.", "OK");
                    return;
                }

                var result = await response.Content.ReadFromJsonAsync<ApiResponses<List<JadwalAsdosDto>>>();
                if (result?.Data == null || result.Data.Count == 0)
                {
                    System.Diagnostics.Debug.WriteLine("[INFO] Tidak ada jadwal yang di-approve untuk NIM ini.");
                    await DisplayAlert("Info", "Belum ada jadwal yang di-approve.", "OK");
                    return;
                }

                _jadwalList = result.Data;
                System.Diagnostics.Debug.WriteLine($"[INFO] Jumlah jadwal approved: {_jadwalList.Count}");

                var jadwalDisplayList = new List<string>();
                foreach (var j in _jadwalList)
                {
                    var label = $"{j.NamaMK} - {j.NamaKelas}";
                    jadwalDisplayList.Add(label);
                    System.Diagnostics.Debug.WriteLine($"[DATA] {label}");
                }

                pickerJadwal.ItemsSource = jadwalDisplayList;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ERROR] LoadApprovedJadwal(): {ex.Message}");
                await DisplayAlert("Error", $"Terjadi kesalahan: {ex.Message}", "OK");
            }
        }

        private async void OnCheckInClicked(object sender, EventArgs e)
        {
            if (pickerJadwal.SelectedIndex == -1)
            {
                await DisplayAlert("Peringatan", "Pilih jadwal terlebih dahulu.", "OK");
                return;
            }

            var selectedJadwal = _jadwalList[pickerJadwal.SelectedIndex];
            var checkInData = new
            {
                NIM = _nim,
                Jadwal_ID = selectedJadwal.Jadwal_ID
            };

            System.Diagnostics.Debug.WriteLine($"[DEBUG] Mengirim Check-In untuk NIM: {_nim}, Jadwal_ID: {selectedJadwal.Jadwal_ID}");

            try
            {
                using var client = new HttpClient();
                var response = await client.PostAsJsonAsync($"{_baseUrl}/asistendosen/presensi/checkin", checkInData);

                var result = await response.Content.ReadFromJsonAsync<ApiResponses<object>>();

                if (response.IsSuccessStatusCode)
                {
                    System.Diagnostics.Debug.WriteLine($"[SUCCESS] Check-In berhasil untuk NIM: {_nim}");
                    await DisplayAlert("Sukses", result?.Message ?? "✅ Check-in berhasil!", "OK");
                    await Navigation.PopAsync();
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[FAIL] Check-In gagal: {result?.Message}");
                    await DisplayAlert("Gagal", result?.Message ?? "❌ Check-in gagal!", "OK");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ERROR] OnCheckInClicked(): {ex.Message}");
                await DisplayAlert("Error", $"Terjadi kesalahan: {ex.Message}", "OK");
            }
        }
    }

    public class JadwalAsdosDto
    {
        public int Jadwal_ID { get; set; }
        public string KodeMK { get; set; }
        public string NamaMK { get; set; }
        public string NamaKelas { get; set; }
        public string Dosen { get; set; }
        public string Hari { get; set; }
        public string JamRange { get; set; }
        public string Ruangan { get; set; }
        public string PartnerNama { get; set; }
        public string DisplayText => $"{NamaMK} - {NamaKelas}";
    }

    public class ApiResponses<T>
    {
        public int StatusCode { get; set; }
        public string Message { get; set; }
        public T Data { get; set; }
    }
}
