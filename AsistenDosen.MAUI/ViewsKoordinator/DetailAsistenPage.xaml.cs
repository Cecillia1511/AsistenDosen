using AsistenDosen.MAUI.Models;
using AsistenDosen.MAUI.ViewModels;

namespace AsistenDosen.MAUI.ViewsKoordinator;

public partial class DetailAsistenPage : ContentPage
{
    private readonly AsistenDosenModel _asisten; // simpan asisten biar bisa diakses tombol
    private readonly string _tahunAkademikId;

    public DetailAsistenPage(AsistenDosenModel asisten, string tahunAkademikId)
    {
        InitializeComponent();

        // Pastikan asisten tidak null
        if (asisten == null)
        {
            Application.Current.MainPage.DisplayAlert("Error", "Data asisten tidak ditemukan.", "OK");
            return;
        }

        _asisten = asisten;
        _tahunAkademikId = tahunAkademikId;

        var vm = new DetailAsistenPageViewModel(asisten, tahunAkademikId);
        BindingContext = vm;
        _tahunAkademikId = tahunAkademikId;
    }

    private async void OnPresensiButtonClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new PresensiAsisten(_asisten.NIM, _asisten.TahunAkademikId));
    }

    private async void OnRekapButtonClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new RekapAsisten(_asisten.NIM, _asisten.TahunAkademikId));
    }

}
