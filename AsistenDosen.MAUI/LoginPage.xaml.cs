using AsistenDosen.MAUI.ViewModels;

namespace AsistenDosen.MAUI;

public partial class LoginPage : ContentPage
{
    public LoginPage()
    {
        InitializeComponent();
        BindingContext = new LoginPageViewModel();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is LoginPageViewModel vm)
        {
            vm.ClearCredentials();
        }
    }



}