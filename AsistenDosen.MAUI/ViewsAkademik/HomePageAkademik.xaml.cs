using AsistenDosen.MAUI.ViewModels;
using AsistenDosen.MAUI.Services;
using System.Collections.ObjectModel;
using AsistenDosen.Maui.Models;

namespace AsistenDosen.MAUI.ViewsAkademik;

public partial class HomePageAkademik : ContentPage
{
    private HomePageAkademikViewModel Vm => BindingContext as HomePageAkademikViewModel;

    public HomePageAkademik()
    {
        InitializeComponent();

        // Inject service ke ViewModel dan set sebagai BindingContext
        BindingContext = new HomePageAkademikViewModel(
            new JadwalService(App.Configuration),
            new TahunAkademikService(App.Configuration)
        );
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (Vm != null)
            await Vm.InitializeAsync();
    }

    private async void OnTahunSelected(object sender, SelectionChangedEventArgs e)
    {
        if (Vm == null) return;

        if (e.CurrentSelection.FirstOrDefault() is JadwalOption selected)
        {
            Vm.SelectedTahunAkademik = selected;
            Vm.IsTahunDropdownVisible = false;
            await Vm.LoadJadwalAsync();
        }
    }

    // Event handler untuk search
    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        if (Vm == null) return;

        var keyword = e.NewTextValue ?? string.Empty;
        Vm.ApplyFilters(keyword);
    }


    private void OnProdiSelected(object sender, SelectionChangedEventArgs e)
    {
        if (Vm == null) return;

        if (e.CurrentSelection.FirstOrDefault() is string selected)
        {
            Vm.SelectedProdi = selected;
            Vm.IsProdiDropdownVisible = false;

            Vm.ApplyFilters(Vm.TahunAkademikSearchText);
        }
    }

    private async void OnEditButtonClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.BindingContext is JadwalTampil selectedJadwal)
        {
            // Normalisasi nilai asisten
            string a1 = selectedJadwal.Asisten1?.Trim();
            string a2 = selectedJadwal.Asisten2?.Trim();

            bool adaAsisten =
                (!string.IsNullOrWhiteSpace(a1) && a1 != "-") ||
                (!string.IsNullOrWhiteSpace(a2) && a2 != "-");

            // Debug log biar gampang ngecek
            System.Diagnostics.Debug.WriteLine($"[DEBUG] Edit JadwalID={selectedJadwal.JadwalID}, A1={a1}, A2={a2}, AdaAsisten={adaAsisten}");

            if (adaAsisten)
            {
                await DisplayAlert(
                    "Tidak Bisa Diedit",
                    "Jadwal ini sudah memiliki asisten, sehingga tidak dapat diubah.",
                    "OK"
                );
                return;
            }

            // Kalau aman, lanjut buka halaman edit
            var editPage = new EditJadwal(selectedJadwal.JadwalID);
            await Navigation.PushAsync(editPage);
        }
    }

    private readonly HttpClient _httpClient = new()
    {
        BaseAddress = new Uri("https://localhost:44356/api/Jadwal/")
    };

    private async void OnDeleteButtonClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.BindingContext is JadwalTampil selectedJadwal)
        {
            // 🔹 Normalisasi nilai asisten
            string a1 = selectedJadwal.Asisten1?.Trim();
            string a2 = selectedJadwal.Asisten2?.Trim();

            bool adaAsisten =
                (!string.IsNullOrWhiteSpace(a1) && a1 != "-") ||
                (!string.IsNullOrWhiteSpace(a2) && a2 != "-");

            // 🔹 Kalau sudah ada asisten, tidak bisa dihapus
            if (adaAsisten)
            {
                await DisplayAlert(
                    "Tidak Bisa Dihapus",
                    "Jadwal ini sudah memiliki asisten, sehingga tidak dapat dihapus.",
                    "OK"
                );
                return;
            }

            // 🔹 Konfirmasi pengguna
            bool confirm = await DisplayAlert(
                "Konfirmasi",
                $"Apakah Anda yakin ingin menghapus jadwal {selectedJadwal.NamaMK} ({selectedJadwal.JadwalID})?",
                "Ya", "Batal");

            if (!confirm)
                return;

            try
            {
                // 🔹 Bangun URL dan tampilkan di debug
                var url = $"delete/{selectedJadwal.JadwalID}";
                System.Diagnostics.Debug.WriteLine($"[DEBUG] DELETE URL: {_httpClient.BaseAddress}{url}");

                var response = await _httpClient.DeleteAsync(url);

                // 🔹 Debug hasil respon
                System.Diagnostics.Debug.WriteLine($"[DEBUG] HTTP Status: {response.StatusCode}");
                var content = await response.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"[DEBUG] Response Content: {content}");

                if (response.IsSuccessStatusCode)
                {
                    await DisplayAlert("Sukses", "✅ Jadwal berhasil dihapus.", "OK");
                    await Vm.LoadJadwalAsync(); // refresh data
                }
                else
                {
                    if ((int)response.StatusCode == 409)
                    {
                        await DisplayAlert("Gagal", "⚠️ Jadwal tidak dapat dihapus karena masih digunakan di tabel lain.", "OK");
                    }
                    else
                    {
                        await DisplayAlert("Gagal", "❌ Gagal menghapus jadwal.", "OK");
                    }
                }
            }
            catch (HttpRequestException httpEx)
            {
                System.Diagnostics.Debug.WriteLine($"[HTTP ERROR] {httpEx.Message}");
                await DisplayAlert("Koneksi Error", $"Tidak dapat menghubungi server: {httpEx.Message}", "OK");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EXCEPTION] {ex}");
                await DisplayAlert("Error", $"Terjadi kesalahan: {ex.Message}", "OK");
            }
        }
    }



}
