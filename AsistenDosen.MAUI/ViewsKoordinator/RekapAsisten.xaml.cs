using Microsoft.Maui.Controls;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Diagnostics;

namespace AsistenDosen.MAUI.ViewsKoordinator
{
    public partial class RekapAsisten : ContentPage
    {
        private readonly string _nim;
        private readonly string _tahunAkademikId;
        private readonly HttpClient _httpClient;
        private ObservableCollection<RekapPresensiModel> _allRekap = new();

        public ObservableCollection<RekapPresensiModel> RekapList { get; set; } = new();

        public RekapAsisten(string nim, string tahunAkademikId)
        {
            InitializeComponent();
            _nim = nim;
            _httpClient = new HttpClient();
            _tahunAkademikId = tahunAkademikId;
            RekapListView.ItemsSource = RekapList;

            // Isi picker bulan
            MonthPicker.ItemsSource = Enumerable.Range(1, 12)
                .Select(m => new DateTime(2025, m, 1).ToString("MMMM"))
                .ToList();

            MonthPicker.SelectedIndex = -1; // default belum dipilih
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            if (_allRekap == null || _allRekap.Count == 0)
                LoadRekapData();
        }

        private async void LoadRekapData()
        {
            try
            {
                string url = $"https://localhost:44356/api/asistendosen/presensi/rekap/asisten/{_nim}?tahunAkademikId={_tahunAkademikId}";
                Debug.WriteLine($"[DEBUG] Memuat rekap dari: {url}");

                var response = await _httpClient.GetFromJsonAsync<RekapResponse>(url);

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
                    (p.Kelas?.ToLower().Contains(keyword) ?? false) ||
                    (p.TanggalPertemuan.ToString("dd/MMM/yyyy").ToLower().Contains(keyword)) ||
                    (p.Prodi?.ToLower().Contains(keyword) ?? false));
            }

            // Update list tampil
            RekapList.Clear();
            foreach (var item in filtered)
                RekapList.Add(item);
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
            MonthPicker.SelectedIndex = -1;
            SearchBarRekap.Text = string.Empty;
            LoadRekapData();
        }
    }

    // Model respons API
    public class RekapResponse
    {
        public int StatusCode { get; set; }
        public string Message { get; set; }
        public RekapPresensiModel[] Data { get; set; }
    }

    // Model data rekap
    public class RekapPresensiModel
    {
        public string KodeMK { get; set; }
        public string NamaMK { get; set; }
        public string Kelas { get; set; }
        public string Prodi { get; set; }
        public DateTime TanggalPertemuan { get; set; }
        public DateTime JamMulai { get; set; }
        public DateTime JamSelesai { get; set; }
        public string Materi { get; set; }
        public string Partner { get; set; }
        public string KeteranganKP { get; set; }
    }
}
