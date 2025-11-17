using System.Text.Json;

namespace AsistenDosen.MAUI.ViewsKoordinator;

public partial class RekrutmenEditor : ContentPage
{
    private string posterFilePath;

    public RekrutmenEditor()
	{
        InitializeComponent();
        LoadRekrutmen();
    }

    private void LoadRekrutmen()
    {
        try
        {
            string jsonFile = Path.Combine(FileSystem.Current.AppDataDirectory, "rekrutmen.json");

            if (!File.Exists(jsonFile))
            {
                return;
            }

            string json = File.ReadAllText(jsonFile);
            var data = JsonSerializer.Deserialize<RekrutmenData>(json);

            if (data != null)
            {
                // Tampilkan poster
                if (File.Exists(data.Poster))
                {
                    posterFilePath = data.Poster;
                    posterImage.Source = ImageSource.FromFile(data.Poster);
                }

                // Tampilkan data di editor
                deskripsiEditor.Text = data.Deskripsi;
                tanggalPenting.Text = data.TanggalPenting;
                persyaratanEditor.Text = data.Persyaratan;
                contactPraktikum.Text = data.Kontak;
            }
        }
        catch (Exception ex)
        {
            DisplayAlert("Error", $"Gagal memuat data rekrutmen: {ex.Message}", "OK");
        }
    }

    private async void OnUploadPosterClicked(object sender, EventArgs e)
    {
        try
        {
            var result = await FilePicker.Default.PickAsync(new PickOptions
            {
                FileTypes = FilePickerFileType.Images,
                PickerTitle = "Pilih Poster Rekrutmen"
            });

            if (result != null)
            {
                posterFilePath = result.FullPath;

                // Baca stream ke memory agar file asli bisa ditutup
                using var stream = await result.OpenReadAsync();
                var ms = new MemoryStream();
                await stream.CopyToAsync(ms);
                ms.Position = 0;

                posterImage.Source = ImageSource.FromStream(() => new MemoryStream(ms.ToArray()));
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Gagal memilih gambar: {ex.Message}", "OK");
        }
    }


    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(posterFilePath))
        {
            await DisplayAlert("Error", "Harap upload poster terlebih dahulu.", "OK");
            return;
        }

        try
        {
            // Folder tujuan copy poster
            string postersFolder = Path.Combine(FileSystem.Current.AppDataDirectory, "Posters");
            if (!Directory.Exists(postersFolder))
                Directory.CreateDirectory(postersFolder);

            string fileName = Path.GetFileName(posterFilePath);
            string destPath = Path.Combine(postersFolder, fileName);

            // Copy file poster
            File.Copy(posterFilePath, destPath, true);

            // Buat objek data rekrutmen
            var rekrutmenData = new
            {
                Poster = destPath,
                Deskripsi = deskripsiEditor.Text,
                TanggalPenting = tanggalPenting.Text,
                Persyaratan = persyaratanEditor.Text,
                Kontak = contactPraktikum.Text
            };

            // Simpan ke file JSON
            string jsonFile = Path.Combine(FileSystem.Current.AppDataDirectory, "rekrutmen.json");
            string json = JsonSerializer.Serialize(rekrutmenData, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(jsonFile, json);

            await DisplayAlert("Sukses", "Data rekrutmen berhasil disimpan.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Gagal menyimpan data: {ex.Message}", "OK");
        }
    }

    private async void OnReadClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new RekrutmenPreview());
    }

    private async void OnDaftarClicked(object sender, EventArgs e)
    {
        // Navigasi ke halaman PendaftaranAsistenDosen.xaml
        await Navigation.PushAsync(new PendaftaranAsistenDosen());
    }


    public class RekrutmenData
    {
        public string Poster { get; set; }
        public string Deskripsi { get; set; }
        public string TanggalPenting { get; set; }
        public string Persyaratan { get; set; }
        public string Kontak { get; set; }
    }

}