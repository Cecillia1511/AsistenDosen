using Microsoft.Maui.Controls;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Maui.Storage; // ✅ Untuk Preferences

namespace AsistenDosen.MAUI.ViewsAsistenDosen
{
    public partial class Rekapitulasi : ContentPage
    {
        private string _nim;
        private string _tahunAkademikId;
        private readonly HttpClient _httpClient;
        private ObservableCollection<RekapPresensiModel> _allRekap = new();

        public ObservableCollection<RekapPresensiModel> RekapList { get; set; } = new();

        public Rekapitulasi()
        {
            InitializeComponent();

            _httpClient = new HttpClient();
            RekapListView.ItemsSource = RekapList;

            // Isi picker bulan
            MonthPicker.ItemsSource = Enumerable.Range(1, 12)
                .Select(m => new DateTime(DateTime.Now.Year, m, 1).ToString("MMMM"))
                .ToList();

            MonthPicker.SelectedIndex = -1;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            // Ambil NIM dari Preferences
            _nim = Preferences.Get("NIM", string.Empty);
            Debug.WriteLine($"[DEBUG] Preferences - NIM: '{_nim}'");

            // Ambil Tahun Akademik aktif dari API
            _tahunAkademikId = Preferences.Get("TahunAkademikId", string.Empty);
            if (string.IsNullOrWhiteSpace(_tahunAkademikId))
            {
                _tahunAkademikId = await GetTahunAkademikAktifAsync();
            }

            Debug.WriteLine($"[DEBUG] TahunAkademikId: '{_tahunAkademikId}'");

            if (string.IsNullOrWhiteSpace(_nim) || string.IsNullOrWhiteSpace(_tahunAkademikId))
            {
                await DisplayAlert("Error", "NIM atau Tahun Akademik tidak ditemukan. Silakan login ulang.", "OK");
                return;
            }

            LoadRekapData();
        }

        // Ambil Tahun Akademik aktif dari endpoint
        private async Task<string> GetTahunAkademikAktifAsync()
        {
            try
            {
                string url = "https://localhost:44356/api/pendaftaran/tahun-akademik-active";
                Debug.WriteLine($"[DEBUG] Memuat Tahun Akademik aktif dari: {url}");

                var response = await _httpClient.GetFromJsonAsync<TahunAkademikData>(url);

                if (response != null && !string.IsNullOrWhiteSpace(response.Id))
                {
                    Preferences.Set("TahunAkademikId", response.Id);
                    Debug.WriteLine($"[DEBUG] Tahun Akademik aktif: {response.Id} ({response.Label})");
                    return response.Id;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ERROR] Gagal ambil Tahun Akademik aktif: {ex.Message}");
            }

            return string.Empty;
        }

        private async void LoadRekapData()
        {
            try
            {
                string url = $"https://localhost:44356/api/asistendosen/presensi/rekap/asisten/{_nim}?tahunAkademikId={_tahunAkademikId}";
                Debug.WriteLine($"[DEBUG] Memuat rekap dari: {url}");

                var options = new System.Text.Json.JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                var response = await _httpClient.GetFromJsonAsync<RekapResponse>(url, options);

                if (response != null && response.StatusCode == 200 && response.Data != null)
                {
                    _allRekap = new ObservableCollection<RekapPresensiModel>(response.Data);
                    ApplyFilters();
                }
                else
                {
                    RekapList.Clear();
                    await DisplayAlert("Info", "Belum ada data rekap presensi ditemukan.", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Gagal memuat data: {ex.Message}", "OK");
                Debug.WriteLine($"[ERROR] LoadRekapData: {ex}");
            }
        }

        private void ApplyFilters()
        {
            var filtered = _allRekap.AsEnumerable();

            // Filter bulan
            if (MonthPicker.SelectedIndex >= 0)
            {
                int selectedMonth = MonthPicker.SelectedIndex + 1;
                filtered = filtered.Where(p => p.TanggalPertemuan.Month == selectedMonth);
            }

            // Filter search
            string keyword = SearchBarRekap.Text?.ToLower() ?? "";
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                filtered = filtered.Where(p =>
                    (p.KodeMK?.ToLower().Contains(keyword) ?? false) ||
                    (p.NamaMK?.ToLower().Contains(keyword) ?? false) ||
                    (p.Materi?.ToLower().Contains(keyword) ?? false) ||
                    (p.Partner?.ToLower().Contains(keyword) ?? false) ||
                    (p.Prodi?.ToLower().Contains(keyword) ?? false));
            }

            RekapList.Clear();
            foreach (var item in filtered)
                RekapList.Add(item);
        }

        private void OnSearchTextChanged(object sender, TextChangedEventArgs e) => ApplyFilters();
        private void OnMonthChanged(object sender, EventArgs e) => ApplyFilters();
        private void OnRefreshClicked(object sender, EventArgs e)
        {
            MonthPicker.SelectedIndex = -1;
            SearchBarRekap.Text = string.Empty;
            LoadRekapData();
        }
    }

    // --- Model respons API ---
    public class RekapResponse
    {
        public int StatusCode { get; set; }
        public string Message { get; set; }
        public RekapPresensiModel[] Data { get; set; }
    }

    // --- Model data rekap presensi ---
    public class RekapPresensiModel
    {
        public string KodeMK { get; set; }
        public string NamaMK { get; set; }
        public string Kelas { get; set; }
        public string Prodi { get; set; }
        public DateTime TanggalPertemuan { get; set; }
        public DateTime JamMulai { get; set; }
        public DateTime? JamSelesai { get; set; }
        public string? Materi { get; set; }
        public string? Partner { get; set; }
        public string? KeteranganKP { get; set; }
    }

    // --- Model Tahun Akademik dari API ---
    public class TahunAkademikData
    {
        public string Id { get; set; }
        public string Label { get; set; }
    }
}
