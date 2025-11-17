using AsistenDosen.MAUI.Models;
using AsistenDosen.MAUI.ViewModels;
using Microsoft.Maui.Storage;
using Newtonsoft.Json;
using System.Text;

namespace AsistenDosen.MAUI.ViewsKoordinator;

public partial class PendaftaranAsistenDosen : ContentPage
{
    private readonly PendaftaranViewModel _viewModel;

    public PendaftaranAsistenDosen()
    {
        InitializeComponent();
        _viewModel = new PendaftaranViewModel();
        BindingContext = _viewModel;

        // Bind mata kuliah ke CollectionView / ComboBox
        matkulSI.ItemsSource = _viewModel.MatkulSIList;
        matkulTI.ItemsSource = _viewModel.MatkulTIList;
    }

    // ==========================
    // Tahun Akademik
    // ==========================
    private async void OnTahunAkademikSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is TahunAkademikItem selected)
        {
            _viewModel.TahunAkademikLabel = selected.Label;
            _viewModel.SelectedTahunAkademikId = selected.Id;
            _viewModel.IsTahunAkademikDropdownVisible = false;

            // Load matkul via ViewModel
            await _viewModel.LoadMatkulByTahunAsync(selected.Id);
        }
    }

    private async void OnSaveTahunAkademikClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(_viewModel.SelectedTahunAkademikId))
        {
            await DisplayAlert("Error", "Pilih Tahun Akademik terlebih dahulu", "OK");
            return;
        }

        try
        {
            using var client = new HttpClient { BaseAddress = new Uri("https://localhost:44356/") };

            // bikin payload JSON sesuai TahunAkademikRequest
            var payload = new
            {
                TahunAkademik_ID = _viewModel.SelectedTahunAkademikId
            };

            var json = JsonConvert.SerializeObject(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            // panggil endpoint yang benar
            var response = await client.PostAsync("api/pendaftaran/set-tahun-akademik", content);
            response.EnsureSuccessStatusCode();

            await DisplayAlert("Sukses", $"Tahun Akademik {_viewModel.TahunAkademikLabel} berhasil diset!", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Gagal menyimpan: {ex.Message}", "OK");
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
            // Validasi
            if (string.IsNullOrWhiteSpace(nimEntry.Text) || string.IsNullOrWhiteSpace(namaEntry.Text))
            {
                await DisplayAlert("Error", "NIM dan Nama harus diisi", "OK");
                return;
            }

            if (string.IsNullOrEmpty(_viewModel.SelectedTahunAkademikId))
            {
                await DisplayAlert("Error", "Tahun Akademik harus dipilih", "OK");
                return;
            }

            await _viewModel.SubmitFormAsync(
                nimEntry.Text,
                namaEntry.Text,
                gmailEntry.Text ?? "",
                telpEntry.Text ?? "",
                videoEntry.Text ?? ""
            );

            await DisplayAlert("Sukses", "Formulir berhasil dikirim!", "OK");
            ResetForm();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Terjadi kesalahan: {ex.Message}", "OK");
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
        _viewModel.SelectedTahunAkademikId = null;
        _viewModel.TahunAkademikLabel = "Pilih Tahun Akademik";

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
