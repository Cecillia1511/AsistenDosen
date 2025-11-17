using AsistenDosen.Maui.Models;
using AsistenDosen.MAUI.ViewModels;

namespace AsistenDosen.MAUI.ViewsKaprodi;

public partial class JadwalPerkuliahan : ContentPage
{
    private HomePageAkademikViewModel Vm => BindingContext as HomePageAkademikViewModel;

    public JadwalPerkuliahan()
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

}