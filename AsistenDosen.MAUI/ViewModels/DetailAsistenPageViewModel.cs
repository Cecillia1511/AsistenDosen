using AsistenDosen.MAUI.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using System.Net.Http.Json;
using System.Diagnostics; // ✅ untuk Debug.WriteLine
using static AsistenDosen.MAUI.ViewModels.AkunAsistenDosenViewModel;

namespace AsistenDosen.MAUI.ViewModels
{
    public partial class DetailAsistenPageViewModel : ObservableObject
    {
        private readonly HttpClient _httpClient;
        private readonly string _tahunAkademikId; // 🔹 simpan tahun akademik pilihan

        [ObservableProperty] private string nim;
        [ObservableProperty] private string name;
        [ObservableProperty] private string prodi;
        [ObservableProperty] private ObservableCollection<MatkulItem> mataKuliahList = new();
        [ObservableProperty] private bool isLoading;

        // 🔹 Konstruktor menerima asisten dan tahun akademik yang dipilih
        public DetailAsistenPageViewModel(AsistenDosenModel asisten, string tahunAkademikId)
        {
            _httpClient = new HttpClient { BaseAddress = new Uri("https://localhost:44356/") };

            Nim = asisten.NIM;
            Name = asisten.Nama;
            _tahunAkademikId = tahunAkademikId;

            // 🔹 Tentukan prodi otomatis
            Prodi = Nim switch
            {
                var n when n.StartsWith("525") => "Teknik Informatika",
                var n when n.StartsWith("825") => "Sistem Informasi",
                _ => "Tidak Diketahui"
            };

            _ = LoadDetailAsync();
        }

        public async Task LoadDetailAsync()
        {
            if (string.IsNullOrEmpty(Nim))
                return;

            try
            {
                IsLoading = true;

                // 🔹 kirim tahun akademik via query param
                var url = $"api/asistendosen/approved-jadwal/{Nim}?tahunAkademikId={_tahunAkademikId}";
                Debug.WriteLine($"[DEBUG] Memuat data dari URL: {url}");

                var response = await _httpClient.GetFromJsonAsync<ApiResponse<List<MatkulItem>>>(url);

                if (response == null)
                {
                    Debug.WriteLine("❌ Response NULL dari API!");
                    await Application.Current.MainPage.DisplayAlert("Error", "Tidak dapat membaca data dari server.", "OK");
                    return;
                }

                Debug.WriteLine($"[DEBUG] StatusCode: {response.StatusCode}");
                Debug.WriteLine($"[DEBUG] Message: {response.Message}");
                MataKuliahList.Clear();

                if (response.StatusCode == 200 && response.Data != null)
                {
                    foreach (var item in response.Data)
                    {
                        Debug.WriteLine($"✅ MK: {item.NamaMK} ({item.NamaKelas}) | Partner: {item.PartnerNama} ({item.PartnerNIM})");
                        MataKuliahList.Add(item);
                    }
                }
                else
                {
                    Debug.WriteLine("⚠️ Tidak ada data jadwal untuk asisten ini.");
                    await Application.Current.MainPage.DisplayAlert("Info", response.Message ?? "Data tidak ditemukan.", "OK");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ ERROR LoadDetailAsync: {ex}");
                await Application.Current.MainPage.DisplayAlert("Error", $"Gagal memuat data: {ex.Message}", "OK");
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
