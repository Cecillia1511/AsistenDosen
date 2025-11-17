using Microsoft.Maui.Controls;
using Newtonsoft.Json;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace AsistenDosen.MAUI.ViewsKoordinator
{
    public partial class HomePageKoordinator : ContentPage
    {

        // === Properti Statistik ===
        private int totalAsisten;
        public int TotalAsisten
        {
            get => totalAsisten;
            set { totalAsisten = value; OnPropertyChanged(); }
        }

        private int totalMataKuliah;
        public int TotalMataKuliah
        {
            get => totalMataKuliah;
            set { totalMataKuliah = value; OnPropertyChanged(); }
        }

        private int totalPending;
        public int TotalPending
        {
            get => totalPending;
            set { totalPending = value; OnPropertyChanged(); }
        }

        private int totalPresensiBulanIni;
        public int TotalPresensiBulanIni
        {
            get => totalPresensiBulanIni;
            set { totalPresensiBulanIni = value; OnPropertyChanged(); }
        }

        // === Tahun Akademik Aktif ===
        private string tahunAkademikLabel;
        public string TahunAkademikLabel
        {
            get => tahunAkademikLabel;
            set { tahunAkademikLabel = value; OnPropertyChanged(); }
        }

        public ObservableCollection<Aktivitas> RecentActivities { get; set; } = new();
        public ObservableCollection<Jadwal> JadwalMingguan { get; set; } = new();
        public ObservableCollection<JadwalSingkat> JadwalHariIni { get; set; } = new();


        // === Base URL ===
        private readonly HttpClient _httpClient = new();
        private const string BaseUrl = "https://localhost:44356/api";

        public HomePageKoordinator()
        {
            InitializeComponent();
            BindingContext = this;            
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadDataAsync();
        }



        // === FUNGSI LOAD DATA UTAMA ===
        private async Task LoadDataAsync()
        {
            try
            {
                await LoadKoordinatorProfileAsync();
                await GetActiveTahunAkademikAsync();
                await GetDashboardStatistikAsync();
                await LoadAktivitasTerbaru();
                await LoadJadwalSingkatHariIni();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Gagal memuat data: {ex.Message}", "OK");
            }
        }

        private async Task LoadKoordinatorProfileAsync()
        {
            try
            {
                var username = Preferences.Get("Username", string.Empty);
                if (string.IsNullOrEmpty(username))
                {
                    await DisplayAlert("Error", "User belum login.", "OK");
                    return;
                }

                var url = $"{BaseUrl}/Users";
                var response = await _httpClient.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    var users = await response.Content.ReadFromJsonAsync<List<UserResponse>>();
                    var currentUser = users?.Find(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));

                    if (currentUser != null)
                    {
                        NamaKoordinator = currentUser.Nama;
                    }
                    else
                    {
                        NamaKoordinator = "Koordinator";
                    }
                }
                else
                {
                    NamaKoordinator = "Koordinator";
                }
            }
            catch (Exception ex)
            {
                NamaKoordinator = "Koordinator";
                await DisplayAlert("Error", $"Gagal mengambil profil: {ex.Message}", "OK");
            }
        }

        private string namaKoordinator;
        public string NamaKoordinator
        {
            get => namaKoordinator;
            set { namaKoordinator = value; OnPropertyChanged(); }
        }

        
        // === GET Tahun Akademik Aktif ===
        private async Task GetActiveTahunAkademikAsync()
        {
            var url = $"{BaseUrl}/pendaftaran/tahun-akademik-active";
            var response = await _httpClient.GetAsync(url);

            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<TahunAkademikResponse>();
                TahunAkademikLabel = data?.Label ?? "Belum ada tahun aktif";
            }
            else
            {
                TahunAkademikLabel = "Belum ada tahun aktif";
            }
        }


        // === GET Statistik Dashboard ===
        private async Task GetDashboardStatistikAsync()
        {
            var url = $"{BaseUrl}/asistendosen/dashboard/statistik";
            var response = await _httpClient.GetAsync(url);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<DashboardResponse>();
                if (result?.Data != null)
                {
                    TotalAsisten = result.Data.TotalAsisten;
                    TotalMataKuliah = result.Data.TotalMataKuliah;
                    TotalPending = result.Data.TotalPending;
                    TotalPresensiBulanIni = result.Data.TotalPresensiHariIni;
                }
            }
        }


        // === GET Aktivitas Dashboard ===
        private async Task LoadAktivitasTerbaru()
        {
            try
            {
                var url = $"{BaseUrl}/asistendosen/aktivitas-hari-ini";
                Debug.WriteLine($"[DEBUG] Fetching: {url}");

                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<AktivitasResponse>(json);

                RecentActivities.Clear();
                foreach (var item in result.Data)
                    RecentActivities.Add(item);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ERROR] Gagal load aktivitas terbaru: {ex.Message}");
                await DisplayAlert("Kesalahan", "Tidak dapat memuat aktivitas terbaru.", "OK");
            }
        }


        // === GET Jadwal Dashboard ===
        private async Task LoadJadwalSingkatHariIni()
        {
            try
            {
                var url = $"{BaseUrl}/asistendosen/singkat/hari-ini";
                var response = await _httpClient.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var result = JsonConvert.DeserializeObject<JadwalSingkatResponse>(json);

                    JadwalHariIni.Clear();
                    foreach (var item in result.Data)
                    {
                        if (!string.IsNullOrEmpty(item.JamMulai))
                            item.JamMulai = TimeSpan.Parse(item.JamMulai).ToString(@"hh\:mm");

                        if (!string.IsNullOrEmpty(item.JamSelesai))
                            item.JamSelesai = TimeSpan.Parse(item.JamSelesai).ToString(@"hh\:mm");

                        JadwalHariIni.Add(item);
                    }
                }
                else
                {
                    JadwalHariIni.Clear();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ERROR] Gagal load jadwal singkat: {ex.Message}");
                await DisplayAlert("Kesalahan", "Tidak dapat memuat jadwal singkat.", "OK");
            }
        }


        // === Event Statistik Tapped ===
        private async void OnStatAsistenTapped(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new ViewsKoordinator.AsistenDosen());
        }

        private async void OnStatMataKuliahTapped(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new ViewsKoordinator.DataMataKuliah());
        }

        private async void OnStatPendingTapped(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new ViewsKoordinator.AsistenDosen());
        }

        private async void OnStatPresensiTapped(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new ViewsKoordinator.AsistenDosen());
        }

    }

    // ===============================
    // MODEL UNTUK RESPONSE API
    // ===============================
    public class TahunAkademikResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; set; }

        [JsonPropertyName("label")]
        public string Label { get; set; }
    }

    public class UserResponse
    {
        public int User_ID { get; set; }
        public string Nama { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public int Role_ID { get; set; }
    }

    public class DashboardResponse
    {
        public int StatusCode { get; set; }
        public string Message { get; set; }
        public DashboardData Data { get; set; }
    }

    public class DashboardData
    {
        [JsonPropertyName("totalAsisten")]
        public int TotalAsisten { get; set; }

        [JsonPropertyName("totalMataKuliah")]
        public int TotalMataKuliah { get; set; }

        [JsonPropertyName("totalPending")]
        public int TotalPending { get; set; }

        [JsonPropertyName("totalPresensiHariIni")]
        public int TotalPresensiHariIni { get; set; }
    }


    public class AktivitasResponse
    {
        public int StatusCode { get; set; }
        public string StatusMessage { get; set; }
        public int Total { get; set; }
        public List<Aktivitas> Data { get; set; } = new();
    }

    public class Aktivitas
    {
        public DateTime Tanggal { get; set; }
        public string Deskripsi { get; set; }
    }

    public class Jadwal
    {
        public string Hari { get; set; }
        public string MataKuliah { get; set; }
        public string Jam { get; set; }
    }

    public class JadwalSingkat
    {
        [JsonPropertyName("mataKuliah")]
        public string MataKuliah { get; set; }

        [JsonPropertyName("kelas")]
        public string Kelas { get; set; }

        [JsonPropertyName("hari")]
        public string Hari { get; set; }

        [JsonPropertyName("jamMulai")]
        public string JamMulai { get; set; }

        [JsonPropertyName("jamSelesai")]
        public string JamSelesai { get; set; }

        [JsonPropertyName("asisten1")]
        public string Asisten1 { get; set; }

        [JsonPropertyName("asisten2")]
        public string Asisten2 { get; set; }

        // Tambahkan properti helper biar mudah ditampilkan
        public string Jam => $"{JamMulai} - {JamSelesai}";
    }

    public class JadwalSingkatResponse
    {
        public int StatusCode { get; set; }
        public string StatusMessage { get; set; }
        public List<JadwalSingkat> Data { get; set; } = new();
    }

}
