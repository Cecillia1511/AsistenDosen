using AsistenDosen.MAUI.ViewModels;
using System.Diagnostics;

namespace AsistenDosen.MAUI.ViewsMahasiswa;

public partial class MenentukanJadwal : ContentPage
{
    private readonly PendaftaranViewModel _viewModel;

    public MenentukanJadwal()
    {
        InitializeComponent();
        BindingContext = new PendaftaranViewModel();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        var vm = BindingContext as PendaftaranViewModel;
        if (vm != null)
        {
            // 1️⃣ Ambil email dari Preferences
            var email = Preferences.Get("email", string.Empty);
            if (!string.IsNullOrEmpty(email))
            {
                // 2️⃣ Set MahasiswaEmail di ViewModel
                vm.MahasiswaEmail = email;

                // 3️⃣ Otomatis isi NIM dari email (sesuai logic di SimpanJadwal)
                if (string.IsNullOrEmpty(vm.MahasiswaNIM))
                {
                    var atIndex = email.IndexOf('@');
                    if (atIndex > 0)
                    {
                        var parts = email.Substring(0, atIndex).Split('.');
                        vm.MahasiswaNIM = parts.Last();
                    }
                }

                Debug.WriteLine($"Email di OnAppearing: {vm.MahasiswaEmail}");
                Debug.WriteLine($"NIM di OnAppearing: {vm.MahasiswaNIM}");
            }
        }
    }


}