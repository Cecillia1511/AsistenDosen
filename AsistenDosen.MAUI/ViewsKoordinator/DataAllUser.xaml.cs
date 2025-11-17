using Microsoft.Maui.Storage;
using Newtonsoft.Json.Linq;
using System.Collections.ObjectModel;

namespace AsistenDosen.MAUI.ViewsKoordinator;

public partial class DataAllUser : ContentPage
{
    private readonly HttpClient _client = new HttpClient();
    private ObservableCollection<UserItem> allUsers = new();
    public ObservableCollection<UserItem> FilteredUsers { get; set; } = new();

    private readonly List<string> availableRoles = new()
        {
            "SemuaRole",
            "Koordinator",
            "AsistenDosen",
            "Akademik",
            "Kaprodi",
            "Mahasiswa"
        };


    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Refresh data setiap halaman muncul kembali dari navigasi
        Console.WriteLine("🟢 [DEBUG] DataAllUser OnAppearing() - refreshing data...");
        LoadUsers();
    }

    public DataAllUser()
    {
        InitializeComponent();
        userCollection.ItemsSource = FilteredUsers;
        rolePicker.ItemsSource = availableRoles;

        roleEntry.ItemsSource = availableRoles
        .Where(r => r != "SemuaRole") // biar "SemuaRole" ga muncul di form input
        .ToList();

        LoadUsers();
    }


    private async void OnSaveUserClicked(object sender, EventArgs e)
    {
        try
        {
            // Ambil data dari form input
            string nama = namaEntry.Text?.Trim();
            string username = usernameEntry.Text?.Trim();
            string password = passwordEntry.Text?.Trim();
            string email = emailEntry.Text?.Trim();
            string selectedRole = roleEntry.SelectedItem?.ToString();

            // Validasi input
            if (string.IsNullOrEmpty(nama) || string.IsNullOrEmpty(username) ||
                string.IsNullOrEmpty(password) || string.IsNullOrEmpty(email) ||
                string.IsNullOrEmpty(selectedRole))
            {
                await DisplayAlert("Peringatan", "Semua field harus diisi terlebih dahulu!", "OK");
                return;
            }

            // Mapping nama role ke Role_ID sesuai data backend
            int roleId = selectedRole switch
            {
                "Koordinator" => 1,
                "AsistenDosen" => 2,
                "Akademik" => 3,
                "Kaprodi" => 4,
                "Mahasiswa" => 5,
                _ => 0
            };

            if (roleId == 0)
            {
                await DisplayAlert("Error", "Role tidak valid, silakan pilih role yang benar.", "OK");
                return;
            }

            // Siapkan data JSON untuk dikirim
            var userData = new
            {
                Nama = nama,
                Username = username,
                Password = password,
                Email = email,
                Role_ID = roleId
            };

            var json = Newtonsoft.Json.JsonConvert.SerializeObject(userData);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            // Kirim POST request
            var response = await _client.PostAsync("https://localhost:44356/api/users/register", content);

            if (response.IsSuccessStatusCode)
            {
                await DisplayAlert("Sukses", "User baru berhasil ditambahkan!", "OK");

                // Bersihkan form input
                namaEntry.Text = string.Empty;
                usernameEntry.Text = string.Empty;
                passwordEntry.Text = string.Empty;
                emailEntry.Text = string.Empty;
                roleEntry.SelectedItem = null;

                // Refresh data user di tabel
                LoadUsers();
            }
            else
            {
                var errorMsg = await response.Content.ReadAsStringAsync();
                await DisplayAlert("Gagal", $"Gagal menambah user: {errorMsg}", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Terjadi kesalahan: {ex.Message}", "OK");
        }
    }


    private async void LoadUsers()
    {
        try
        {
            var response = await _client.GetStringAsync("https://localhost:44356/api/Users/User/List");
            var json = JObject.Parse(response);
            var data = json["data"] as JArray;

            if (data == null)
            {
                await DisplayAlert("Error", "Data user tidak ditemukan (response kosong)", "OK");
                return;
            }

            allUsers.Clear();
            int counter = 1;
            foreach (var item in data)
            {
                string rawPassword = item["password"]?.ToString() ?? "";
                string maskedPassword = new string('*', Math.Min(5, rawPassword.Length > 0 ? 5 : 0)); // selalu 5 bintang

                allUsers.Add(new UserItem
                {
                    No = counter++,
                    User_ID = (int)item["user_ID"],
                    Nama = item["nama"]?.ToString(),
                    Username = item["username"]?.ToString(),
                    Password = maskedPassword,
                    Email = item["email"]?.ToString(),
                    Role = item["role"]?.ToString()
                });
            }

            ApplyFilter();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Gagal ambil data user: {ex.Message}", "OK");
        }
    }


    private void ApplyFilter()
    {
        string search = searchBar.Text?.Trim().ToLower() ?? "";
        string selectedRole = rolePicker.SelectedItem?.ToString();

        var filtered = allUsers
            .Where(u =>
                (string.IsNullOrEmpty(search) ||
                 u.Nama.ToLower().Contains(search) ||
                 u.Username.ToLower().Contains(search)) &&
                (string.IsNullOrEmpty(selectedRole) || selectedRole == "SemuaRole" || u.Role == selectedRole))
            .ToList();

        FilteredUsers.Clear();

        int no = 1;
        foreach (var item in filtered)
        {
            item.No = no++;
            FilteredUsers.Add(item);
        }
    }


    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        ApplyFilter();
    }

    private void OnRoleFilterChanged(object sender, EventArgs e)
    {
        ApplyFilter();
    }


    private void OnRoleChanged(object sender, EventArgs e)
    {
        if (rolePicker.SelectedItem is string selected)
        {
            rolePicker.Title = selected;
            ApplyFilter();
        }
    }

    private async void OnEditClicked(object sender, EventArgs e)
    {
        try
        {
            Console.WriteLine("🟢 [DEBUG] OnEditClicked dipanggil");

            if (sender is Button button)
            {
                Console.WriteLine("🟢 [DEBUG] Sender adalah Button");

                if (button.CommandParameter is int userId)
                {
                    Console.WriteLine($"🟢 [DEBUG] CommandParameter ditemukan: userId = {userId}");

                    // Pastikan navigasi bisa dilakukan
                    Console.WriteLine("🔵 [DEBUG] Navigating to EditUser page...");
                    await Navigation.PushAsync(new EditUser(userId));
                    Console.WriteLine("🟢 [DEBUG] Navigasi ke EditUser berhasil dipanggil");
                }
                else if (button.CommandParameter != null)
                {
                    Console.WriteLine($"🔴 [DEBUG] CommandParameter bukan int, tapi tipe: {button.CommandParameter.GetType().Name}");
                    await DisplayAlert("Error", "User ID tidak valid (tipe salah)", "OK");
                }
                else
                {
                    Console.WriteLine("🔴 [DEBUG] CommandParameter == null");
                    await DisplayAlert("Error", "User ID tidak ditemukan", "OK");
                }
            }
            else
            {
                Console.WriteLine("🔴 [DEBUG] Sender bukan Button!");
                await DisplayAlert("Error", "Aksi tidak valid.", "OK");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"🔴 [DEBUG] Exception di OnEditClicked: {ex}");
            await DisplayAlert("Error", $"Terjadi kesalahan: {ex.Message}", "OK");
        }
    }


    public class UserItem
    {
        public int User_ID { get; set; }
        public int No { get; set; }
        public string Nama { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
    }
}
