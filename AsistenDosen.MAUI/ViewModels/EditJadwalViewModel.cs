using AsistenDosen.Maui.Models;
using AsistenDosen.MAUI.Models;
using AsistenDosen.MAUI.ViewsAkademik;
using Microsoft.Maui.Controls;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Input;

namespace AsistenDosen.MAUI.ViewModels;

public class EditJadwalViewModel : INotifyPropertyChanged
{
    private readonly int _jadwalId;
    private readonly HttpClient _client;
    public event PropertyChangedEventHandler PropertyChanged;

    // ========== PROPERTI ENTRY DASAR ==========
    private int _jadwalID;
    public int JadwalID { get => _jadwalID; set { _jadwalID = value; OnPropertyChanged(); } }

    private string _tahunAkademik;
    public string TahunAkademik { get => _tahunAkademik; set { _tahunAkademik = value; OnPropertyChanged(); } }

    private string _mataKuliah;
    public string MataKuliah { get => _mataKuliah; set { _mataKuliah = value; OnPropertyChanged(); } }

    private string _kelas;
    public string Kelas { get => _kelas; set { _kelas = value; OnPropertyChanged(); } }

    private string _dosen;
    public string Dosen { get => _dosen; set { _dosen = value; OnPropertyChanged(); } }

    private string _hari;
    public string Hari { get => _hari; set { _hari = value; OnPropertyChanged(); } }

    private string _waktu;
    public string Waktu { get => _waktu; set { _waktu = value; OnPropertyChanged(); } }

    private string _ruangan;
    public string Ruangan { get => _ruangan; set { _ruangan = value; OnPropertyChanged(); } }

    // ========== LABEL UNTUK DROPDOWN ==========
    public string TahunAkademikLabel { get => TahunAkademik ?? "Pilih Tahun Akademik"; }
    public string MataKuliahLabel { get => MataKuliah ?? "Pilih Mata Kuliah"; }
    public string KelasLabel { get => Kelas ?? "Pilih Kelas"; }
    public string DosenLabel { get => Dosen ?? "Pilih Dosen"; }
    public string HariLabel { get => Hari ?? "Pilih Hari"; }
    public string WaktuLabel { get => Waktu ?? "Masukkan Waktu"; }
    public string RuanganLabel { get => Ruangan ?? "Pilih Ruangan"; }

    // ========== VISIBILITY DROPDOWN ==========
    private bool _isTahunAkademikDropdownVisible;
    public bool IsTahunAkademikDropdownVisible { get => _isTahunAkademikDropdownVisible; set { _isTahunAkademikDropdownVisible = value; OnPropertyChanged(); } }

    private bool _isMataKuliahDropdownVisible;
    public bool IsMataKuliahDropdownVisible { get => _isMataKuliahDropdownVisible; set { _isMataKuliahDropdownVisible = value; OnPropertyChanged(); } }

    private bool _isDosenDropdownVisible;
    public bool IsDosenDropdownVisible { get => _isDosenDropdownVisible; set { _isDosenDropdownVisible = value; OnPropertyChanged(); } }

    private bool _isHariDropdownVisible;
    public bool IsHariDropdownVisible { get => _isHariDropdownVisible; set { _isHariDropdownVisible = value; OnPropertyChanged(); } }
    
    private bool _isKelasDropdownVisible;
    public bool IsKelasDropdownVisible { get => _isKelasDropdownVisible; set { _isKelasDropdownVisible = value; OnPropertyChanged(); } }

    private bool _isWaktuDropdownVisible;
    public bool IsWaktuDropdownVisible { get => _isWaktuDropdownVisible; set { _isWaktuDropdownVisible = value; OnPropertyChanged(); } }

    private bool _isRuanganDropdownVisible;
    public bool IsRuanganDropdownVisible { get => _isRuanganDropdownVisible; set { _isRuanganDropdownVisible = value; OnPropertyChanged(); } }

    // ========== DATA LIST UNTUK DROPDOWN ==========
    public ObservableCollection<TahunAkademikItem> FilteredTahunAkademikList { get; set; } = new();
    public ObservableCollection<MataKuliahItem> FilteredMataKuliahList { get; set; } = new();
    public ObservableCollection<DosenItem> FilteredDosenList { get; set; } = new();
    public ObservableCollection<HariItem> FilteredHariList { get; set; } = new();
    public ObservableCollection<WaktuItem> FilteredWaktuList { get; set; } = new();
    public ObservableCollection<KelasItem> FilteredKelasList { get; set; } = new();
    public ObservableCollection<RuanganItem> FilteredRuanganList { get; set; } = new();

    // ========== SEARCHBAR TEXT ==========
    private string _tahunAkademikSearchText;
    public string TahunAkademikSearchText
    {
        get => _tahunAkademikSearchText;
        set { _tahunAkademikSearchText = value; OnPropertyChanged(); FilterTahunAkademik(); }
    }

    private string _mataKuliahSearchText;
    public string MataKuliahSearchText
    {
        get => _mataKuliahSearchText;
        set { _mataKuliahSearchText = value; OnPropertyChanged(); FilterMataKuliah(); }
    }

    private string _dosenSearchText;
    public string DosenSearchText
    {
        get => _dosenSearchText;
        set { _dosenSearchText = value; OnPropertyChanged(); FilterDosen(); }
    }

    private string _kelasSearchText;
    public string KelasSearchText
    {
        get => _kelasSearchText;
        set { _kelasSearchText = value; OnPropertyChanged(); FilterKelas(); }
    }

    private string _hariSearchText;
    public string HariSearchText
    {
        get => _hariSearchText;
        set { _hariSearchText = value; OnPropertyChanged(); FilterHari(); }
    }

    private string _waktuSearchText;
    public string WaktuSearchText
    {
        get => _waktuSearchText;
        set { _waktuSearchText = value; OnPropertyChanged(); FilterWaktu(); }
    }

    private string _ruanganSearchText;
    public string RuanganSearchText
    {
        get => _ruanganSearchText;
        set { _ruanganSearchText = value; OnPropertyChanged(); FilterRuangan(); }
    }

    private bool _isEditable = true;
    public bool IsEditable
    {
        get => _isEditable;
        set { _isEditable = value; OnPropertyChanged(); }
    }


    // ========== COMMAND ==========
    public ICommand SimpanJadwalCommand { get; }
    public ICommand ToggleTahunAkademikDropdownCommand { get; }
    public ICommand ToggleMataKuliahDropdownCommand { get; }
    public ICommand ToggleDosenDropdownCommand { get; }
    public ICommand ToggleHariDropdownCommand { get; }
    public ICommand ToggleKelasDropdownCommand { get; }
    public ICommand ToggleWaktuDropdownCommand { get; }
    public ICommand ToggleRuanganDropdownCommand { get; }

    public EditJadwalViewModel(int jadwalId)
    {
        _jadwalId = jadwalId;
        _client = new HttpClient { BaseAddress = new Uri("https://localhost:44356/") };

        SimpanJadwalCommand = new Command(async () => await SimpanJadwalAsync());
        ToggleTahunAkademikDropdownCommand = new Command(() => IsTahunAkademikDropdownVisible = !IsTahunAkademikDropdownVisible);
        ToggleMataKuliahDropdownCommand = new Command(() => IsMataKuliahDropdownVisible = !IsMataKuliahDropdownVisible);
        ToggleDosenDropdownCommand = new Command(() => IsDosenDropdownVisible = !IsDosenDropdownVisible);
        ToggleHariDropdownCommand = new Command(() => IsHariDropdownVisible = !IsHariDropdownVisible);
        ToggleRuanganDropdownCommand = new Command(() => IsRuanganDropdownVisible = !IsRuanganDropdownVisible);
        ToggleKelasDropdownCommand = new Command(() => IsKelasDropdownVisible = !IsKelasDropdownVisible);
        ToggleWaktuDropdownCommand = new Command(() => IsWaktuDropdownVisible = !IsWaktuDropdownVisible);

        // 🚀 Panggil inisialisasi async
        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        try
        {
            Debug.WriteLine("[DEBUG] Mulai load dropdown...");
            await LoadDropdownDataAsync(); // pastikan semua list terisi
            Debug.WriteLine("[DEBUG] Semua dropdown berhasil dimuat.");

            await Task.Delay(200); // kasih sedikit jeda aman (opsional)
            await LoadJadwalAsync(); // baru load jadwal berdasarkan ID

            Debug.WriteLine("[DEBUG] Jadwal berhasil dimuat dan dropdown siap.");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ERROR] InitializeAsync gagal: {ex.Message}");
        }
    }


    // ================= LOAD DATA =================
    private async Task LoadDropdownDataAsync()
    {
        try
        {
            var tahunList = await _client.GetFromJsonAsync<List<TahunAkademikItem>>("api/TahunAkademik/dropdown");
            var mkList = await _client.GetFromJsonAsync<List<MataKuliahItem>>("api/MataKuliah/dropdown");
            var dosenList = await _client.GetFromJsonAsync<List<DosenItem>>("api/Dosen/dropdown");
            var ruangList = await _client.GetFromJsonAsync<List<RuanganItem>>("api/Ruangan/dropdown");
            var hariList = await _client.GetFromJsonAsync<List<HariItem>>("api/Hari/dropdown");
            var waktuList = await _client.GetFromJsonAsync<List<WaktuItem>>("api/Waktu/dropdown");
            var kelasList = await _client.GetFromJsonAsync<List<KelasItem>>("api/Kelas/dropdown");

            // simpan master lists (untuk filtering)
            AllTahunAkademikList = tahunList ?? new List<TahunAkademikItem>();
            AllMataKuliahList = mkList ?? new List<MataKuliahItem>();
            AllDosenList = dosenList ?? new List<DosenItem>();
            AllRuanganList = ruangList ?? new List<RuanganItem>();
            AllHariList = hariList ?? new List<HariItem>();
            AllWaktuList = waktuList ?? new List<WaktuItem>();
            AllKelasList = kelasList ?? new List<KelasItem>();

            // Tahun Akademik
            FilteredTahunAkademikList.Clear();
            tahunList?.ForEach(x => FilteredTahunAkademikList.Add(x));

            // Mata Kuliah
            FilteredMataKuliahList.Clear();
            mkList?.ForEach(x => FilteredMataKuliahList.Add(x));

            // Dosen
            FilteredDosenList.Clear();
            dosenList?.ForEach(x => FilteredDosenList.Add(x));

            // Ruangan
            FilteredRuanganList.Clear();
            ruangList?.ForEach(x => FilteredRuanganList.Add(x));

            // Hari
            FilteredHariList.Clear();
            hariList?.ForEach(x => FilteredHariList.Add(x));

            // Waktu
            FilteredWaktuList.Clear();
            waktuList?.ForEach(x => FilteredWaktuList.Add(x));

            // Kelas
            FilteredKelasList.Clear();
            kelasList?.ForEach(x => FilteredKelasList.Add(x));
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[DEBUG] Gagal load dropdown data: {ex.Message}");
        }
    }

    // ========== FILTER ==========
    private List<TahunAkademikItem> AllTahunAkademikList = new();
    private List<MataKuliahItem> AllMataKuliahList = new();
    private List<DosenItem> AllDosenList = new();
    private List<HariItem> AllHariList = new();
    private List<WaktuItem> AllWaktuList = new();
    private List<KelasItem> AllKelasList = new();
    private List<RuanganItem> AllRuanganList = new();

    private void FilterTahunAkademik()
    {
        var q = TahunAkademikSearchText ?? string.Empty;
        var items = string.IsNullOrWhiteSpace(q)
            ? AllTahunAkademikList
            : AllTahunAkademikList.Where(x => x.Label?.Contains(q, StringComparison.OrdinalIgnoreCase) == true).ToList();

        Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
        {
            FilteredTahunAkademikList.Clear();
            foreach (var it in items) FilteredTahunAkademikList.Add(it);
        });
    }

    private void FilterMataKuliah()
    {
        var q = MataKuliahSearchText ?? string.Empty;
        var items = string.IsNullOrWhiteSpace(q)
            ? AllMataKuliahList
            : AllMataKuliahList.Where(x => x.Label?.Contains(q, StringComparison.OrdinalIgnoreCase) == true).ToList();

        Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
        {
            FilteredMataKuliahList.Clear();
            foreach (var it in items) FilteredMataKuliahList.Add(it);
        });
    }

    private void FilterDosen()
    {
        var q = DosenSearchText ?? string.Empty;
        var items = string.IsNullOrWhiteSpace(q)
            ? AllDosenList
            : AllDosenList.Where(x => x.Label?.Contains(q, StringComparison.OrdinalIgnoreCase) == true).ToList();

        Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
        {
            FilteredDosenList.Clear();
            foreach (var it in items) FilteredDosenList.Add(it);
        });
    }

    private void FilterHari()
    {
        var q = HariSearchText ?? string.Empty;
        var items = string.IsNullOrWhiteSpace(q)
            ? AllHariList
            : AllHariList.Where(x => x.Label?.Contains(q, StringComparison.OrdinalIgnoreCase) == true).ToList();

        Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
        {
            FilteredHariList.Clear();
            foreach (var it in items) FilteredHariList.Add(it);
        });
    }

    private void FilterKelas()
    {
        var q = KelasSearchText ?? string.Empty;
        var items = string.IsNullOrWhiteSpace(q)
            ? AllKelasList
            : AllKelasList.Where(x => x.Label?.Contains(q, StringComparison.OrdinalIgnoreCase) == true).ToList();

        Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
        {
            FilteredKelasList.Clear();
            foreach (var it in items) FilteredKelasList.Add(it);
        });
    }

    private void FilterWaktu()
    {
        var q = WaktuSearchText ?? string.Empty;
        var items = string.IsNullOrWhiteSpace(q)
            ? AllWaktuList
            : AllWaktuList.Where(x => x.Label?.Contains(q, StringComparison.OrdinalIgnoreCase) == true).ToList();

        Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
        {
            FilteredWaktuList.Clear();
            foreach (var it in items) FilteredWaktuList.Add(it);
        });
    }

    private void FilterRuangan()
    {
        var q = RuanganSearchText ?? string.Empty;
        var items = string.IsNullOrWhiteSpace(q)
            ? AllRuanganList
            : AllRuanganList.Where(x => x.Label?.Contains(q, StringComparison.OrdinalIgnoreCase) == true).ToList();

        Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
        {
            FilteredRuanganList.Clear();
            foreach (var it in items) FilteredRuanganList.Add(it);
        });
    }


    // ================= SELECTION METHOD =================
    public void SelectTahunAkademik(TahunAkademikItem item)
    {
        TahunAkademik = item.Label;
        SelectedTahunAkademikID = item.Id;
        SelectedTahunAkademik = item;
        IsTahunAkademikDropdownVisible = false;
    }

    public void SelectMataKuliah(MataKuliahItem item)
    {
        MataKuliah = item.Label;
        SelectedMataKuliahID = item.Id;
        SelectedMataKuliah = item;
        IsMataKuliahDropdownVisible = false;
    }

    public void SelectDosen(DosenItem item)
    {
        Dosen = item.Label;
        SelectedDosenID = item.Id;
        SelectedDosen = item;
        IsDosenDropdownVisible = false;
    }

    public void SelectHari(HariItem item)
    {
        Hari = item.Label;
        SelectedHariID = item.Id;
        SelectedHari = item;
        IsHariDropdownVisible = false;
    }

    public void SelectWaktu(WaktuItem item)
    {
        Waktu = item.Label;
        SelectedWaktuID = item.Id;
        SelectedWaktu = item;
        IsWaktuDropdownVisible = false;
    }

    public void SelectRuangan(RuanganItem item)
    {
        Ruangan = item.Label;
        SelectedRuanganID = item.Id;
        SelectedRuangan = item;
        IsRuanganDropdownVisible = false;
    }

    public void SelectKelas(KelasItem item)
    {
        Kelas = item.Label;
        SelectedKelasID = item.Id;
        SelectedKelas = item;
        IsKelasDropdownVisible = false;
    }


    // ================= LOAD DAN SIMPAN JADWAL =================

    // ID (kode) yang dipakai untuk API
    public string SelectedTahunAkademikID { get; set; }
    public string SelectedMataKuliahID { get; set; }
    public string SelectedDosenID { get; set; }
    public string SelectedHariID { get; set; }
    public string SelectedWaktuID { get; set; }
    public string SelectedRuanganID { get; set; }
    public string SelectedKelasID { get; set; }

    public TahunAkademikItem SelectedTahunAkademik { get; set; }
    public MataKuliahItem SelectedMataKuliah { get; set; }
    public DosenItem SelectedDosen { get; set; }
    public HariItem SelectedHari { get; set; }
    public WaktuItem SelectedWaktu { get; set; }
    public RuanganItem SelectedRuangan { get; set; }
    public KelasItem SelectedKelas { get; set; }


    private async Task LoadJadwalAsync()
    {
        try
        {
            string url = $"api/Jadwal/{_jadwalId}";
            Debug.WriteLine($"[DEBUG] Memanggil endpoint: {url}");

            var response = await _client.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                await Application.Current.MainPage.DisplayAlert("Error", $"Gagal memuat jadwal (Status: {response.StatusCode})", "OK");
                return;
            }

            var json = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[DEBUG] Data jadwal diterima: {json}");

            var jadwal = JsonSerializer.Deserialize<JadwalTampil>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (jadwal == null)
            {
                await Application.Current.MainPage.DisplayAlert("Error", "Data jadwal kosong", "OK");
                return;
            }

            // 🔍 Cek apakah jadwal sudah memiliki asisten
            if (!string.IsNullOrWhiteSpace(jadwal.Asisten1) ||
                !string.IsNullOrWhiteSpace(jadwal.Asisten2) ||
                jadwal?.JumlahAsisten > 0 || jadwal?.AdaAsisten == true)
            {
                IsEditable = false;
                Debug.WriteLine($"[DEBUG] Jadwal tidak editable. Asisten1: {jadwal.Asisten1}, Asisten2: {jadwal.Asisten2}, JumlahAsisten: {jadwal?.JumlahAsisten}, AdaAsisten: {jadwal?.AdaAsisten}");

                await Application.Current.MainPage.DisplayAlert(
                    "Tidak Bisa Diedit",
                    "Jadwal ini sudah memiliki asisten, sehingga tidak dapat diubah.",
                    "OK"
                );
            }
            else
            {
                IsEditable = true;
                Debug.WriteLine("[DEBUG] Jadwal masih bisa diedit (tidak ada asisten).");
            }


            // 🧩 Tampilkan ke UI
            JadwalID = jadwal.JadwalID;
            TahunAkademik = $"{jadwal.Semester} - {jadwal.TahunAkademik}";
            MataKuliah = $"{jadwal.KodeMK} - {jadwal.NamaMK}";
            Dosen = $"{jadwal.NIP?.Trim()} - {jadwal.NamaDosen}";
            Hari = jadwal.Hari;
            Waktu = $"{jadwal.WaktuMulai} - {jadwal.WaktuSelesai}";
            Kelas = jadwal.Kelas;
            Ruangan = jadwal.Ruangan;

            // 🔍 Cocokkan item dropdown berdasarkan data jadwal
            SelectedTahunAkademik = FilteredTahunAkademikList.FirstOrDefault(x =>
                x.Label.Contains(jadwal.TahunAkademik, StringComparison.OrdinalIgnoreCase));

            SelectedMataKuliah = FilteredMataKuliahList.FirstOrDefault(x =>
                x.Label == jadwal.KodeMK || x.Label.Contains(jadwal.KodeMK, StringComparison.OrdinalIgnoreCase));

            SelectedDosen = FilteredDosenList.FirstOrDefault(x =>
                x.Label.Trim() == jadwal.NIP.Trim() || x.Label.Contains(jadwal.NIP, StringComparison.OrdinalIgnoreCase));

            SelectedHari = FilteredHariList.FirstOrDefault(x =>
                x.Label.Equals(jadwal.Hari, StringComparison.OrdinalIgnoreCase));

            SelectedWaktu = FilteredWaktuList.FirstOrDefault(x =>
                x.Label.Contains(jadwal.WaktuMulai) || x.Label.Contains(jadwal.WaktuSelesai));

            SelectedKelas = FilteredKelasList.FirstOrDefault(x =>
                x.Label.Equals(jadwal.Kelas, StringComparison.OrdinalIgnoreCase));

            SelectedRuangan = FilteredRuanganList.FirstOrDefault(x =>
                x.Label.Contains(jadwal.Ruangan, StringComparison.OrdinalIgnoreCase));

            // 🔄 Paksa UI refresh label
            OnPropertyChanged(nameof(TahunAkademikLabel));
            OnPropertyChanged(nameof(MataKuliahLabel));
            OnPropertyChanged(nameof(DosenLabel));
            OnPropertyChanged(nameof(KelasLabel));
            OnPropertyChanged(nameof(HariLabel));
            OnPropertyChanged(nameof(WaktuLabel));
            OnPropertyChanged(nameof(RuanganLabel));

            // 🧠 Debug log biar kamu tahu nilai terpilihnya
            Debug.WriteLine("[DEBUG] Selected Values:");
            Debug.WriteLine($"  TahunAkademik = {SelectedTahunAkademik?.Id} / {SelectedTahunAkademik?.Label}");
            Debug.WriteLine($"  MataKuliah = {SelectedMataKuliah?.Id} / {SelectedMataKuliah?.Label}");
            Debug.WriteLine($"  Dosen = {SelectedDosen?.Id} / {SelectedDosen?.Label}");
            Debug.WriteLine($"  Hari = {SelectedHari?.Id} / {SelectedHari?.Label}");
            Debug.WriteLine($"  Waktu = {SelectedWaktu?.Id} / {SelectedWaktu?.Label}");
            Debug.WriteLine($"  Kelas = {SelectedKelas?.Id} / {SelectedKelas?.Label}");
            Debug.WriteLine($"  Ruangan = {SelectedRuangan?.Id} / {SelectedRuangan?.Label}");

            Debug.WriteLine("[DEBUG] Data jadwal berhasil dimuat dan ditampilkan.");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ERROR] Gagal memuat jadwal: {ex.Message}");
            await Application.Current.MainPage.DisplayAlert("Error", "Terjadi kesalahan saat memuat jadwal", "OK");
        }
    }


    private async Task SimpanJadwalAsync()
    {
        try
        {
            var payload = new
            {
                Jadwal_ID = _jadwalId,
                KodeMK = SelectedMataKuliah?.Id ?? FilteredMataKuliahList.FirstOrDefault(x => x.Label == MataKuliah)?.Id ?? MataKuliah,
                TahunAkademik = SelectedTahunAkademik?.Id ?? FilteredTahunAkademikList.FirstOrDefault(x => x.Label == TahunAkademik)?.Id ?? TahunAkademik,
                Dosen = SelectedDosen?.Id ?? FilteredDosenList.FirstOrDefault(x => x.Label == Dosen)?.Id ?? Dosen,
                Hari = SelectedHari?.Id ?? FilteredHariList.FirstOrDefault(x => x.Label == Hari)?.Id ?? Hari,
                Waktu = SelectedWaktu?.Id ?? FilteredWaktuList.FirstOrDefault(x => x.Label == Waktu)?.Id ?? Waktu,
                Ruangan = SelectedRuangan?.Id ?? FilteredRuanganList.FirstOrDefault(x => x.Label == Ruangan)?.Id ?? Ruangan,
                Kelas = SelectedKelas?.Id ?? FilteredKelasList.FirstOrDefault(x => x.Label == Kelas)?.Id ?? Kelas
            };

            Debug.WriteLine("=== [DEBUG PAYLOAD UPDATE JADWAL] ===");
            Debug.WriteLine($"Jadwal_ID: {_jadwalId}");
            Debug.WriteLine($"KodeMK: {payload.KodeMK}");
            Debug.WriteLine($"TahunAkademik: {payload.TahunAkademik}");
            Debug.WriteLine($"Dosen: {payload.Dosen}");
            Debug.WriteLine($"Hari: {payload.Hari}");
            Debug.WriteLine($"Waktu: {payload.Waktu}");
            Debug.WriteLine($"Ruangan: {payload.Ruangan}");
            Debug.WriteLine($"Kelas: {payload.Kelas}");
            Debug.WriteLine("=======================================");

            var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
            Debug.WriteLine("=== [DEBUG] Payload Update Jadwal ===");
            Debug.WriteLine(json);

            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _client.PutAsync("api/jadwal/jadwal-update", content);

            if (response.IsSuccessStatusCode)
            {
                await Application.Current.MainPage.DisplayAlert("Sukses", "Jadwal berhasil diperbarui!", "OK");
                await Application.Current.MainPage.Navigation.PopAsync();
            }
            else
            {
                var err = await response.Content.ReadAsStringAsync();
                Debug.WriteLine($"[DEBUG] Gagal update jadwal: {err}");
                await Application.Current.MainPage.DisplayAlert("Error", $"Gagal update jadwal: {err}", "OK");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[DEBUG] Error saat simpan jadwal: " + ex.Message);
            await Application.Current.MainPage.DisplayAlert("Error", ex.Message, "OK");
        }
    }


    protected void OnPropertyChanged([CallerMemberName] string name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        if (name == nameof(TahunAkademik))
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TahunAkademikLabel)));
        else if (name == nameof(MataKuliah))
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MataKuliahLabel)));
        else if (name == nameof(Kelas))
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(KelasLabel)));
        else if (name == nameof(Dosen))
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DosenLabel)));
        else if (name == nameof(Hari))
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HariLabel)));
        else if (name == nameof(Waktu))
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(WaktuLabel)));
        else if (name == nameof(Ruangan))
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(RuanganLabel)));
    }


    // ================= MODEL MINI =================
    public class TahunAkademikItem { public string Id { get; set; } public string Label { get; set; } }
    public class MataKuliahItem { public string Id { get; set; } public string Label { get; set; } }
    public class DosenItem { public string Id { get; set; } public string Label { get; set; } }
    public class RuanganItem { public string Id { get; set; } public string Label { get; set; } }
    public class HariItem { public string Id { get; set; } public string Label { get; set; } }
    public class WaktuItem { public string Id { get; set; } public string Label { get; set; } public string JamSelesai { get; set; } }
    public class KelasItem { public string Id { get; set; } public string Label { get; set; } }


    public class JadwalModel
    {
        [JsonPropertyName("jadwal_ID")] public int JadwalID { get; set; }
        [JsonPropertyName("kodeMK")] public string KodeMK { get; set; }
        [JsonPropertyName("mataKuliah")] public string MataKuliah { get; set; }
        [JsonPropertyName("tahunAkademik")] public string TahunAkademik { get; set; }
        [JsonPropertyName("nip")] public string NIP { get; set; }
        [JsonPropertyName("dosen")] public string Dosen { get; set; }
        [JsonPropertyName("hari")] public string Hari { get; set; }
        [JsonPropertyName("jamMulai")] public string JamMulai { get; set; }
        [JsonPropertyName("jamSelesai")] public string JamSelesai { get; set; }
        [JsonPropertyName("kelas")] public string Kelas { get; set; }
        [JsonPropertyName("ruangan")] public string Ruangan { get; set; }
    }
}
