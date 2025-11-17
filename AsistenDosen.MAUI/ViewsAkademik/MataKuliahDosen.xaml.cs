using System.Collections.ObjectModel;
using System.Net.Http.Json;
using System.Linq;
using AsistenDosen.MAUI.Models;
using Microsoft.Maui.Controls;
using System.Diagnostics;

namespace AsistenDosen.MAUI.ViewsAkademik;

public partial class MataKuliahDosen : ContentPage
{
    private readonly HttpClient _httpClient = new()
    {
        BaseAddress = new Uri("https://localhost:44356/api/DataMaster/")
    };

    public ObservableCollection<TahunAkademikItem> TahunList { get; set; } = new();
    public ObservableCollection<MataKuliahPickerModel> MataKuliahList { get; set; } = new();
    public ObservableCollection<DosenModel> DosenList { get; set; } = new();
    public ObservableCollection<MataKuliahDosenView> DataList { get; set; } = new();

    private List<MataKuliahDosenView> _allDataCache = new();
    private List<DosenModel> _allDosenCache = new();

    public MataKuliahDosen()
    {
        InitializeComponent();
        ListDataCollection.ItemsSource = DataList;
        LoadTahunAkademik();
        LoadDosen();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        Debug.WriteLine("[DEBUG] Halaman MataKuliahDosen muncul, refresh otomatis...");

        // Muat ulang data
        LoadTahunAkademik();
        LoadDosen();
    }


    // =====================================================================
    // 🗓️ 1. Load Tahun Akademik
    // =====================================================================
    private async void LoadTahunAkademik()
    {
        try
        {
            var resp = await _httpClient.GetFromJsonAsync<ApiResponse<TahunAkademikItem[]>>("tahunakademik");
            TahunList.Clear();

            var sorted = (resp?.Data ?? [])
                .OrderByDescending(x => x.Tahun)
                .ThenByDescending(x => x.Semester)
                .ToList();

            foreach (var item in sorted)
                TahunList.Add(item);

            TahunPicker.ItemsSource = TahunList;
            FilterTahunPicker.ItemsSource = TahunList;

            Debug.WriteLine($"[DEBUG] Tahun akademik dimuat: {TahunList.Count}");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Gagal memuat tahun akademik:\n{ex.Message}", "OK");
        }
    }

    // =====================================================================
    // 👩‍🏫 2. Load Data Dosen
    // =====================================================================
    private async void LoadDosen()
    {
        try
        {
            var resp = await _httpClient.GetFromJsonAsync<ApiResponse<DosenModel[]>>("dosen");
            DosenList.Clear();

            foreach (var d in resp?.Data ?? [])
                DosenList.Add(d);

            _allDosenCache = DosenList.ToList();
            DosenCollectionView.ItemsSource = DosenList;

            Debug.WriteLine($"[DEBUG] Jumlah dosen dimuat: {DosenList.Count}");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Gagal memuat dosen:\n{ex.Message}", "OK");
        }
    }

    private void OnSearchDosenTextChanged(object sender, TextChangedEventArgs e)
    {
        string keyword = e.NewTextValue?.ToLower() ?? "";
        if (string.IsNullOrWhiteSpace(keyword))
        {
            DosenCollectionView.ItemsSource = _allDosenCache;
            return;
        }

        var filtered = _allDosenCache
            .Where(d => d.NamaDosen.ToLower().Contains(keyword) || d.NIP.ToLower().Contains(keyword))
            .ToList();

        DosenCollectionView.ItemsSource = filtered;
    }

    // =====================================================================
    // 📚 3. Load Mata Kuliah per Tahun Akademik
    // =====================================================================
    private async void OnTahunChanged(object sender, EventArgs e)
    {
        var selectedTahun = TahunPicker.SelectedItem as TahunAkademikItem;
        if (selectedTahun == null)
            return;

        try
        {
            // 🔹 Panggil endpoint matakuliahperiode, bukan matakuliahdosen
            var resp = await _httpClient.GetFromJsonAsync<ApiResponse<MataKuliahPeriodeView[]>>(
                $"matakuliahperiode"
            );

            var data = (resp?.Data ?? [])
                .Where(m => m.TahunAkademik_ID == selectedTahun.TahunAkademik_ID)
                .ToList();

            MataKuliahList.Clear();
            foreach (var m in data)
            {
                MataKuliahList.Add(new MataKuliahPickerModel
                {
                    KodeMK = m.Kode_MK,
                    NamaMK = m.NamaMK
                });
            }

            MataKuliahPicker.ItemsSource = MataKuliahList;
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Gagal memuat mata kuliah:\n{ex.Message}", "OK");
        }
    }


    // =====================================================================
    // 💾 4. Simpan Relasi Mata Kuliah - Dosen
    // =====================================================================
    private async void OnSimpanClicked(object sender, EventArgs e)
    {
        var selectedTahun = TahunPicker.SelectedItem as TahunAkademikItem;
        var selectedMK = MataKuliahPicker.SelectedItem as MataKuliahPickerModel;
        var selectedDosen = DosenList.Where(d => d.IsSelected).ToList();

        if (selectedTahun == null || selectedMK == null || selectedDosen.Count == 0)
        {
            await DisplayAlert("Validasi", "Pilih tahun akademik, mata kuliah, dan minimal satu dosen.", "OK");
            return;
        }

        try
        {
            foreach (var dosen in selectedDosen)
            {
                var payload = new
                {
                    Kode_MK = selectedMK.KodeMK,
                    TahunAkademik_ID = selectedTahun.TahunAkademik_ID,
                    NIP = dosen.NIP
                };

                var resp = await _httpClient.PostAsJsonAsync("matakuliahdosen", payload);
                if (!resp.IsSuccessStatusCode)
                {
                    var msg = await resp.Content.ReadAsStringAsync();
                    Debug.WriteLine($"[WARN] Gagal tambah {dosen.NamaDosen}: {msg}");
                }
            }

            await DisplayAlert("Sukses", "Data Mata Kuliah - Dosen berhasil disimpan.", "OK");
            LoadDataMataKuliahDosen(selectedTahun.TahunAkademik_ID);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Gagal menyimpan data:\n{ex.Message}", "OK");
        }
    }

    // =====================================================================
    // 📋 5. Load Data MataKuliahDosen (Semua / By Tahun Akademik)
    // =====================================================================
    private async void LoadDataMataKuliahDosen(string tahunID = null)
    {
        try
        {
            string url = tahunID == null
                ? "matakuliahdosen"
                : $"matakuliahdosen/{tahunID}";

            Debug.WriteLine($"[DEBUG] Request URL: {url}");

            var resp = await _httpClient.GetFromJsonAsync<ApiResponse<MataKuliahDosenView[]>>(url);

            DataList.Clear();
            foreach (var d in resp?.Data ?? [])
            {
                DataList.Add(d);
                Debug.WriteLine($"[DEBUG] MK-Dosen: {d.NamaMK} - {d.NamaDosen}");
            }

            _allDataCache = DataList.ToList();
            ListDataCollection.ItemsSource = DataList;

            Debug.WriteLine($"[DEBUG] Jumlah data dimuat: {DataList.Count}");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ERROR] Gagal memuat data MK-Dosen: {ex.Message}");
            await DisplayAlert("Error", $"Gagal memuat daftar data:\n{ex.Message}", "OK");
        }
    }

    // =====================================================================
    // 🔎 6. Filter dan Pencarian
    // =====================================================================
    private void OnFilterTahunChanged(object sender, EventArgs e)
    {
        var selectedTahun = FilterTahunPicker.SelectedItem as TahunAkademikItem;
        if (selectedTahun != null)
            LoadDataMataKuliahDosen(selectedTahun.TahunAkademik_ID);
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        string keyword = e.NewTextValue?.ToLower() ?? "";
        if (string.IsNullOrWhiteSpace(keyword))
        {
            ListDataCollection.ItemsSource = _allDataCache;
            return;
        }

        var filtered = _allDataCache
            .Where(x =>
                x.NamaMK.ToLower().Contains(keyword) ||
                x.NamaDosen.ToLower().Contains(keyword))
            .ToList();

        ListDataCollection.ItemsSource = filtered;
    }
}

// =====================================================================
// 🔹 Model Pendukung
// =====================================================================
public class ApiResponse<T>
{
    public int StatusCode { get; set; }
    public string Message { get; set; }
    public T Data { get; set; }
}

public class TahunAkademikItem
{
    public string TahunAkademik_ID { get; set; }
    public string Tahun { get; set; }
    public string Semester { get; set; }
    public string TahunSemester => $"{Tahun} - {Semester}";
}

public class MataKuliahPickerModel
{
    public string KodeMK { get; set; } = string.Empty;
    public string NamaMK { get; set; } = string.Empty;
    public string DisplayNama => $"{KodeMK} - {NamaMK}";
}

public class DosenModel
{
    public string NIP { get; set; }
    public string NamaDosen { get; set; }
    public string DisplayText => $"{NIP} - {NamaDosen}";
    public bool IsSelected { get; set; }
}

public class MataKuliahDosenView
{
    public string Tahun { get; set; }
    public string Semester { get; set; }
    public string Kode_MK { get; set; }
    public string NamaMK { get; set; }
    public string NIP { get; set; }
    public string NamaDosen { get; set; }
    public string TahunAkademik_ID { get; set; }
    public string TahunSemester => $"{Tahun} - {Semester}";
}

public class MataKuliahPeriodeView
{
    public string Kode_MK { get; set; }
    public string NamaMK { get; set; }
    public string TahunAkademik_ID { get; set; }
    public string Tahun { get; set; }
    public string Semester { get; set; }
}

