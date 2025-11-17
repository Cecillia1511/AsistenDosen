using Microsoft.Maui.Controls;
using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace AsistenDosen.MAUI
{
    public partial class ForgotPasswordPage : ContentPage
    {
        private readonly string apiUrl = "https://localhost:44356/api/users/auth/forgot-password";

        public ForgotPasswordPage()
        {
            InitializeComponent();
        }

        private async void OnSendClicked(object sender, EventArgs e)
        {
            string username = UsernameEntry.Text?.Trim();
            string email = EmailEntry.Text?.Trim();

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(email))
            {
                await DisplayAlert("Error", "Username dan Email harus diisi.", "OK");
                return;
            }

            var requestData = new
            {
                username = username,
                email = email
            };

            try
            {
                using (var client = new HttpClient())
                {
                    string json = JsonConvert.SerializeObject(requestData);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    var response = await client.PostAsync(apiUrl, content);

                    string responseBody = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        await DisplayAlert("Berhasil ✅", "Permintaan reset password berhasil dikirim. Silakan cek email Anda.", "OK");
                        await Navigation.PopAsync();
                    }
                    else
                    {
                        await DisplayAlert("Gagal ❌", "Terjadi kesalahan saat memproses permintaan Anda. Silakan periksa kembali data yang dimasukkan.", "OK");
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error ⚠️", "Terjadi kesalahan, periksa koneksi internet Anda, lalu coba lagi.", "OK");
            }
        }

        private async void OnBackToLoginClicked(object sender, EventArgs e)
        {
            await Navigation.PopAsync();
        }
    }
}
