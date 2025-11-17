using AsistenDosen.MAUI.ViewModels;
using Microsoft.Maui.Controls;
using Newtonsoft.Json;
using Syncfusion.Maui.Toolkit.Carousel;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using static AsistenDosen.MAUI.ViewModels.AkunAsistenDosenViewModel;

namespace AsistenDosen.MAUI.ViewsKoordinator
{
    public partial class AkunAsistenDosen : ContentPage
    {
        private AkunAsistenDosenViewModel ViewModel => BindingContext as AkunAsistenDosenViewModel;

        private readonly HttpClient _client = new HttpClient();
        private ObservableCollection<PendaftarItem> _hasilPencarian = new();

        public AkunAsistenDosen()
        {
            InitializeComponent();
            BindingContext = new AkunAsistenDosenViewModel(UserSession.Current.Role);
            listNama.ItemsSource = _hasilPencarian;
        }

        // ================================
        // MODEL DATA UNTUK PENDAFTAR
        // ================================
        public class PendaftarItem
        {
            [JsonProperty("nim")]
            public string NIM { get; set; }

            [JsonProperty("nama")]
            public string Nama { get; set; }

            [JsonProperty("email")]
            public string Email { get; set; }
        }

        public class ApiResponse
        {
            [JsonProperty("statusCode")]
            public int StatusCode { get; set; }

            [JsonProperty("message")]
            public string Message { get; set; }

            [JsonProperty("data")]
            public ObservableCollection<PendaftarItem> Data { get; set; }
        }

        // ==================================
        // SAAT USER MENGETIK NAMA (SEARCH)
        // ==================================
        private async void OnNamaTextChanged(object sender, TextChangedEventArgs e)
        {
            string keyword = e.NewTextValue?.Trim();

            // Sembunyikan dropdown jika kosong
            if (string.IsNullOrWhiteSpace(keyword))
            {
                dropdownNama.IsVisible = false;
                _hasilPencarian.Clear();
                return;
            }

            try
            {
                var url = $"https://localhost:44356/api/asistendosen/search?nama={Uri.EscapeDataString(keyword)}";
                var response = await _client.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                {
                    dropdownNama.IsVisible = false;
                    return;
                }

                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<ApiResponse>(json);

                _hasilPencarian.Clear();

                if (result?.StatusCode == 200 && result.Data != null && result.Data.Any())
                {
                    foreach (var item in result.Data)
                        _hasilPencarian.Add(item);

                    dropdownNama.IsVisible = true;
                }
                else
                {
                    dropdownNama.IsVisible = false;
                }
            }
            catch (Exception ex)
            {
                dropdownNama.IsVisible = false;
                await DisplayAlert("Error", $"Gagal mengambil data: {ex.Message}", "OK");
            }
        }

        // ==================================
        // SAAT USER PILIH NAMA DARI DROPDOWN
        // ==================================
        private void OnNamaDipilih(object sender, Microsoft.Maui.Controls.SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.FirstOrDefault() is PendaftarItem selected)
            {
                namaEntry.Text = selected.Nama;
                usernameEntry.Text = selected.NIM?.Trim();
                gmailEntry.Text = selected.Email;

                dropdownNama.IsVisible = false;
                listNama.SelectedItem = null; // Reset selection
            }
        }

        // ==================================
        // SAAT TOMBOL TAMBAH AKUN DITEKAN
        // ==================================
        private async void OnTambahAkunClicked(object sender, EventArgs e)
        {
            string nim = usernameEntry.Text?.Trim() ?? string.Empty;
            string nama = namaEntry.Text?.Trim() ?? string.Empty;
            string email = gmailEntry.Text?.Trim() ?? string.Empty;
            string password = passwordEntry.Text?.Trim() ?? string.Empty;

            if (string.IsNullOrEmpty(nim) || string.IsNullOrEmpty(nama) ||
                string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                await DisplayAlert("Peringatan", "Lengkapi semua field terlebih dahulu!", "OK");
                return;
            }

            try
            {
                // ✅ Samain dengan struktur Postman
                var payload = new
                {
                    Nama = nama,
                    Username = nim,
                    Password = password,
                    Email = email
                };

                var json = JsonConvert.SerializeObject(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _client.PostAsync("https://localhost:44356/api/users/register/asistendosen", content);

                if (response.IsSuccessStatusCode)
                {
                    await DisplayAlert("Sukses", $"Akun untuk {nama} berhasil ditambahkan!", "OK");

                    namaEntry.Text = "";
                    usernameEntry.Text = "";
                    gmailEntry.Text = "";
                    passwordEntry.Text = "";

                    dropdownNama.IsVisible = false;
                }
                else
                {
                    var msg = await response.Content.ReadAsStringAsync();
                    await DisplayAlert("Gagal", $"Gagal menambah akun: {msg}", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Terjadi kesalahan: {ex.Message}", "OK");
            }
        }


        private void OnTahunSelected(object sender, Microsoft.Maui.Controls.SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.Count > 0)
            {
               
                var selectedObj = e.CurrentSelection[0];

                try
                {
                    if (ViewModel != null)
                    {
                        var vmType = ViewModel.GetType();
                        var prop = vmType.GetProperty("SelectedTahunAkademik", BindingFlags.Public | BindingFlags.Instance);
                        if (prop != null && prop.CanWrite)
                        {
                            // Set value menggunakan reflection
                            prop.SetValue(ViewModel, selectedObj);
                        }

                        var propDropdown = vmType.GetProperty("IsTahunDropdownVisible", BindingFlags.Public | BindingFlags.Instance);
                        if (propDropdown != null && propDropdown.CanWrite)
                        {
                            propDropdown.SetValue(ViewModel, false);
                        }
                    }
                }
                catch
                {

                }
            }
        }


        private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            if (ViewModel != null)
            {
                ViewModel.SearchText = e.NewTextValue;
            }
        }
    }
}
