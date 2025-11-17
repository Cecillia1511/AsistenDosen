using Microsoft.Maui.Controls;
using Newtonsoft.Json;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;

namespace AsistenDosen.MAUI.ViewsKoordinator
{
    public partial class PresensiAsisten : ContentPage
    {
        private readonly string _nim;
        private readonly string _tahunAkademikId;
        private readonly HttpClient _httpClient;
        private ObservableCollection<PresensiModel> _allPresensi = new();

        public ObservableCollection<PresensiModel> PresensiList { get; set; } = new();

        public PresensiAsisten(string nim, string tahunAkademikId)
        {
            InitializeComponent();
            _nim = nim;
            _httpClient = new HttpClient();
            _tahunAkademikId = tahunAkademikId;
            PresensiListView.ItemsSource = PresensiList;

            // Isi picker bulan
            MonthPicker.ItemsSource = Enumerable.Range(1, 12)
                .Select(m => new DateTime(2025, m, 1).ToString("MMMM"))
                .ToList();

            // Pastikan tidak langsung filter dulu
            MonthPicker.SelectedIndex = -1;
        }

        private async void LoadPresensiData()
        {
            try
            {
                string url = $"https://localhost:44356/api/asistendosen/presensi/asisten/{_nim}?tahunAkademikId={_tahunAkademikId}";
                var response = await _httpClient.GetFromJsonAsync<Responses>(url);

                if (response != null && response.StatusCode == 200 && response.Data != null)
                {
                    _allPresensi = new ObservableCollection<PresensiModel>(response.Data);
                    ApplyFilters(); // tampilkan semua dulu
                }
                else
                {
                    PresensiList.Clear();
                    await DisplayAlert("Info", "Belum ada data presensi ditemukan.", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Gagal memuat data: {ex.Message}", "OK");
            }
        }

        private void ApplyFilters()
        {
            var filtered = _allPresensi.AsEnumerable();

            // Filter bulan (hanya kalau user pilih)
            if (MonthPicker.SelectedIndex >= 0)
            {
                int selectedMonth = MonthPicker.SelectedIndex + 1;
                filtered = filtered.Where(p => p.TanggalPertemuan.Month == selectedMonth);
            }

            // Filter search
            string keyword = SearchBarPresensi.Text?.ToLower() ?? "";
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                filtered = filtered.Where(p =>
                    (p.NamaMK?.ToLower().Contains(keyword) ?? false) ||
                    (p.Materi?.ToLower().Contains(keyword) ?? false) ||
                    (p.Prodi?.ToLower().Contains(keyword) ?? false) ||
                    (p.Kelas?.ToLower().Contains(keyword) ?? false) ||
                    (p.TanggalPertemuan.ToString("dd/MMM/yyyy").ToLower().Contains(keyword)) ||
                    (p.JamMulai.ToString("HH:mm").ToLower().Contains(keyword)) ||
                    (p.JamSelesai.HasValue && p.JamSelesai.Value.ToString("HH:mm").ToLower().Contains(keyword))||
                    (p.Partner?.ToLower().Contains(keyword) ?? false));
            }

            PresensiList.Clear();
            foreach (var item in filtered)
                PresensiList.Add(item);
        }

        private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void OnMonthChanged(object sender, EventArgs e)
        {
            ApplyFilters();
        }


        private void OnRefreshClicked(object sender, EventArgs e)
        {
            // reset filter
            MonthPicker.SelectedIndex = -1;
            SearchBarPresensi.Text = string.Empty;
            LoadPresensiData();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            // supaya gak dobel panggil, cek kalau belum ada data
            if (_allPresensi == null || _allPresensi.Count == 0)
                LoadPresensiData();
        }

        private async void OnStatusClicked(object sender, EventArgs e)
        {
            if (sender is not Button button || button.BindingContext is not PresensiModel item)
                return;

            try
            {
                Debug.WriteLine($"[DEBUG] Klik status untuk Pertemuan_ID={item.Pertemuan_ID}");

                // Gunakan label tanpa emoji biar cocok dengan DataTrigger
                string[] options = { "Approved", "Rejected" };
                string pilih = await DisplayActionSheet("Ubah status presensi", "Batal", null, options);
                if (pilih == null || pilih == "Batal") return;

                string apiUrl = $"https://localhost:44356/api/asistendosen/presensi/approve/{item.Pertemuan_ID}";
                Debug.WriteLine($"[DEBUG] PUT ke {apiUrl} dengan status={pilih}");

                var jsonContent = new StringContent($"\"{pilih}\"", Encoding.UTF8, "application/json");
                var response = await _httpClient.PutAsync(apiUrl, jsonContent);
                string responseContent = await response.Content.ReadAsStringAsync();

                Debug.WriteLine($"[DEBUG] Response: {responseContent}");

                if (response.IsSuccessStatusCode)
                {
                    // 🟢 Update nilai — UI otomatis refresh karena pakai INotifyPropertyChanged
                    item.StatusPertemuan = pilih;
                    item.OnPropertyChanged(nameof(item.StatusPertemuan));

                    //var index = PresensiList.IndexOf(item);
                    //if (index >= 0)
                    //{
                    //    PresensiList[index] = null;
                    //    PresensiList[index] = item;
                        
                    //}

                    LoadPresensiData();

                    await DisplayAlert("✅ Berhasil", $"Status berhasil diubah menjadi {pilih}.", "OK");
                }
                else
                {
                    Debug.WriteLine($"[ERROR] Update status gagal: {responseContent}");
                    await DisplayAlert("❌ Gagal", $"Tidak bisa mengubah status.\nServer: {responseContent}", "OK");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[EXCEPTION] OnStatusClicked: {ex.Message}");
                await DisplayAlert("❌ Error", $"Terjadi kesalahan: {ex.Message}", "OK");
            }
        }


        private async Task UpdateStatus(PresensiModel presensi, string status)
        {
            try
            {
                string url = $"https://localhost:44356/api/presensi/approve/{presensi.Pertemuan_ID}";
                var response = await _httpClient.PutAsJsonAsync(url, status); // ✅ kirim string langsung

                if (response.IsSuccessStatusCode)
                {
                    presensi.StatusPertemuan = status;
                    ApplyFilters();
                    await DisplayAlert("Berhasil", $"Status diubah menjadi {status}.", "OK"); // optional feedback
                }
                else
                {
                    var content = await response.Content.ReadAsStringAsync();
                    await DisplayAlert("Gagal", $"Tidak dapat mengubah status.\nServer: {content}", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Terjadi kesalahan: {ex.Message}", "OK");
            }
        }

    }

    public class Responses
    {
        public int StatusCode { get; set; }
        public string Message { get; set; }
        public PresensiModel[] Data { get; set; }
    }

    public class PresensiModel
    {
        public int Pertemuan_ID { get; set; }
        public string Kode_MK { get; set; }
        public string NamaMK { get; set; }
        public string Kelas { get; set; }
        public string Prodi { get; set; }
        public DateTime TanggalPertemuan { get; set; }
        public DateTime JamMulai { get; set; }
        public DateTime? JamSelesai { get; set; }
        public string? Materi { get; set; }
        public string? Partner { get; set; }
        public string? KeteranganKP { get; set; }

        private string _statusPertemuan;
        public string StatusPertemuan
        {
            get => string.IsNullOrWhiteSpace(_statusPertemuan) ? "Pending" : _statusPertemuan;
            set
            {
                if (_statusPertemuan != value)
                {
                    _statusPertemuan = value;
                    Debug.WriteLine($"[BINDING TEST] StatusPertemuan berubah jadi: {_statusPertemuan}");
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        public void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    }
}
