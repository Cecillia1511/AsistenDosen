using AsistenDosen.MAUI.Models;
using AsistenDosen.MAUI.ViewModels;
using System.Windows.Input;
using static AsistenDosen.MAUI.ViewModels.AkunAsistenDosenViewModel;

namespace AsistenDosen.MAUI.ViewsKaprodi;

public partial class AsistenDosenData : ContentPage
{
    private AkunAsistenDosenViewModel ViewModel => BindingContext as AkunAsistenDosenViewModel;
    public AsistenDosenData()
	{
		InitializeComponent();
        BindingContext = new AkunAsistenDosenViewModel(UserSession.Current.Role);
    }

    private void OnTahunSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.Count > 0)
        {
            ViewModel.SelectedTahunAkademik = e.CurrentSelection[0] as TahunAkademikItem;
            ViewModel.IsTahunDropdownVisible = false;
        }
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        ViewModel.SearchText = e.NewTextValue;
    }

}