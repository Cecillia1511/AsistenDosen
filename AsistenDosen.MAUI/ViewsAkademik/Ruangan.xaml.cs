using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using Microsoft.Maui.Controls;

namespace AsistenDosen.MAUI.ViewsAkademik
{
    public partial class Ruangan : ContentPage
    {
        private readonly HttpClient _httpClient = new();
        private const string BaseUrl = "https://localhost:44356/api/DataMaster/ruangan";

        public ObservableCollection<RuanganModel> RuanganData { get; set; } = new();
        private string selectedOldId = null;

        public Ruangan()
        {
            InitializeComponent();
            BindingContext = this;
            LoadData();
        }

        // 🔹 Ambil data ruangan dari API
        private async void LoadData()
        {
            try
            {
                var response = await _httpClient.GetFromJsonAsync<ApiResponse>(BaseUrl);
                RuanganData.Clear();

                if (response?.Data != null)
                {
                    foreach (var item in response.Data)
                        RuanganData.Add(item);
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Gagal memuat data: {ex.Message}", "OK");
            }
        }

        // 🔹 Simpan atau update ruangan
        private async void OnSimpanClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(EntryNamaRuangan.Text))
            {
                await DisplayAlert("Peringatan", "Harap isi nama ruangan.", "OK");
                return;
            }

            try
            {
                HttpResponseMessage result;

                if (selectedOldId == null)
                {
                    // Tambah baru
                    string newId = GenerateNewRuanganId();
                    var ruangan = new RuanganModel
                    {
                        Ruangan_ID = newId,
                        NamaRuangan = EntryNamaRuangan.Text.Trim()
                    };
                    result = await _httpClient.PostAsJsonAsync(BaseUrl, ruangan);
                }
                else
                {
                    // Update
                    var ruangan = new RuanganModel
                    {
                        Ruangan_ID = selectedOldId,
                        NamaRuangan = EntryNamaRuangan.Text.Trim()
                    };
                    var url = $"{BaseUrl}/update/{selectedOldId}";
                    result = await _httpClient.PutAsJsonAsync(url, ruangan);
                }

                if (result.IsSuccessStatusCode)
                {
                    await DisplayAlert("Sukses", "✅ Data ruangan berhasil disimpan.", "OK");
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

        // 🔹 Generate ID baru otomatis (R01, R02, dst)
        private string GenerateNewRuanganId()
        {
            if (RuanganData == null || RuanganData.Count == 0)
                return "R01";

            var maxNumber = RuanganData
                .Select(r => r.Ruangan_ID)
                .Where(id => id.StartsWith("R"))
                .Select(id => int.TryParse(id.Substring(1), out int num) ? num : 0)
                .DefaultIfEmpty(0)
                .Max();

            return $"R{(maxNumber + 1):00}"; // format 2 digit
        }

        // 🔹 Klik tombol edit
        private async void OnEditClicked(object sender, EventArgs e)
        {
            if (sender is Button button && button.CommandParameter is RuanganModel ruangan)
            {
                selectedOldId = ruangan.Ruangan_ID;
                EntryNamaRuangan.Text = ruangan.NamaRuangan;

                await MainScrollView.ScrollToAsync(0, 0, true);
            }
        }

        private async void OnDeleteClicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is RuanganModel ruangan)
            {
                bool confirm = await DisplayAlert("Konfirmasi",
                    $"Apakah Anda yakin ingin menghapus ruangan {ruangan.NamaRuangan} ({ruangan.Ruangan_ID})?",
                    "Ya", "Batal");

                if (!confirm)
                    return;

                try
                {
                    // 🔹 Buat URL endpoint DELETE
                    var url = $"{BaseUrl}/{ruangan.Ruangan_ID}";
                    System.Diagnostics.Debug.WriteLine($"[DEBUG] DELETE URL: {url}");

                    // 🔹 Kirim request DELETE ke API
                    var result = await _httpClient.DeleteAsync(url);

                    // 🔹 Log hasil response ke Output Window
                    System.Diagnostics.Debug.WriteLine($"[DEBUG] HTTP Status: {result.StatusCode}");
                    System.Diagnostics.Debug.WriteLine($"[DEBUG] IsSuccessStatusCode: {result.IsSuccessStatusCode}");
                    var responseContent = await result.Content.ReadAsStringAsync();
                    System.Diagnostics.Debug.WriteLine($"[DEBUG] Response Content: {responseContent}");

                    // 🔹 Cek hasil respon
                    if (result.IsSuccessStatusCode)
                    {
                        await DisplayAlert("Sukses", "✅ Ruangan berhasil dihapus.", "OK");
                        LoadData(); // refresh daftar ruangan
                    }
                    else
                    {
                        // 🔹 Jika gagal, coba deteksi apakah karena foreign key constraint
                        string msg = responseContent.Contains("conflicted") || responseContent.Contains("REFERENCE")
                            ? "❌ Ruangan tidak dapat dihapus karena masih digunakan di tabel lain."
                            : "❌ Gagal menghapus ruangan.";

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
            EntryNamaRuangan.Text = string.Empty;
        }

        // 🔹 Model ruangan
        public class RuanganModel
        {
            public string Ruangan_ID { get; set; }
            public string NamaRuangan { get; set; }
        }

        // 🔹 Response API
        public class ApiResponse
        {
            public int StatusCode { get; set; }
            public string Message { get; set; }
            public RuanganModel[] Data { get; set; }
        }
    }
}
