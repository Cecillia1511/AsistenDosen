using Microsoft.Maui.Storage;
using System.ComponentModel;
using System.Diagnostics;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using static AsistenDosen.MAUI.ViewModels.AkunAsistenDosenViewModel;
using static AsistenDosen.MAUI.ViewsKoordinator.DataAllUser;

namespace AsistenDosen.MAUI.ViewsKoordinator;

public partial class EditUser : ContentPage
{
    private int _userId;
    public List<string> AvailableRoles { get; set; }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadUserData(_userId);
    }

    public EditUser(int userId)
    {
        InitializeComponent();
        Debug.WriteLine("🟢 [DEBUG] EditUser page initialized");

        // 1️⃣ Inisialisasi role
        AvailableRoles = new List<string>
        {
            "Koordinator", "AsistenDosen", "Akademik", "Kaprodi", "Mahasiswa"
        };
        Debug.WriteLine("🟢 [DEBUG] AvailableRoles loaded: " + string.Join(", ", AvailableRoles));

        // 2️⃣ Set binding context sementara supaya XAML gak kosong
        BindingContext = new UserItems();
        Debug.WriteLine("🟢 [DEBUG] BindingContext set to empty UserItems");

        // 3️⃣ Hubungkan picker ke AvailableRoles
        RolePicker.ItemsSource = AvailableRoles;

        _userId = userId;
        Debug.WriteLine($"🟢 [DEBUG] Received userId = {_userId}");

        // 4️⃣ Load data dari API
        LoadUserData(userId);
    }

    private async void LoadUserData(int userId)
    {
        Debug.WriteLine("🔵 [DEBUG] LoadUserData() called");

        try
        {
            using var client = new HttpClient();
            var url = $"https://localhost:44356/api/Users/User/{userId}";
            Debug.WriteLine($"🔵 [DEBUG] Requesting URL: {url}");

            var response = await client.GetFromJsonAsync<ApiResponse<UserItems>>(url);

            if (response == null || response.Data == null)
            {
                Debug.WriteLine("🔴 [DEBUG] Response null atau data kosong!");
                await DisplayAlert("Error", "API tidak mengembalikan data user.", "OK");
                return;
            }

            var user = response.Data;

            Debug.WriteLine($"🟢 [DEBUG] Data diterima dari API:");
            Debug.WriteLine($"    User_ID: {user.User_ID}");
            Debug.WriteLine($"    Nama: {user.Nama}");
            Debug.WriteLine($"    Username: {user.Username}");
            Debug.WriteLine($"    Password (raw from API): {user.Password}");
            Debug.WriteLine($"    Email: {user.Email}");
            Debug.WriteLine($"    Role: {user.Role}");

            if (BindingContext is UserItems context)
            {
                Debug.WriteLine("🟢 [DEBUG] BindingContext ditemukan, mulai isi data...");

                context.User_ID = user.User_ID;
                context.Nama = user.Nama;
                context.Username = user.Username;

                // IMPORTANT: set null agar tidak mengirim "" ke API saat tidak ingin merubah password
                context.Password = null;

                context.Email = user.Email;
                context.Role = user.Role;
                RolePicker.SelectedItem = user.Role;

                Debug.WriteLine("🟢 [DEBUG] Data berhasil diisi ke BindingContext!");
                Debug.WriteLine($"🟢 [DEBUG] context.Password set to: {(context.Password == null ? "NULL" : "(not null)")}");
            }
            else
            {
                Debug.WriteLine("🔴 [DEBUG] BindingContext BUKAN UserItems — binding gagal!");
                await DisplayAlert("Error", "BindingContext tidak valid", "OK");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine("🔴 [DEBUG] Exception: " + ex);
            await DisplayAlert("Error", $"Gagal memuat data: {ex.Message}", "OK");
        }
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        Debug.WriteLine("🟡 [DEBUG] OnSaveClicked triggered");

        try
        {
            if (BindingContext is not UserItems user)
            {
                Debug.WriteLine("🔴 [DEBUG] BindingContext is NOT UserItems!");
                await DisplayAlert("Error", "BindingContext tidak valid!", "OK");
                return;
            }

            Debug.WriteLine($"🟢 [DEBUG] Preparing update payload for user id {_userId}");
            Debug.WriteLine($"    Nama: {user.Nama}");
            Debug.WriteLine($"    Username: {user.Username}");
            Debug.WriteLine($"    Email: {user.Email}");
            Debug.WriteLine($"    Role: {user.Role}");
            Debug.WriteLine($"    Password present? : {(!string.IsNullOrWhiteSpace(user.Password) ? "YES" : "NO")}");

            using var client = new HttpClient();
            var url = $"https://localhost:44356/api/Users/User/{_userId}";

            // Build JSON dynamically
            var updateModel = new Newtonsoft.Json.Linq.JObject
            {
                ["Nama"] = user.Nama ?? "",
                ["Username"] = user.Username ?? "",
                ["Email"] = user.Email ?? "",
                ["Role"] = user.Role ?? ""
            };

            // Add password only if user entered something (non-empty non-whitespace)
            if (!string.IsNullOrWhiteSpace(user.Password))
            {
                updateModel["Password"] = user.Password;
                Debug.WriteLine("🟡 [DEBUG] Password WILL be sent in payload.");
            }
            else
            {
                Debug.WriteLine("🟡 [DEBUG] Password will NOT be sent (null/empty).");
            }

            // Debug: tampilkan JSON persis yang akan dikirim
            Debug.WriteLine("🟡 [DEBUG] JSON payload to send:");
            Debug.WriteLine(updateModel.ToString(Newtonsoft.Json.Formatting.None));

            var content = new StringContent(updateModel.ToString(), System.Text.Encoding.UTF8, "application/json");

            // Debug: tampilkan content string juga
            var preview = await content.ReadAsStringAsync();
            Debug.WriteLine("🟡 [DEBUG] HTTP content (preview): " + preview);

            var response = await client.PutAsync(url, content);
            Debug.WriteLine($"🟢 [DEBUG] PUT response status: {response.StatusCode}");

            var respBody = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"🟢 [DEBUG] PUT response body: {respBody}");

            if (response.IsSuccessStatusCode)
            {
                Debug.WriteLine("🟢 [DEBUG] Update sukses!");
                await DisplayAlert("Sukses", "Data user berhasil diperbarui!", "OK");
                await Navigation.PopAsync();
            }
            else
            {
                // Jika 400 Bad Request, coba parse kesalahan model validation (jika ada)
                try
                {
                    Debug.WriteLine("🔴 [DEBUG] Server returned error, mencoba parse error details...");
                    Debug.WriteLine(respBody);

                    // Jika server mengirim validation errors JSON (default ASP.NET), tampilkan ringkas
                    var errJson = Newtonsoft.Json.Linq.JObject.Parse(respBody);
                    if (errJson["errors"] != null)
                    {
                        var errors = errJson["errors"]
                            .Children()
                            .SelectMany(p => p.First().Select(t => t.ToString()))
                            .ToList();

                        Debug.WriteLine("🔴 [DEBUG] Validation errors: " + string.Join(" | ", errors));
                        await DisplayAlert("Gagal", "Validasi gagal:\n" + string.Join("\n", errors), "OK");
                    }
                    else
                    {
                        await DisplayAlert("Gagal", $"Terjadi kesalahan saat memperbarui data:\n{respBody}", "OK");
                    }
                }
                catch (Exception parseEx)
                {
                    Debug.WriteLine("🔴 [DEBUG] Gagal parse response body: " + parseEx);
                    await DisplayAlert("Gagal", $"Terjadi kesalahan saat memperbarui data:\n{respBody}", "OK");
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine("🔴 [DEBUG] Exception saat menyimpan: " + ex);
            await DisplayAlert("Error", $"Kesalahan: {ex.Message}", "OK");
        }
    }


    // 🔹 MODEL
    public class UserItems : INotifyPropertyChanged
    {
        private int _userId;
        private string _nama;
        private string _username;
        private string _password;
        private string _email;
        private string _role;

        public int User_ID { get => _userId; set { _userId = value; OnPropertyChanged(); } }
        public string Nama { get => _nama; set { _nama = value; OnPropertyChanged(); } }
        public string Username { get => _username; set { _username = value; OnPropertyChanged(); } }
        public string? Password { get => _password; set { _password = value; OnPropertyChanged(); } }
        public string Email { get => _email; set { _email = value; OnPropertyChanged(); } }
        public string Role { get => _role; set { _role = value; OnPropertyChanged(); } }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            Debug.WriteLine($"🟣 [DEBUG] PropertyChanged triggered for: {name}");
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

}
