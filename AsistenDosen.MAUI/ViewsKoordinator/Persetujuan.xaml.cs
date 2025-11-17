using AsistenDosen.MAUI.Models;
using AsistenDosen.MAUI.ViewModels;
using static AsistenDosen.MAUI.ViewModels.PersetujuanViewModel;

namespace AsistenDosen.MAUI.ViewsKoordinator;

public partial class Persetujuan : ContentPage
{
    private PersetujuanViewModel ViewModel => BindingContext as PersetujuanViewModel;

    public Persetujuan()
    {
        InitializeComponent();
        BindingContext = new PersetujuanViewModel();
    }

    private async void OnTahunSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is TahunAkademikItem selected)
        {
            ViewModel.SelectedTahunAkademik = selected;
            ViewModel.IsTahunDropdownVisible = false;

            await ViewModel.LoadPengajuanAsync(selected.Id);
        }
    }

}
