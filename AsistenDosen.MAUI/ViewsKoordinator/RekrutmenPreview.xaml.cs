using System.Text.Json;

namespace AsistenDosen.MAUI.ViewsKoordinator;

public partial class RekrutmenPreview : ContentPage
{
	public RekrutmenPreview()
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
                DisplayAlert("Info", "Belum ada data rekrutmen yang disimpan.", "OK");
                return;
            }

            string json = File.ReadAllText(jsonFile);
            var data = JsonSerializer.Deserialize<RekrutmenData>(json);

            if (data != null)
            {
                posterImage.Source = ImageSource.FromFile(data.Poster);
                deskripsiLabel.Text = data.Deskripsi;
                tanggalLabel.Text = data.TanggalPenting;
                persyaratanLabel.Text = data.Persyaratan;
                kontakLabel.Text = data.Kontak;
            }
        }
        catch (Exception ex)
        {
            DisplayAlert("Error", $"Gagal memuat data rekrutmen: {ex.Message}", "OK");
        }
    }


    private async void OnDaftarClicked(object sender, EventArgs e)
    {
        // Navigasi ke halaman PendaftaranAsistenDosen.xaml
        await Navigation.PushAsync(new PendaftaranAsistenDosen());
    }

    // Model untuk deserialize JSON
    private class RekrutmenData
    {
        public string Poster { get; set; }
        public string Deskripsi { get; set; }
        public string TanggalPenting { get; set; }
        public string Persyaratan { get; set; }
        public string Kontak { get; set; }
    }
}