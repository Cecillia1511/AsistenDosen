using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using Microsoft.Maui.Controls;

namespace AsistenDosen.MAUI.ViewsAkademik
{
    public partial class Kelas : ContentPage
    {
        private readonly HttpClient _httpClient = new();
        private const string BaseUrl = "https://localhost:44356/api/DataMaster/kelas";

        public ObservableCollection<KelasModel> KelasData { get; set; } = new();
        private string selectedOldId = null;

        public Kelas()
        {
            InitializeComponent();
            BindingContext = this; // wajib biar binding XAML ke KelasData
            LoadData();
        }

        // 🔹 Ambil data kelas dari API
        private async void LoadData()
        {
            try
            {
                var response = await _httpClient.GetFromJsonAsync<ApiResponse>(BaseUrl);
                KelasData.Clear();

                if (response?.Data != null)
                {
                    foreach (var item in response.Data)
                        KelasData.Add(item);
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Gagal memuat data: {ex.Message}", "OK");
            }
        }

        // 🔹 Simpan atau update data kelas
        private async void OnSimpanClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(EntryNamaKelas.Text))
            {
                await DisplayAlert("Peringatan", "Harap isi nama kelas.", "OK");
                return;
            }

            try
            {
                HttpResponseMessage result;

                if (selectedOldId == null)
                {
                    // Tambah baru
                    string newId = GenerateNewKelasId();
                    var kelas = new KelasModel
                    {
                        Kelas_ID = newId,
                        NamaKelas = EntryNamaKelas.Text.Trim()
                    };
                    result = await _httpClient.PostAsJsonAsync(BaseUrl, kelas);
                }
                else
                {
                    // Update
                    var kelas = new KelasModel
                    {
                        Kelas_ID = selectedOldId,
                        NamaKelas = EntryNamaKelas.Text.Trim()
                    };
                    var url = $"{BaseUrl}/update/{selectedOldId}";
                    result = await _httpClient.PutAsJsonAsync(url, kelas);
                }

                if (result.IsSuccessStatusCode)
                {
                    await DisplayAlert("Sukses", "✅ Data kelas berhasil disimpan.", "OK");
                    ClearForm();
                    LoadData();
                }
                else
                {
                    await DisplayAlert("Gagal", "❌ Terjadi kesalahan saat menyimpan data.", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Gagal menghubungi server: {ex.Message}", "OK");
            }
        }

        // 🔹 Generate ID baru otomatis (K1, K2, dst)
        private string GenerateNewKelasId()
        {
            if (KelasData == null || KelasData.Count == 0)
                return "K1";

            var maxId = KelasData
                .Select(k => k.Kelas_ID)
                .Where(id => id.StartsWith("K"))
                .Select(id => int.TryParse(id.Substring(1), out int num) ? num : 0)
                .DefaultIfEmpty(0)
                .Max();

            return $"K{maxId + 1}";
        }

        // 🔹 Klik tombol edit
        private async void OnEditClicked(object sender, EventArgs e)
        {
            if (sender is Button button && button.CommandParameter is KelasModel kelas)
            {
                selectedOldId = kelas.Kelas_ID;
                EntryNamaKelas.Text = kelas.NamaKelas;

                await MainScrollView.ScrollToAsync(0, 0, true);
            }
        }

        private async void OnDeleteClicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is KelasModel kelas)
            {
                bool confirm = await DisplayAlert("Konfirmasi",
                    $"Apakah Anda yakin ingin menghapus kelas {kelas.NamaKelas} ({kelas.Kelas_ID})?",
                    "Ya", "Batal");

                if (!confirm)
                    return;

                try
                {
                    // 🔹 URL DELETE endpoint API
                    var url = $"{BaseUrl}/{kelas.Kelas_ID}";
                    System.Diagnostics.Debug.WriteLine($"[DEBUG] DELETE URL: {url}");

                    var result = await _httpClient.DeleteAsync(url);

                    // 🔹 Log hasil response
                    System.Diagnostics.Debug.WriteLine($"[DEBUG] HTTP Status: {result.StatusCode}");
                    System.Diagnostics.Debug.WriteLine($"[DEBUG] IsSuccessStatusCode: {result.IsSuccessStatusCode}");
                    var responseContent = await result.Content.ReadAsStringAsync();
                    System.Diagnostics.Debug.WriteLine($"[DEBUG] Response Content: {responseContent}");

                    if (result.IsSuccessStatusCode)
                    {
                        await DisplayAlert("Sukses", "✅ Kelas berhasil dihapus.", "OK");
                        LoadData(); // Refresh daftar kelas
                    }
                    else
                    {
                        // 🔹 Coba baca pesan error dari API
                        string msg = responseContent.Contains("digunakan")
                            ? "❌ Kelas tidak dapat dihapus karena masih digunakan di tabel lain."
                            : "❌ Gagal menghapus kelas.";

                        await DisplayAlert("Gagal", msg, "OK");
                    }
                }
                catch (HttpRequestException httpEx)
                {
                    await DisplayAlert("Koneksi Error", $"Tidak dapat menghubungi server: {httpEx.Message}", "OK");
                }
                catch (Exception ex)
                {
                    await DisplayAlert("Error", $"Terjadi kesalahan: {ex.Message}", "OK");
                }
            }
        }



        // 🔹 Bersihkan form input
        private void ClearForm()
        {
            selectedOldId = null;
            EntryNamaKelas.Text = string.Empty;
        }

        // 🔹 Model kelas
        public class KelasModel
        {
            public string Kelas_ID { get; set; }
            public string NamaKelas { get; set; }
        }

        // 🔹 Response API
        public class ApiResponse
        {
            public int StatusCode { get; set; }
            public string Message { get; set; }
            public KelasModel[] Data { get; set; }
        }
    }
}
