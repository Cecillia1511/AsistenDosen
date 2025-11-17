using AsistenDosen.MAUI.Models;
using AsistenDosen.MAUI.ViewModels;
using AsistenDosen.MAUI.ViewsKoordinator;

namespace AsistenDosen.MAUI.ViewsKaprodi;

public partial class DetailAsistenPage2 : ContentPage
{
    private readonly AsistenDosenModel _asisten;
    private readonly string _tahunAkademikId;

    public DetailAsistenPage2(AsistenDosenModel asisten, string tahunAkademikId)
    {
        InitializeComponent();

        // Pastikan asisten tidak null
        if (asisten == null)
        {
            Application.Current.MainPage.DisplayAlert("Error", "Data asisten tidak ditemukan.", "OK");
            return;
        }

        _asisten = asisten; // simpan data asisten

        var vm = new DetailAsistenPageViewModel(asisten, tahunAkademikId);
        BindingContext = vm;
        _tahunAkademikId = tahunAkademikId;
    }

    private async void OnRekapButtonClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new RekapAsisten(_asisten.NIM, _tahunAkademikId));
    }

}