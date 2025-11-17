using AsistenDosen.Maui.ViewModels;

namespace AsistenDosen.MAUI.ViewsMahasiswa;

public partial class RegisterMahasiswa : ContentPage
{
    public RegisterMahasiswa()
    {
        InitializeComponent();
        BindingContext = new RegisterMahasiswaViewModel(Navigation);
    }

    private async void BackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}