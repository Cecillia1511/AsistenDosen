using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Text.Json;
using static AsistenDosen.MAUI.ViewModels.AkunAsistenDosenViewModel;

namespace AsistenDosen.MAUI.ViewsMahasiswa
{
    public partial class MahasiswaHomePage : ContentPage
    {
        private readonly HttpClient _httpClient = new HttpClient();
        private IDispatcherTimer _timer;

        public MahasiswaHomePage()
        {
            InitializeComponent();
            BindingContext = null;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            var nama = Preferences.Get("nama", "Mahasiswa");
            welcomeLabel.Text = $"Selamat Datang, {nama} 👋";

            tanggalLabel.Text = DateTime.Now.ToString("dddd, dd-MM-yyyy");
            jamLabel.Text = DateTime.Now.ToString("HH:mm:ss");

            _timer = Application.Current.Dispatcher.CreateTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += (s, e) => jamLabel.Text = DateTime.Now.ToString("HH:mm:ss");
            _timer.Start();

            _ = LoadRingkasanInfoAsync();
            LoadPengumuman();
            _ = LoadMatkulDipilihAsync();

        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            _timer?.Stop();
            _timer = null;
        }

        private async Task LoadRingkasanInfoAsync()
        {
            try
            {
                var username = Preferences.Get("Username", "");
                if (string.IsNullOrEmpty(username))
                {
                    System.Diagnostics.Debug.WriteLine("[DEBUG] Username kosong, hentikan proses LoadRingkasanInfoAsync.");
                    return;
                }

                System.Diagnostics.Debug.WriteLine($"[DEBUG] Memanggil API untuk username: {username}");

                var url = $"https://localhost:44356/api/asistendosen/dashboard-ringkasan/mahasiswa/{username}";
                System.Diagnostics.Debug.WriteLine($"[DEBUG] URL API: {url}");

                var response = await _httpClient.GetAsync(url);
                System.Diagnostics.Debug.WriteLine($"[DEBUG] StatusCode: {response.StatusCode}");

                if (!response.IsSuccessStatusCode)
                {
                    System.Diagnostics.Debug.WriteLine("[DEBUG] Gagal ambil data dari API (response != 200 OK)");
                    return;
                }

                var json = await response.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"[DEBUG] JSON hasil API:\n{json}");

                var data = JsonSerializer.Deserialize<RingkasanMahasiswa>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                // Debug isi data
                System.Diagnostics.Debug.WriteLine($"[DEBUG] Data terambil:");
                System.Diagnostics.Debug.WriteLine($"  Username              : {data.Username}");
                System.Diagnostics.Debug.WriteLine($"  Email                 : {data.Email}");
                System.Diagnostics.Debug.WriteLine($"  NIM                   : {data.NIM}");
                System.Diagnostics.Debug.WriteLine($"  StatusPendaftaran     : {data.StatusPendaftaran}");
                System.Diagnostics.Debug.WriteLine($"  JumlahJadwal          : {data.JumlahJadwal}");
                System.Diagnostics.Debug.WriteLine($"  JumlahMahasiswaDaftar : {data.JumlahMahasiswaDaftar}");
                System.Diagnostics.Debug.WriteLine($"  StatusRekrutmen       : {data.StatusRekrutmen}");

                // Reset dan set BindingContext ke data baru
                BindingContext = null;
                BindingContext = data;

                System.Diagnostics.Debug.WriteLine($"[DEBUG] BindingContext di-set ke: {BindingContext?.GetType().Name}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ERROR] LoadRingkasanInfoAsync gagal: {ex.Message}");
                if (ex.InnerException != null)
                    System.Diagnostics.Debug.WriteLine($"[ERROR] Inner: {ex.InnerException.Message}");
            }
        }


        private async void LoadPengumuman()
        {
            try
            {
                // 1️⃣ Ambil tahun akademik aktif
                string tahunUrl = "https://localhost:44356/api/pendaftaran/tahun-akademik-active";
                System.Diagnostics.Debug.WriteLine($"[DEBUG] Memanggil API tahun aktif: {tahunUrl}");

                var tahunResponse = await _httpClient.GetAsync(tahunUrl);
                if (!tahunResponse.IsSuccessStatusCode)
                {
                    System.Diagnostics.Debug.WriteLine($"[DEBUG] Gagal ambil tahun aktif: {tahunResponse.StatusCode}");
                    return;
                }

                var tahunJson = await tahunResponse.Content.ReadAsStringAsync();
                var tahunData = JsonSerializer.Deserialize<TahunAktifItem>(tahunJson, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (tahunData == null || string.IsNullOrWhiteSpace(tahunData.Id))
                {
                    System.Diagnostics.Debug.WriteLine("[DEBUG] Tidak ada tahun akademik aktif.");
                    return;
                }

                System.Diagnostics.Debug.WriteLine($"[DEBUG] Tahun aktif: {tahunData.Label} (ID: {tahunData.Id})");

                // 2️⃣ Ambil jadwal berdasarkan tahun aktif
                string jadwalUrl = $"https://localhost:44356/api/jadwal/tahun/{tahunData.Id}";
                System.Diagnostics.Debug.WriteLine($"[DEBUG] Memanggil API jadwal: {jadwalUrl}");

                var jadwalResponse = await _httpClient.GetAsync(jadwalUrl);
                if (!jadwalResponse.IsSuccessStatusCode)
                {
                    System.Diagnostics.Debug.WriteLine($"[DEBUG] Gagal ambil jadwal: {jadwalResponse.StatusCode}");
                    return;
                }

                var jadwalJson = await jadwalResponse.Content.ReadAsStringAsync();
                var jadwalList = JsonSerializer.Deserialize<List<JadwalItem>>(jadwalJson, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (jadwalList == null || jadwalList.Count == 0)
                {
                    System.Diagnostics.Debug.WriteLine("[DEBUG] Tidak ada jadwal ditemukan.");
                    return;
                }

                // 3️⃣ Pisahkan matkul SI dan TI berdasarkan kode
                var siMatkul = jadwalList
                    .Where(j => j.KodeMK.StartsWith("SI", StringComparison.OrdinalIgnoreCase))
                    .Select(j => j.MataKuliah)
                    .Distinct()
                    .OrderBy(m => m)
                    .ToList();

                var tiMatkul = jadwalList
                    .Where(j => j.KodeMK.StartsWith("TK", StringComparison.OrdinalIgnoreCase))
                    .Select(j => j.MataKuliah)
                    .Distinct()
                    .OrderBy(m => m)
                    .ToList();

                // 4️⃣ Susun teks pengumuman
                string pengumumanText = $" Matkul yang sedang membuka pendaftaran asisten dosen ({tahunData.Label}):\n\n";

                if (siMatkul.Any())
                {
                    pengumumanText += "💻 *Sistem Informasi (SI)*:\n";
                    foreach (var mk in siMatkul)
                        pengumumanText += $"• {mk}\n";
                    pengumumanText += "\n";
                }

                if (tiMatkul.Any())
                {
                    pengumumanText += "🧠 *Teknik Informatika (TI)*:\n";
                    foreach (var mk in tiMatkul)
                        pengumumanText += $"• {mk}\n";
                }

                // 5️⃣ Tampilkan di UI
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    var pengumumanLabel = this.FindByName<Label>("PengumumanTerbaruLabel");
                    if (pengumumanLabel != null)
                    {
                        pengumumanLabel.Text = pengumumanText;
                        System.Diagnostics.Debug.WriteLine("[DEBUG] Pengumuman berhasil ditampilkan di UI.");
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine("[DEBUG] Label PengumumanTerbaruLabel tidak ditemukan di XAML.");
                    }
                });

            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ERROR] LoadPengumuman gagal: {ex.Message}");
                if (ex.InnerException != null)
                    System.Diagnostics.Debug.WriteLine($"[ERROR] Inner: {ex.InnerException.Message}");
            }
        }


        private async Task LoadMatkulDipilihAsync()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("=== [DEBUG] Mulai LoadMatkulDipilihAsync ===");

                // Ambil NIM & Email dari Preferences
                var nim = Preferences.Get("NIM", ""); // perhatikan kapitalisasi, sesuaikan dengan LoginPageViewModel.SaveUserSession()
                var email = Preferences.Get("email", ""); // konsisten pakai huruf kecil

                System.Diagnostics.Debug.WriteLine($"[DEBUG] Data dari Preferences — NIM: '{nim}', Email: '{email}'");

                // Jika NIM kosong, coba ambil dari email (format: nama.nim@stu.untar.ac.id)
                if (string.IsNullOrEmpty(nim))
                {
                    System.Diagnostics.Debug.WriteLine("[DEBUG] NIM kosong — mencoba ekstrak dari email...");

                    if (!string.IsNullOrEmpty(email) && email.Contains("@") && email.Contains("."))
                    {
                        try
                        {
                            // Contoh: "cecillia.825220069@stu.untar.ac.id"
                            var beforeAt = email.Split('@')[0]; // "cecillia.825220069"
                            var parts = beforeAt.Split('.');
                            if (parts.Length > 1)
                            {
                                nim = parts.Last(); // ambil "825220069"
                                Preferences.Set("NIM", nim); // simpan biar nanti gak parsing lagi
                                System.Diagnostics.Debug.WriteLine($"[DEBUG] NIM berhasil diekstrak dari email: {nim}");
                            }
                            else
                            {
                                System.Diagnostics.Debug.WriteLine("[DEBUG] Email tidak mengandung format NIM yang valid.");
                            }
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"[ERROR] Gagal parsing NIM dari email: {ex.Message}");
                        }
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine("[DEBUG] Email kosong atau format tidak valid — tidak bisa ambil NIM.");
                    }
                }

                // Pastikan NIM valid
                if (string.IsNullOrEmpty(nim))
                {
                    System.Diagnostics.Debug.WriteLine("[DEBUG] NIM masih kosong — hentikan eksekusi LoadMatkulDipilihAsync.");
                    return;
                }

                // Panggil API untuk ambil matkul yang dipilih
                var url = $"https://localhost:44356/api/Pendaftaran/matkul-dipilih/{nim}";
                System.Diagnostics.Debug.WriteLine($"[DEBUG] Memanggil API matkul-dipilih: {url}");

                var response = await _httpClient.GetAsync(url);
                System.Diagnostics.Debug.WriteLine($"[DEBUG] StatusCode API: {response.StatusCode}");

                if (!response.IsSuccessStatusCode)
                {
                    System.Diagnostics.Debug.WriteLine($"[ERROR] Gagal mengambil data matkul dipilih. Status: {response.StatusCode}");
                    return;
                }

                // Deserialize hasil API dengan wrapper
                var json = await response.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"[DEBUG] JSON hasil API:\n{json}");

                var apiResponse = JsonSerializer.Deserialize<ApiResponse<List<MatkulDipilihItem>>>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (apiResponse?.Data == null || apiResponse.Data.Count == 0)
                {
                    System.Diagnostics.Debug.WriteLine("[DEBUG] Tidak ada mata kuliah yang dipilih.");
                    return;
                }

                System.Diagnostics.Debug.WriteLine($"[DEBUG] Jumlah matkul dipilih: {apiResponse.Data.Count}");

                // Tampilkan ke UI
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    MatkulDipilihCollectionView.ItemsSource = apiResponse.Data;
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ERROR] LoadMatkulDipilihAsync gagal: {ex.Message}");
                if (ex.InnerException != null)
                    System.Diagnostics.Debug.WriteLine($"[ERROR] Inner Exception: {ex.InnerException.Message}");
            }
        }



        // === Navigasi Tombol ===
        private async void OnMenentukanJadwalClicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new MenentukanJadwal());
        }

        private async void OnRekrutmenClicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new Rekrutmen());
        }

        // === Model ===
        public class RingkasanMahasiswa
        {
            public string Username { get; set; } = "";
            public string Email { get; set; } = "";
            public string NIM { get; set; } = "";
            public string Nama { get; set; } = "";
            public string StatusPendaftaran { get; set; } = "";
            public int JumlahJadwal { get; set; }
            public int JumlahMahasiswaDaftar { get; set; }
            public string StatusRekrutmen { get; set; } = "";
            public string PengumumanTerbaru { get; set; } = "";
        }
        public class TahunAktifItem
        {
            public string Id { get; set; } = "";
            public string Label { get; set; } = "";
        }
        public class JadwalItem
        {
            public string KodeMK { get; set; } = "";
            public string MataKuliah { get; set; } = "";
        }
        public class MatkulDipilihResponse
        {
            public int StatusCode { get; set; }
            public string Message { get; set; } = "";
            public List<MatkulDipilihItem> Data { get; set; } = new();
        }
        public class MatkulDipilihItem
        {
            public int JadwalID { get; set; }
            public string KodeMK { get; set; } = "";
            public string NamaMK { get; set; } = "";
            public string Kelas { get; set; } = "";
            public string Hari { get; set; } = "";
            public string JamMulai { get; set; } = "";
            public string JamSelesai { get; set; } = "";
        }


    }
}
