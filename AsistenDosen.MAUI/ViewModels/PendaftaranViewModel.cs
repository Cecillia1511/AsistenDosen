using AsistenDosen.Maui.Models;
using AsistenDosen.MAUI.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Newtonsoft.Json;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;

namespace AsistenDosen.MAUI.ViewModels
{
    // ==========================
    // Model Item Jadwal
    // ==========================
    public partial class JadwalItem : ObservableObject
    {
        [ObservableProperty] private int jadwal_ID;
        [ObservableProperty] bool isSelected;
        [ObservableProperty] string kodeMk;
        [ObservableProperty] string namaMk;
        [ObservableProperty] int sks;
        [ObservableProperty] string namaKelas;
        [ObservableProperty] string namaHari;
        [ObservableProperty] string waktuMulai;
        [ObservableProperty] string waktuSelesai;
    }

    public partial class PendaftarItem : ObservableObject
    {
        [ObservableProperty]
        [JsonProperty("rekrutmen_ID")]
        private int rekrutmenId;

        [ObservableProperty]
        [JsonProperty("nama")]
        private string nama;

        [ObservableProperty]
        [JsonProperty("nim")]
        private string nim;

        [ObservableProperty]
        [JsonProperty("prodi")]
        private string prodi;

        [ObservableProperty]
        [JsonProperty("email")]
        private string email;

        [ObservableProperty]
        [JsonProperty("nomorTelp")]
        private string nomorTelp;

        [ObservableProperty]
        [JsonProperty("pengalamanMengajar")]
        private string pengalamanMengajar;

        [ObservableProperty]
        [JsonProperty("videoUrl")]
        private string videoUrl;

        [ObservableProperty]
        [JsonProperty("curriculumVitae")]
        private string curriculumVitae;

        [ObservableProperty]
        [JsonProperty("suratLamaran")]
        private string suratLamaran;

        [ObservableProperty]
        [JsonProperty("transkrip")]
        private string transkrip;

        [ObservableProperty]
        [JsonProperty("tanggalDaftar")]
        private DateTime tanggalDaftar;

        // 🔹 List dari JSON
        [JsonProperty("mataKuliah")]
        public List<MatkulItem> MataKuliahList { get; set; }

        // 🔹 ObservableCollection untuk binding ke XAML
        [ObservableProperty]
        private ObservableCollection<MatkulItem> mataKuliah = new();
    }




    // ==========================
    // ViewModel Pendaftaran
    // ==========================
    public partial class PendaftaranViewModel : ObservableObject
    {
        private readonly HttpClient _httpClient;

        public ObservableCollection<PendaftarItem> DaftarPendaftar { get; set; } = new();
        public List<PendaftarItem> AllPendaftar { get; set; } = new();


        public PendaftaranViewModel(HttpClient httpClient)
        {
            _httpClient = httpClient;

            JadwalList = new ObservableCollection<JadwalItem>();
        }

        public PendaftaranViewModel()
        {
            _httpClient = new HttpClient { BaseAddress = new Uri("https://localhost:44356") };

            ToggleTahunAkademikDropdownCommand = new Command(() =>
                IsTahunAkademikDropdownVisible = !IsTahunAkademikDropdownVisible
            );

            LoadTahunAkademikAsync();
        }

        [ObservableProperty] private string namaMahasiswa;
        [ObservableProperty] private string nimMahasiswa;
        [ObservableProperty] private string emailMahasiswa;

        // ==========================
        // Properti Umum
        // ==========================
        [ObservableProperty] bool isLoading;
        public ObservableCollection<JadwalItem> JadwalList { get; set; } = new();

        private string nim;

        // ==========================
        // Dropdown Tahun Akademik
        // ==========================
        private string _selectedTahunAkademikId;
        public string SelectedTahunAkademikId
        {
            get => _selectedTahunAkademikId;
            set { _selectedTahunAkademikId = value; OnPropertyChanged(); }
        }

        private bool _isTahunAkademikDropdownVisible;
        public bool IsTahunAkademikDropdownVisible
        {
            get => _isTahunAkademikDropdownVisible;
            set { _isTahunAkademikDropdownVisible = value; OnPropertyChanged(); }
        }

        private string _tahunAkademikLabel = "Pilih Tahun Akademik";
        public string TahunAkademikLabel
        {
            get => _tahunAkademikLabel;
            set { _tahunAkademikLabel = value; OnPropertyChanged(); }
        }

        private List<TahunAkademikItem> _allTahunAkademikList = new();
        public ObservableCollection<TahunAkademikItem> FilteredTahunAkademikList { get; set; } = new();

        public Command ToggleTahunAkademikDropdownCommand { get; }

        public async Task LoadTahunAkademikAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync("/api/pendaftaran/tahun-akademik");
                if (!response.IsSuccessStatusCode) return;

                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<TahunAkademikResponse>(json);

                if (result?.Data == null) return;

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    // 🔽 Urutkan tahun akademik berdasarkan angka di Id secara DESCENDING
                    var orderedList = result.Data
                        .OrderByDescending(x =>
                        {
                            var digits = System.Text.RegularExpressions.Regex.Match(x.Id ?? "", @"\d+").Value;
                            return int.TryParse(digits, out var num) ? num : 0;
                        })
                        .ToList();

                    _allTahunAkademikList = orderedList
                        .Select(x => new TahunAkademikItem
                        {
                            Id = x.Id,
                            Label = $"{x.SKS} {x.Tahun}"
                        })
                        .ToList();

                    FilteredTahunAkademikList.Clear();
                    foreach (var item in _allTahunAkademikList)
                        FilteredTahunAkademikList.Add(item);
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Gagal ambil Tahun Akademik: {ex.Message}");
            }
        }


        // ==========================
        // Dropdown Prodi & Pengalaman
        // ==========================
        public ObservableCollection<string> ProdiList { get; set; } = new() { "Sistem Informasi", "Teknik Informatika" };
        public ObservableCollection<string> PengalamanList { get; set; } = new() { "Belum Pernah Mengajar", "Pernah Mengajar" };

        private string _selectedProdiText = "Pilih Program Studi";
        public string SelectedProdiText
        {
            get => _selectedProdiText;
            set { _selectedProdiText = value; OnPropertyChanged(); }
        }

        private string _selectedPengalamanText = "Pilih Pengalaman";
        public string SelectedPengalamanText
        {
            get => _selectedPengalamanText;
            set { _selectedPengalamanText = value; OnPropertyChanged(); }
        }

        private bool _isProdiDropdownVisible;
        public bool IsProdiDropdownVisible
        {
            get => _isProdiDropdownVisible;
            set { _isProdiDropdownVisible = value; OnPropertyChanged(); }
        }

        private bool _isPengalamanDropdownVisible;
        public bool IsPengalamanDropdownVisible
        {
            get => _isPengalamanDropdownVisible;
            set { _isPengalamanDropdownVisible = value; OnPropertyChanged(); }
        }

        // ==========================
        // Mata Kuliah
        // ==========================
        public ObservableCollection<MatkulItem> MatkulSIList { get; set; } = new();
        public ObservableCollection<MatkulItem> MatkulTIList { get; set; } = new();
        public ObservableCollection<string> SelectedMatkulSI { get; set; } = new();
        public ObservableCollection<string> SelectedMatkulTI { get; set; } = new();

        public async Task LoadMatkulByTahunAsync(string tahunId)
        {
            if (string.IsNullOrEmpty(tahunId)) return;

            try
            {
                var response = await _httpClient.GetAsync($"/api/pendaftaran/tahun/{tahunId}");
                if (!response.IsSuccessStatusCode) return;

                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<MatkulByTahunResponse>(json);

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    MatkulSIList.Clear();
                    MatkulTIList.Clear();

                    foreach (var si in result.Prodi_SI)
                        MatkulSIList.Add(new MatkulItem { KodeMK = si.KodeMK, NamaMK = si.NamaMK });

                    foreach (var ti in result.Prodi_TI)
                        MatkulTIList.Add(new MatkulItem { KodeMK = ti.KodeMK, NamaMK = ti.NamaMK });
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Gagal ambil mata kuliah: {ex.Message}");
            }
        }

        public async Task LoadProfilMahasiswaAsync()
        {
            try
            {
                var email = Preferences.Get("email", string.Empty);
                if (string.IsNullOrEmpty(email))
                {
                    await Application.Current.MainPage.DisplayAlert("Error", "Email tidak ditemukan. Silakan login ulang.", "OK");
                    return;
                }

                var response = await _httpClient.GetAsync($"api/Users/Profile/{email}");
                if (!response.IsSuccessStatusCode)
                {
                    await Application.Current.MainPage.DisplayAlert("Error", "Gagal memuat profil mahasiswa.", "OK");
                    return;
                }

                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<ProfilResponse>(json);

                if (result?.Data == null)
                {
                    await Application.Current.MainPage.DisplayAlert("Error", "Data profil tidak ditemukan.", "OK");
                    return;
                }

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    NamaMahasiswa = result.Data.Nama;
                    NimMahasiswa = result.Data.Nim;
                    EmailMahasiswa = result.Data.Email;
                });
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Error", $"Gagal memuat profil: {ex.Message}", "OK");
            }
        }

        public class ProfilResponse
        {
            [JsonProperty("data")]
            public ProfilData Data { get; set; }
        }

        public class ProfilData
        {
            [JsonProperty("nama")]
            public string Nama { get; set; }

            [JsonProperty("nim")]
            public string Nim { get; set; }

            [JsonProperty("email")]
            public string Email { get; set; }
        }


        // ==========================
        // File Upload
        // ==========================
        public FileResult CVFile { get; set; }
        public FileResult SuratFile { get; set; }
        public FileResult TranskripFile { get; set; }

        private string _cvFileName = "Klik untuk upload CV";
        public string CVFileName { get => _cvFileName; set { _cvFileName = value; OnPropertyChanged(); } }

        private string _suratFileName = "Klik untuk upload Surat Lamaran";
        public string SuratFileName { get => _suratFileName; set { _suratFileName = value; OnPropertyChanged(); } }

        private string _transkripFileName = "Klik untuk upload Transkrip";
        public string TranskripFileName { get => _transkripFileName; set { _transkripFileName = value; OnPropertyChanged(); } }

        // ==========================
        // Submit Form
        // ==========================
        public async Task<bool> SubmitFormAsync(string nim, string nama, string email, string telp, string video)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("🚀 MULAI PROSES PENDAFTARAN...");
                using var client = new HttpClient { BaseAddress = new Uri("https://localhost:44356/") };

                var formData = new MultipartFormDataContent
        {
            { new StringContent(nim ?? ""), "NIM" },
            { new StringContent(nama ?? ""), "Nama" },
            { new StringContent(SelectedProdiText ?? ""), "Prodi" },
            { new StringContent(email ?? ""), "Email" },
            { new StringContent(telp ?? ""), "NomorTelp" },
            { new StringContent(SelectedPengalamanText ?? "Belum Pernah Mengajar"), "PengalamanMengajar" },
            { new StringContent(SelectedTahunAkademikId ?? ""), "TahunAkademik_ID" },
            { new StringContent(video ?? ""), "VideoUrl" }
        };

                // 🧾 Upload file
                await AddFileAsync(formData, CVFile, "CurriculumVitae");
                await AddFileAsync(formData, SuratFile, "SuratLamaran");
                await AddFileAsync(formData, TranskripFile, "Transkrip");

                // 📘 Tambahkan matkul dipilih
                foreach (var mk in SelectedMatkulSI.Concat(SelectedMatkulTI))
                    formData.Add(new StringContent(mk), "MatkulDipilih");

                // 🚀 Kirim ke API
                var response = await client.PostAsync("api/pendaftaran/daftar", formData);
                var responseBody = await response.Content.ReadAsStringAsync();

                System.Diagnostics.Debug.WriteLine($"📡 StatusCode: {(int)response.StatusCode} ({response.StatusCode})");
                System.Diagnostics.Debug.WriteLine($"📨 Raw Response Body: {responseBody}");

                bool isSuccess = false;
                string message = "";

                try
                {
                    var json = System.Text.Json.JsonSerializer.Deserialize<JsonElement>(responseBody);

                    // ✅ Cek berbagai kemungkinan field JSON sukses
                    if (json.TryGetProperty("success", out var successProp) && successProp.ValueKind == JsonValueKind.True)
                    {
                        isSuccess = true;
                    }
                    else if (json.TryGetProperty("status", out var statusProp))
                    {
                        if (statusProp.ValueKind == JsonValueKind.True)
                            isSuccess = true;
                        else if (statusProp.ValueKind == JsonValueKind.Number)
                        {
                            int statusCode = statusProp.GetInt32();
                            isSuccess = statusCode == 200 || statusCode == 201;
                            System.Diagnostics.Debug.WriteLine($"🔢 status numerik: {statusCode} → isSuccess={isSuccess}");
                        }
                    }
                    else if (json.TryGetProperty("statusCode", out var statusCodeProp)) // 🧩 Tambahan penting!
                    {
                        if (statusCodeProp.ValueKind == JsonValueKind.Number)
                        {
                            int statusCode = statusCodeProp.GetInt32();
                            isSuccess = statusCode == 200 || statusCode == 201;
                            System.Diagnostics.Debug.WriteLine($"✅ Detected statusCode={statusCode} → isSuccess={isSuccess}");
                        }
                    }

                    if (json.TryGetProperty("message", out var msgProp))
                        message = msgProp.GetString() ?? "";
                }
                catch (Exception parseEx)
                {
                    System.Diagnostics.Debug.WriteLine($"❌ Gagal parsing JSON: {parseEx.Message}");
                }

                // 🚫 Kalau gagal
                if (!response.IsSuccessStatusCode || !isSuccess)
                {
                    System.Diagnostics.Debug.WriteLine($"❌ Gagal | isSuccess={isSuccess}, HTTP={response.StatusCode}");

                    if (string.IsNullOrEmpty(message) || message.Contains("berhasil", StringComparison.OrdinalIgnoreCase))
                        message = "Pendaftaran gagal. Pastikan semua data sudah diisi lengkap dan file telah diunggah dengan benar.";

                    await Application.Current.MainPage.DisplayAlert("Gagal ❌", message, "OK");
                    return false;
                }

                // ✅ Kalau sukses
                await Application.Current.MainPage.DisplayAlert(
                    "Sukses ✅",
                    string.IsNullOrEmpty(message) ? "Formulir berhasil dikirim!" : message,
                    "OK"
                );

                System.Diagnostics.Debug.WriteLine("🎉 Pendaftaran berhasil dikirim ke server!");
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"💥 Exception: {ex.GetType().Name} - {ex.Message}");
                await Application.Current.MainPage.DisplayAlert(
                    "Kesalahan ⚠️",
                    "Terjadi kesalahan tak terduga. Periksa koneksi internet Anda dan coba lagi.",
                    "OK"
                );
                return false;
            }
        }

        private async Task AddFileAsync(MultipartFormDataContent formData, FileResult file, string fieldName)
        {
            if (file == null) return;
            var content = new StreamContent(await file.OpenReadAsync());
            content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");
            formData.Add(content, fieldName, file.FileName);
        }

        // ==========================
        // Jadwal Mahasiswa
        // ==========================
        [RelayCommand]
        public async Task LoadJadwalAsync()
        {
            try
            {
                IsLoading = true;

                // 1️⃣ Ambil EMAIL dari Preferences
                var email = Preferences.Get("email", string.Empty);
                if (string.IsNullOrEmpty(email))
                {
                    await Application.Current.MainPage.DisplayAlert("Error", "Email tidak ditemukan. Silakan login ulang.", "OK");
                    return;
                }

                // 2️⃣ Ambil NIM berdasarkan email
                var nimResponse = await _httpClient.GetAsync($"api/pendaftaran/get-nim/{email}");
                if (!nimResponse.IsSuccessStatusCode)
                {
                    await Application.Current.MainPage.DisplayAlert("Error", "Gagal mengambil NIM.", "OK");
                    return;
                }

                var nimJson = await nimResponse.Content.ReadAsStringAsync();
                var nimObj = JsonConvert.DeserializeObject<NimResponse>(nimJson);
                nim = nimObj?.Nim;

                if (string.IsNullOrEmpty(nim))
                {
                    await Application.Current.MainPage.DisplayAlert("Error", "NIM tidak valid untuk akun ini.", "OK");
                    return;
                }

                // 3️⃣ Ambil Tahun Akademik Aktif
                var tahunResponse = await _httpClient.GetAsync("api/pendaftaran/tahun-akademik-active");
                if (!tahunResponse.IsSuccessStatusCode)
                {
                    await Application.Current.MainPage.DisplayAlert("Error", "Tidak dapat mengambil Tahun Akademik aktif.", "OK");
                    return;
                }

                var tahunJson = await tahunResponse.Content.ReadAsStringAsync();
                var tahunData = JsonConvert.DeserializeObject<TahunAkademikActiveResponse>(tahunJson);

                var tahunId = tahunData?.Id;
                if (string.IsNullOrEmpty(tahunId))
                {
                    await Application.Current.MainPage.DisplayAlert("Error", "Tahun Akademik aktif tidak ditemukan.", "OK");
                    return;
                }

                // 4️⃣ Ambil Jadwal berdasarkan NIM & Tahun ID
                var jadwalUrl = $"api/pendaftaran/jadwal-mahasiswa/{nim}/{tahunId}";
                var jadwalResponse = await _httpClient.GetAsync(jadwalUrl);

                if (!jadwalResponse.IsSuccessStatusCode)
                {
                    await Application.Current.MainPage.DisplayAlert("Gagal", "Tidak dapat memuat jadwal mahasiswa.", "OK");
                    return;
                }

                var jadwalJson = await jadwalResponse.Content.ReadAsStringAsync();
                var jadwalData = JsonConvert.DeserializeObject<JadwalResponse>(jadwalJson);

                // ✅ Cek data kosong
                if (jadwalData?.Data == null || !jadwalData.Data.Any())
                {
                    // Kalau response ada pesan (misalnya dari backend "belum daftar")
                    if (!string.IsNullOrEmpty(jadwalData?.Message) && jadwalData.Message.Contains("belum daftar", StringComparison.OrdinalIgnoreCase))
                    {
                        await Application.Current.MainPage.DisplayAlert("Informasi", "Kamu belum melakukan pendaftaran. Silakan daftar terlebih dahulu.", "OK");
                    }
                    else
                    {
                        await Application.Current.MainPage.DisplayAlert("Informasi", "Jadwal praktikum kamu belum diinput oleh bagian akademik. Silakan cek kembali nanti.", "OK");
                    }
                    return;
                }

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    JadwalList.Clear();
                    foreach (var item in jadwalData?.Data ?? new List<JadwalItem>())
                        JadwalList.Add(item);
                });
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Error", ex.Message, "OK");
            }
            finally
            {
                IsLoading = false;
            }
        }


        // ==========================
        // LIHAT JADWAL DIPILIH
        // ==========================
        [RelayCommand]
        private async Task LihatJadwalDipilihAsyncCommandHandler()
        {
            var selected = JadwalList.Where(j => j.IsSelected).ToList();

            if (!selected.Any())
            {
                await Application.Current.MainPage.DisplayAlert("Info", "Belum ada jadwal yang dipilih.", "OK");
                return;
            }

            string msg = string.Join("\n\n", selected.Select(s =>
                $"{s.KodeMk} - {s.NamaMk} ({s.NamaKelas})\n{s.NamaHari}, {s.WaktuMulai} - {s.WaktuSelesai}"
            ));

            await Application.Current.MainPage.DisplayAlert("Jadwal Dipilih", msg, "OK");
        }



        // ==========================
        // AMBIL DATA PENDAFTAR
        // ==========================

        public ObservableCollection<PendaftarItem> PendaftarList { get; set; } = new();

        [ObservableProperty]
        private ObservableCollection<MatkulItem> mataKuliah = new();

        [ObservableProperty]
        private TahunAkademikItem selectedTahunAkademik;
        public string SelectedTahunAkademikLabel => SelectedTahunAkademik?.Label ?? "Pilih Tahun Akademik";

        public async Task LoadDataPendaftarAsync(string tahunId)
        {
            try
            {
                IsLoading = true;
                if (string.IsNullOrEmpty(tahunId))
                    return; // jangan load kalau belum pilih tahun

                var url = $"/api/pendaftaran/list/{tahunId}";
                var response = await _httpClient.GetAsync(url);
                if (!response.IsSuccessStatusCode) return;

                var json = await response.Content.ReadAsStringAsync();

                // 🔹 Deserialize ke List<PendaftarItem>
                var result = JsonConvert.DeserializeObject<List<PendaftarItem>>(json);

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    PendaftarList.Clear();
                    foreach (var item in result)
                    {
                        // Trim setiap kodeMK di mata kuliah
                        foreach (var mk in item.MataKuliahList)
                        {
                            mk.NamaMK = mk.NamaMK?.Trim();
                        }

                        // Copy List ke ObservableCollection
                        item.MataKuliah.Clear();
                        foreach (var mk in item.MataKuliahList)
                            item.MataKuliah.Add(mk);

                        PendaftarList.Add(item);
                    }
                    AllPendaftar = result;

                    DaftarPendaftar.Clear();
                    foreach (var item in AllPendaftar)
                        DaftarPendaftar.Add(item);
                });

            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Gagal ambil data pendaftar: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
            }
        }


        [RelayCommand]
        private void ToggleTahunDropdown()
        {
            IsTahunAkademikDropdownVisible = !IsTahunAkademikDropdownVisible;
        }

        // ==========================
        // VIDEO & FILE
        // ==========================
        [RelayCommand]
        public async Task OpenVideoAsync(PendaftarItem item)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.VideoUrl))
                return;

            try
            {
                // Kalau VideoUrl cuma "/video/xxx" -> tambahkan BaseAddress server
                var fullUrl = item.VideoUrl.StartsWith("http")
                    ? item.VideoUrl
                    : $"https://localhost:44356{item.VideoUrl}";

                await Launcher.OpenAsync(fullUrl);
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Error", $"Gagal buka video: {ex.Message}", "OK");
            }
        }


        [RelayCommand]
        public async Task OpenFileAsync(string filepath)
        {
            if (string.IsNullOrWhiteSpace(filepath))
                return;

            var fullUrl = filepath.StartsWith("http")
                ? filepath
                : $"https://localhost:44356{filepath}"; // Ganti IP sesuai backend kamu

            try
            {
                // 🔹 Buka halaman viewer di dalam app
                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    await App.Current.MainPage.Navigation.PushAsync(
                        new ViewsKoordinator.PdfViewerPage(fullUrl)
                    );
                });
            }
            catch (Exception ex)
            {
                await App.Current.MainPage.DisplayAlert("Error", $"Gagal membuka file PDF: {ex.Message}", "OK");
            }
        }



        [ObservableProperty]
        private bool isPopupVisible;

        [ObservableProperty]
        public ObservableCollection<JadwalItem> jadwalDipilih = new();

        [ObservableProperty]
        public string mahasiswaNIM;

        // =============================
        // Tombol Lihat Jadwal Dipilih
        // =============================
        [RelayCommand]
        private void LihatJadwalDipilih()
        {
            JadwalDipilih.Clear();
            foreach (var item in JadwalList)
            {
                if (item.IsSelected)
                    JadwalDipilih.Add(item);
            }

            if (JadwalDipilih.Count == 0)
            {
                App.Current.MainPage.DisplayAlert("Info", "Belum ada jadwal yang dipilih", "OK");
                return;
            }

            IsPopupVisible = true;
        }

        // =============================
        // Tombol Batal
        // =============================
        [RelayCommand]
        private void Batal()
        {
            IsPopupVisible = false;
        }

        // =============================
        // Tombol Simpan
        // =============================
        [ObservableProperty]
        private string mahasiswaEmail;

        [RelayCommand]
        private async Task SimpanJadwal()
        {
            // 0️⃣ Pastikan email mahasiswa ada
            if (string.IsNullOrEmpty(MahasiswaEmail))
            {
                MahasiswaEmail = Preferences.Get("email", string.Empty);
                if (string.IsNullOrEmpty(MahasiswaEmail))
                {
                    await App.Current.MainPage.DisplayAlert("Error", "Email mahasiswa tidak ditemukan. Silakan login ulang.", "OK");
                    return;
                }
            }

            // 1️⃣ Ambil NIM dari email jika belum ada
            if (string.IsNullOrEmpty(MahasiswaNIM) && !string.IsNullOrEmpty(MahasiswaEmail))
            {
                var atIndex = MahasiswaEmail.IndexOf('@');
                if (atIndex > 0)
                {
                    var parts = MahasiswaEmail.Substring(0, atIndex).Split('.');
                    MahasiswaNIM = parts.Last();
                }
            }

            // 2️⃣ Debug awal
            Debug.WriteLine($"--- DEBUG SIMPAN JADWAL ---");
            Debug.WriteLine($"Email: {MahasiswaEmail}");
            Debug.WriteLine($"NIM: {MahasiswaNIM}");
            Debug.WriteLine("Jadwal Dipilih: " + string.Join(", ", JadwalDipilih.Select(j => j.Jadwal_ID)));

            // 3️⃣ Pastikan ada jadwal dipilih
            if (JadwalDipilih.Count == 0)
            {
                await App.Current.MainPage.DisplayAlert("Info", "Tidak ada jadwal yang dipilih.", "OK");
                return;
            }

            try
            {
                // 4️⃣ Ambil data jadwal yang sudah dipilih sebelumnya
                var cekResponse = await _httpClient.GetAsync($"api/pendaftaran/cek-jadwal/{MahasiswaNIM}");
                var cekContent = await cekResponse.Content.ReadAsStringAsync();
                Debug.WriteLine("CekJadwal Response: " + cekContent);

                var sudahDipilihIDs = new List<int>();
                if (cekResponse.IsSuccessStatusCode)
                {
                    var cekResult = JsonConvert.DeserializeObject<CekJadwalResponse>(cekContent);
                    if (cekResult?.JadwalIDs != null)
                        sudahDipilihIDs = cekResult.JadwalIDs;
                }

                // 5️⃣ Pisahkan mana yang duplikat dan mana yang baru
                var duplikatList = JadwalDipilih
                    .Where(j => sudahDipilihIDs.Contains(j.Jadwal_ID))
                    .ToList();

                var jadwalBaru = JadwalDipilih
                    .Where(j => !sudahDipilihIDs.Contains(j.Jadwal_ID))
                    .ToList();

                // ✅ Semua jadwal sudah pernah dipilih
                if (!jadwalBaru.Any())
                {
                    await App.Current.MainPage.DisplayAlert("Info", "Semua jadwal yang kamu pilih sudah pernah disimpan sebelumnya.", "OK");
                    return;
                }

                // ⚠️ Sebagian sudah pernah disimpan → tidak disimpan sama sekali
                if (duplikatList.Any() && jadwalBaru.Any())
                {
                    var duplikatInfo = string.Join("\n", duplikatList.Select(j => $"{j.NamaMk} - {j.NamaKelas}"));
                    await App.Current.MainPage.DisplayAlert(
                        "Gagal Menyimpan",
                        $"Beberapa jadwal sudah pernah kamu simpan sebelumnya:\n\n{duplikatInfo}",
                        "OK"
                    );
                    return;
                }

                // 6️⃣ Semua jadwal baru → kirim request
                var request = new PilihJadwalRequest
                {
                    NIM = MahasiswaNIM,
                    JadwalIDs = jadwalBaru.Select(j => j.Jadwal_ID).ToList()
                };

                var requestJson = JsonConvert.SerializeObject(request);
                Debug.WriteLine("Request JSON: " + requestJson);

                var response = await _httpClient.PostAsJsonAsync("api/pendaftaran/pilih-jadwal", request);
                var responseContent = await response.Content.ReadAsStringAsync();

                Debug.WriteLine("Response Status Code: " + response.StatusCode);
                Debug.WriteLine("Response Content: " + responseContent);

                if (response.IsSuccessStatusCode)
                {
                    await App.Current.MainPage.DisplayAlert("Sukses", "Jadwal berhasil disimpan.", "OK");
                    IsPopupVisible = false;

                    foreach (var item in JadwalList)
                        item.IsSelected = false;
                }
                else
                {
                    await App.Current.MainPage.DisplayAlert("Gagal", $"Terjadi kesalahan: {responseContent}", "OK");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Exception: " + ex);
                await App.Current.MainPage.DisplayAlert("Error", $"Terjadi kesalahan: {ex.Message}", "OK");
            }
        }



    }
}
