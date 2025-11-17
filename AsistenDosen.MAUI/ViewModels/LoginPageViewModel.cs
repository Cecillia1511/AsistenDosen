using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AsistenDosen.Maui.Models;
using AsistenDosen.MAUI.ViewsAkademik;
using AsistenDosen.MAUI.ViewsMahasiswa;
using AsistenDosen.MAUI.ViewsKaprodi;
using AsistenDosen.MAUI.ViewsKoordinator;
using Newtonsoft.Json;
using System.Net.Http.Json;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Networking;
using AsistenDosen.Maui;
using static AsistenDosen.MAUI.ViewModels.AkunAsistenDosenViewModel;
namespace AsistenDosen.MAUI.ViewModels
{
    public partial class LoginPageViewModel : ObservableObject
    {
        [ObservableProperty]
        private string _username;

        [ObservableProperty]
        private string _password;

        private readonly ILoginRepository loginService = new LoginService();

        [RelayCommand]
        public async Task SignInAsync()
        {
            if (!IsNetworkAvailable())
            {
                await ShowAlert("Network Error", "No internet connection");
                return;
            }

            if (!AreCredentialsValid())
            {
                await ShowAlert("Error", "All fields are required");
                return;
            }

            try
            {
                var user = await loginService.Login(Username, Password);

                if (user == null)
                {
                    await ShowAlert("Login Failed", "Username or Password is Incorrect");
                    return;
                }

                Preferences.Set("UserRole", user.Role.ToLower());
                App.user = user;

                SaveUserSession(user);
                System.Diagnostics.Debug.WriteLine($"[DEBUG] Role from server: '{user.Role}'");

                if (string.IsNullOrWhiteSpace(user.Role))
                {
                    await ShowAlert("Login Failed", "Invalid role or user data");
                    return;
                }

                UserSession.Current.Username = user.Username;
                UserSession.Current.Role = user.Role;
                System.Diagnostics.Debug.WriteLine($"[DEBUG] UserSession.Role: '{UserSession.Current.Role}'");


                NavigateByRole(user.Role);
            }
            catch (Exception ex)
            {
                await ShowAlert("Error", $"Something went wrong:\n{ex.Message}");
            }
        }

        [RelayCommand]
        public async Task SignUpAsync()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("[SIGN UP] Navigasi ke RegisterMahasiswa dimulai – coba Shell Route");

                // Coba Shell Route dulu
                var registerPage = new RegisterMahasiswa();
                await Application.Current.MainPage.Navigation.PushAsync(registerPage);

                ClearCredentials();
                System.Diagnostics.Debug.WriteLine("[SIGN UP] Shell Route berhasil");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SIGN UP] Shell Route Error: {ex.Message} – Fallback ke PushAsync");

                // FALLBACK: PushAsync dengan check Navigation available
                try
                {
                    if (Application.Current.MainPage.Navigation == null)
                    {
                        System.Diagnostics.Debug.WriteLine("[SIGN UP] Navigation null – wrap MainPage dengan NavigationPage");
                        // Quick fix: Wrap manual (tapi ini one-time, better setup di App.xaml.cs)
                        Application.Current.MainPage = new NavigationPage(Application.Current.MainPage);
                    }

                    var registerPage = new RegisterMahasiswa();
                    await Application.Current.MainPage.Navigation.PushAsync(registerPage);

                    ClearCredentials();
                    System.Diagnostics.Debug.WriteLine("[SIGN UP] Fallback PushAsync berhasil – sekarang di RegisterMahasiswa");
                }
                catch (Exception innerEx)  // FIX: Name inner exception (bukan anonymous)
                {
                    System.Diagnostics.Debug.WriteLine($"[SIGN UP] Fallback PushAsync Error: {innerEx.Message}");
                    await ShowAlert("Navigation Error", $"Gagal pindah ke Register: {innerEx.Message}. Cek setup app.");
                }
            }
        }

        public void ClearCredentials()
        {
            Username = string.Empty;
            Password = string.Empty;
        }

        private bool IsNetworkAvailable() =>
            Connectivity.Current.NetworkAccess == NetworkAccess.Internet;

        private bool AreCredentialsValid() =>
            !string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(Password);

        private async Task ShowAlert(string title, string message)
        {
            await Application.Current.MainPage.DisplayAlert(title, message, "OK");
        }

        private void SaveUserSession(User user)
        {
            System.Diagnostics.Debug.WriteLine("=== [DEBUG] Menyimpan session user ke Preferences ===");

            string userJson = JsonConvert.SerializeObject(user);
            Preferences.Set(nameof(App.user), userJson);
            Preferences.Set("nama", user.Name);
            Preferences.Set("email", user.Email);
            Preferences.Set("UserRole", user.Role.ToLower());

            string nimExtracted = "";
            if (!string.IsNullOrWhiteSpace(user.Email) && user.Email.Contains("@"))
            {
                try
                {
                    var beforeAt = user.Email.Split('@')[0];
                    var parts = beforeAt.Split('.');
                    if (parts.Length > 1 && parts.Last().All(char.IsDigit))
                    {
                        nimExtracted = parts.Last();
                        System.Diagnostics.Debug.WriteLine($"[DEBUG] ✅ NIM diekstrak dari email: {nimExtracted}");
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[ERROR] Gagal parsing NIM dari email: {ex.Message}");
                }
            }

            // ✅ Simpan NIM jika berhasil diekstrak, kalau tidak fallback ke Username
            if (!string.IsNullOrEmpty(nimExtracted))
            {
                Preferences.Set("NIM", nimExtracted);
                System.Diagnostics.Debug.WriteLine($"[DEBUG] ✅ NIM disimpan: {nimExtracted}");
            }
            else if (!string.IsNullOrWhiteSpace(user.Username))
            {
                Preferences.Set("NIM", user.Username.Trim());
                System.Diagnostics.Debug.WriteLine($"[DEBUG] ⚠ NIM tidak bisa diekstrak — fallback ke Username: {user.Username}");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("[WARN] ⚠ Username kosong, NIM tidak tersimpan di Preferences.");
            }

            Preferences.Set("Username", user.Username ?? "");
            App.user = user;
        }


        private async void NavigateByRole(string role)
        {
            System.Diagnostics.Debug.WriteLine($"[DEBUG] Role from server: '{role}'");
            switch (role.ToLower())
            {
                case "koordinator":
                    Application.Current.MainPage = new AppShellKoordinator();
                    break;
                case "asisten dosen":
                    Application.Current.MainPage = new AppShellAsistenDosen();
                    break;
                case "akademik":
                    Application.Current.MainPage = new AppShellAkademik();
                    break;
                case "kaprodi":
                    Application.Current.MainPage = new AppShellKaprodi();
                    break;
                case "mahasiswa":
                    Application.Current.MainPage = new AppShellMahasiswa();
                    break;
                default:
                    await ShowAlert("Role Error", $"Unknown role: {role}");
                    break;
            }
        }


        [RelayCommand]
        public async Task ForgotPasswordAsync()
        {
            try
            {
                // Navigasi langsung ke halaman lupa password
                var forgotPage = new ForgotPasswordPage();
                await Application.Current.MainPage.Navigation.PushAsync(forgotPage);
            }
            catch (Exception ex)
            {
                await ShowAlert("Navigation Error", $"Gagal membuka halaman lupa password: {ex.Message}");
            }
        }


    }

}
