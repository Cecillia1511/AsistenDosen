using AsistenDosen.MAUI.Models;
using AsistenDosen.MAUI.ViewModels;
using Newtonsoft.Json;

namespace AsistenDosen.MAUI.ViewsMahasiswa;

public partial class PendaftaranAsdosMHS : ContentPage
{
    private readonly PendaftaranViewModel _viewModel;
    public PendaftaranAsdosMHS()
    {
        InitializeComponent();
        _viewModel = new PendaftaranViewModel();
        BindingContext = _viewModel;

        // 🧠 Ambil data user dari Preferences
        LoadUserDataFromPreferences();

        matkulSI.ItemsSource = _viewModel.MatkulSIList;
        matkulTI.ItemsSource = _viewModel.MatkulTIList;
    }

    private void LoadUserDataFromPreferences()
    {
        try
        {
            var email = Preferences.Get("email", string.Empty);
            var nama = Preferences.Get("nama", string.Empty);
            var nim = Preferences.Get("NIM", string.Empty);

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(nama))
            {
                System.Diagnostics.Debug.WriteLine("[WARN] ⚠ Data user tidak ditemukan di Preferences.");
            }

            _viewModel.EmailMahasiswa = email;
            _viewModel.NamaMahasiswa = nama;
            _viewModel.NimMahasiswa = nim;

            System.Diagnostics.Debug.WriteLine($"[DEBUG] ✅ Data user diambil: {nama} ({nim}) - {email}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ERROR] Gagal ambil data user: {ex.Message}");
        }
    }


    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            using var client = new HttpClient { BaseAddress = new Uri("https://localhost:44356/") };
            var response = await client.GetAsync("api/pendaftaran/tahun-akademik-active");
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var active = JsonConvert.DeserializeObject<TahunAkademikItem>(json);

            if (active != null)
            {
                // update label & ID di ViewModel
                _viewModel.TahunAkademikLabel = active.Label;
                _viewModel.SelectedTahunAkademikId = active.Id;

                // load matkul sesuai Tahun Akademik aktif
                await _viewModel.LoadMatkulByTahunAsync(active.Id);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Gagal load Tahun Akademik: {ex.Message}", "OK");
        }
    }



    private void OnToggleProdiDropdownClicked(object sender, EventArgs e)
    {
        _viewModel.IsProdiDropdownVisible = !_viewModel.IsProdiDropdownVisible;
    }

    private void OnProdiSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is string selected)
        {
            _viewModel.SelectedProdiText = selected;
            _viewModel.IsProdiDropdownVisible = false;
        }
    }

    private void OnTogglePengalamanDropdownClicked(object sender, EventArgs e)
    {
        _viewModel.IsPengalamanDropdownVisible = !_viewModel.IsPengalamanDropdownVisible;
    }

    private void OnPengalamanSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is string selected)
        {
            _viewModel.SelectedPengalamanText = selected;
            _viewModel.IsPengalamanDropdownVisible = false;
        }
    }

    private void OnMatkulSICheckedChanged(object sender, CheckedChangedEventArgs e)
    {
        var checkbox = sender as CheckBox;
        var item = (checkbox?.BindingContext as MatkulItem);

        if (item != null)
        {
            if (e.Value)
                _viewModel.SelectedMatkulSI.Add(item.KodeMK);  // ✅ simpan kode
            else
                _viewModel.SelectedMatkulSI.Remove(item.KodeMK);
        }
    }

    private void OnMatkulTICheckedChanged(object sender, CheckedChangedEventArgs e)
    {
        var checkbox = sender as CheckBox;
        var item = (checkbox?.BindingContext as MatkulItem);

        if (item != null)
        {
            if (e.Value)
                _viewModel.SelectedMatkulTI.Add(item.KodeMK);  // ✅ simpan kode
            else
                _viewModel.SelectedMatkulTI.Remove(item.KodeMK);
        }
    }


    // ==========================
    // File Upload
    // ==========================
    private async void OnUploadCVClicked(object sender, EventArgs e)
    {
        var file = await FilePicker.Default.PickAsync(new PickOptions
        {
            PickerTitle = "Pilih file CV",
            FileTypes = FilePickerFileType.Pdf
        });
        if (file != null)
        {
            _viewModel.CVFile = file;
            _viewModel.CVFileName = file.FileName;
        }
    }

    private async void OnUploadSuratClicked(object sender, EventArgs e)
    {
        var file = await FilePicker.Default.PickAsync(new PickOptions
        {
            PickerTitle = "Pilih file Surat Lamaran",
            FileTypes = FilePickerFileType.Pdf
        });
        if (file != null)
        {
            _viewModel.SuratFile = file;
            _viewModel.SuratFileName = file.FileName;
        }
    }

    private async void OnUploadTranskripClicked(object sender, EventArgs e)
    {
        var file = await FilePicker.Default.PickAsync(new PickOptions
        {
            PickerTitle = "Pilih file Transkrip",
            FileTypes = FilePickerFileType.Pdf
        });
        if (file != null)
        {
            _viewModel.TranskripFile = file;
            _viewModel.TranskripFileName = file.FileName;
        }
    }

    // ==========================
    // Submit Form
    // ==========================
    private async void OnSubmitClicked(object sender, EventArgs e)
    {
        try
        {
            // 🧩 Validasi sederhana dulu
            if (string.IsNullOrWhiteSpace(nimEntry.Text) || string.IsNullOrWhiteSpace(namaEntry.Text))
            {
                await DisplayAlert("Error ⚠️", "NIM dan Nama harus diisi.", "OK");
                return;
            }

            if (string.IsNullOrEmpty(_viewModel.SelectedTahunAkademikId))
            {
                await DisplayAlert("Error ⚠️", "Tahun Akademik harus dipilih.", "OK");
                return;
            }

            // 🚀 Kirim data ke ViewModel
            bool sukses = await _viewModel.SubmitFormAsync(
                nimEntry.Text,
                namaEntry.Text,
                gmailEntry.Text ?? "",
                telpEntry.Text ?? "",
                videoEntry.Text ?? ""
            );

            // ✅ Kalau sukses → reset form
            if (sukses)
            {
                ResetForm();
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error 💥", $"Terjadi kesalahan: {ex.Message}", "OK");
        }
    }

    private void ResetForm()
    {
        nimEntry.Text = "";
        namaEntry.Text = "";
        gmailEntry.Text = "";
        telpEntry.Text = "";
        videoEntry.Text = "";

        _viewModel.SelectedProdiText = "Pilih Program Studi";
        _viewModel.SelectedPengalamanText = "Pilih Pengalaman";

        _viewModel.SelectedMatkulSI.Clear();
        _viewModel.SelectedMatkulTI.Clear();

        _viewModel.CVFile = null;
        _viewModel.SuratFile = null;
        _viewModel.TranskripFile = null;

        _viewModel.CVFileName = "Klik untuk upload CV";
        _viewModel.SuratFileName = "Klik untuk upload Surat Lamaran";
        _viewModel.TranskripFileName = "Klik untuk upload Transkrip";
    }

}