using AsistenDosen.MAUI.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Graphics;
using Newtonsoft.Json;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Json;
using System.Windows.Input;

namespace AsistenDosen.MAUI.ViewModels
{
    public partial class PersetujuanViewModel : ObservableObject
    {
        private readonly HttpClient _httpClient;

        public PersetujuanViewModel()
        {
            _httpClient = new HttpClient { BaseAddress = new Uri("https://localhost:44356") };

            TahunAkademikList = new ObservableCollection<TahunAkademikItem>();
            DaftarPengajuan = new ObservableCollection<PengajuanItem>();

            ToggleTahunDropdownCommand = new Command(() =>
                IsTahunDropdownVisible = !IsTahunDropdownVisible
            );

            LoadTahunAkademikAsync();
        }

        
            // ==========================
            // 🔹 PROPERTI UMUM
            // ==========================
        [ObservableProperty] bool isLoading;
        [ObservableProperty] bool isTahunDropdownVisible;

        [ObservableProperty]
        TahunAkademikItem selectedTahunAkademik;

        partial void OnSelectedTahunAkademikChanged(TahunAkademikItem value)
        {
            if (value != null)
            {
                OnPropertyChanged(nameof(SelectedTahunAkademikLabel));
                LoadPengajuanAsync(value.Id);
            }
        }


        public ObservableCollection<TahunAkademikItem> TahunAkademikList { get; set; }
        public ObservableCollection<PengajuanItem> DaftarPengajuan { get; set; }

        public string SelectedTahunAkademikLabel => SelectedTahunAkademik?.Label ?? "Pilih Tahun Akademik";

        public Command ToggleTahunDropdownCommand { get; }


        // ==========================
        // 🔹 LOAD TAHUN AKADEMIK
        // ==========================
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
                    TahunAkademikList.Clear();

                    // 🔽 Urutkan berdasarkan angka setelah "TA", DESCENDING
                    var orderedList = result.Data
                        .OrderByDescending(x =>
                        {
                            // Ambil angka setelah "TA" (misal "TA03" -> 3)
                            if (x.Id?.StartsWith("TA") == true)
                            {
                                var numberPart = x.Id.Substring(2); // ambil setelah "TA"
                                return int.TryParse(numberPart, out var num) ? num : 0;
                            }
                            return 0;
                        })
                        .ToList();

                    foreach (var item in orderedList)
                    {
                        TahunAkademikList.Add(new TahunAkademikItem
                        {
                            Id = item.Id,
                            Label = $"{item.SKS} {item.Tahun}"
                        });
                    }
                });
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Error", $"Gagal ambil tahun akademik: {ex.Message}", "OK");
            }
        }


        // ==========================
        // 🔹 LOAD DAFTAR PENGAJUAN
        // ==========================
        private bool _isPengajuanLoading = false;

        public async Task LoadPengajuanAsync(string tahunId)
        {
            if (_isPengajuanLoading) return;
            _isPengajuanLoading = true;

            Debug.WriteLine($"LoadPengajuanAsync dipanggil untuk tahunId {tahunId} pada {DateTime.Now}");

            try
            {
                if (string.IsNullOrEmpty(tahunId)) return;

                IsLoading = true;

                var response = await _httpClient.GetAsync($"/api/pendaftaran/list-approve/{tahunId}");
                if (!response.IsSuccessStatusCode) return;

                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<PengajuanResponse>(json);

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    DaftarPengajuan.Clear();
                    _allPengajuan.Clear();

                    if (result?.Data != null)
                    {
                        foreach (var item in result.Data)
                        {
                            DaftarPengajuan.Add(item);
                            _allPengajuan.Add(item);
                        }
                    }
                });

            }
            finally
            {
                IsLoading = false;
                _isPengajuanLoading = false;
            }
        }


        // ==========================
        // 🔹 APPROVE COMMAND
        // ==========================
        [RelayCommand]
        public async Task ApproveAsync(PengajuanItem item)
        {
            if (item == null) return;

            bool confirm = await Application.Current.MainPage.DisplayAlert(
                "Konfirmasi",
                $"Setujui jadwal untuk {item.Nama} ({item.NIM})?",
                "Ya", "Batal");

            if (!confirm) return;

            Debug.WriteLine($"POST approve-jadwal: NIM={item.NIM?.Trim()}, JadwalId={item.JadwalId}");

            try
            {
                var response = await _httpClient.PostAsJsonAsync("/api/pendaftaran/approve-jadwal", new
                {
                    NIM = item.NIM?.Trim(),
                    JadwalIDs = new List<int> { item.JadwalId }
                });

                var content = await response.Content.ReadAsStringAsync();
                Debug.WriteLine($"Status: {response.StatusCode}, Content: {content}");

                if (response.IsSuccessStatusCode)
                {
                    item.IsApproved = true; // ganti status di UI
                    await Application.Current.MainPage.DisplayAlert("Sukses", "Jadwal disetujui.", "OK");
                }
                else
                {
                    dynamic errJson = JsonConvert.DeserializeObject<dynamic>(content);

                    // 🔹 Cek jika ada field asistenSudahApprove
                    if (errJson?.asistenSudahApprove != null)
                    {
                        string daftarAsisten = "";
                        foreach (var a in errJson.asistenSudahApprove)
                        {
                            daftarAsisten += $"- {a.Nama} ({a.NIM})\n";
                        }

                        await Application.Current.MainPage.DisplayAlert(
                            "Jadwal Penuh",
                            $"Tidak bisa approve. Asisten yang sudah approve:\n{daftarAsisten}",
                            "OK"
                        );
                    }
                    else if (errJson?.conflicts != null)
                    {
                        // Kalau ada jadwal bentrok
                        var conflicts = errJson.conflicts;
                        string detail = "";
                        foreach (var c in conflicts)
                        {
                            detail += $"- {c.namaMK} ({c.kelas}) - {c.hari} {c.jam}\n";
                        }
                        await Application.Current.MainPage.DisplayAlert(
                            "Jadwal Bentrok",
                            $"Tidak bisa approve karena bentrok dengan:\n{detail}",
                            "OK"
                        );
                    }
                    else
                    {
                        // Error umum
                        string msg = errJson?.message ?? "Terjadi kesalahan.";
                        await TampilkanPesanErrorAsync(response);
                    }
                }
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Error", $"Terjadi kesalahan: {ex.Message}", "OK");
            }
        }



        [RelayCommand]
        public async Task ToggleApproveAsync(PengajuanItem item)
        {
            if (item == null) return;

            string action = item.IsApproved ? "batalkan approve" : "setujui";
            bool confirm = await Application.Current.MainPage.DisplayAlert(
                "Konfirmasi",
                $"Apakah ingin {action} jadwal untuk {item.Nama} ({item.NIM})?",
                "Ya", "Batal");

            if (!confirm) return;

            try
            {
                var response = await _httpClient.PostAsJsonAsync("/api/pendaftaran/approve-jadwal", new
                {
                    NIM = item.NIM?.Trim(),
                    JadwalIDs = new List<int> { item.JadwalId },
                    Approve = !item.IsApproved // ✅ ini kuncinya
                });

                var content = await response.Content.ReadAsStringAsync();
                Debug.WriteLine($"Status: {response.StatusCode}, Content: {content}");

                if (response.IsSuccessStatusCode)
                {
                    item.IsApproved = !item.IsApproved;
                }
                else
                {
                    await TampilkanPesanErrorAsync(response);
                }
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Error", ex.Message, "OK");
            }
        }


        private async Task TampilkanPesanErrorAsync(HttpResponseMessage response)
        {
            var content = await response.Content.ReadAsStringAsync();
            try
            {
                dynamic errJson = JsonConvert.DeserializeObject<dynamic>(content);
                string message = errJson?.message ?? "Terjadi kesalahan.";
                string detail = "";

                // 🔹 Jika ada daftar asisten yang sudah approve
                if (errJson?.asistenSudahApprove != null)
                {
                    detail = "Asisten yang sudah approve:\n";
                    foreach (var a in errJson.asistenSudahApprove)
                    {
                        detail += $"- {a.nama} ({a.nim})\n";
                    }
                }

                // 🔹 Jika ada daftar jadwal bentrok
                if (errJson?.conflicts != null)
                {
                    detail += "\nJadwal bentrok dengan:\n";
                    foreach (var c in errJson.conflicts)
                    {
                        detail += $"- {c.namaMK} ({c.kelas}) - {c.hari} {c.jam}\n";
                    }
                }

                // 🔹 Gabungkan jadi pesan akhir
                string finalMessage = string.IsNullOrWhiteSpace(detail)
                    ? message
                    : $"{message}\n\n{detail}";

                await Application.Current.MainPage.DisplayAlert("Gagal", finalMessage, "OK");
            }
            catch
            {
                await Application.Current.MainPage.DisplayAlert("Gagal", content, "OK");
            }
        }



        private List<PengajuanItem> _allPengajuan = new();
        

        private string _searchQuery;
        public string SearchQuery
        {
            get => _searchQuery;
            set
            {
                if (_searchQuery != value)
                {
                    _searchQuery = value;
                    OnPropertyChanged();
                    FilterDaftarPengajuan();
                }
            }
        }


        private void FilterDaftarPengajuan()
        {
            if (_allPengajuan == null || _allPengajuan.Count == 0)
                return;

            IEnumerable<PengajuanItem> filtered;

            if (string.IsNullOrWhiteSpace(SearchQuery))
            {
                filtered = _allPengajuan;
            }
            else
            {
                var keywords = SearchQuery
                    .ToLower()
                    .Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);

                if (keywords.Length == 1)
                {
                    var k = keywords[0];
                    filtered = _allPengajuan.Where(x =>
                        (x.NIM?.ToLower().Contains(k) ?? false) ||
                        (x.Nama?.ToLower().Contains(k) ?? false) ||
                        (x.NamaMk?.ToLower().Contains(k) ?? false) ||
                        (x.NamaKelas?.ToLower().Contains(k) ?? false) ||
                        (x.Hari?.ToLower().Contains(k) ?? false) ||
                        (x.JamRange?.ToLower().Contains(k) ?? false)
                    );
                }
                else
                {
                    // 🔹 Ambil kata pertama sebagai matkul, kedua sebagai kelas
                    var mkKeyword = keywords[0];
                    var kelasKeyword = keywords[1];

                    filtered = _allPengajuan.Where(x =>
                    {
                        var mk = x.NamaMk?.ToLower() ?? "";
                        var kelas = x.NamaKelas?.ToLower() ?? "";

                        return mk.Contains(mkKeyword) &&
                               kelas.Equals(kelasKeyword, StringComparison.OrdinalIgnoreCase);
                    });
                }
            }

            MainThread.BeginInvokeOnMainThread(() =>
            {
                DaftarPengajuan.Clear();
                foreach (var item in filtered)
                    DaftarPengajuan.Add(item);
            });
        }


    }
}
