using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AsistenDosen.MAUI.Models;
using AsistenDosen.MAUI.Services;
using System.Collections.ObjectModel;
using System.Diagnostics;
using AsistenDosen.Maui.Models;

namespace AsistenDosen.MAUI.ViewModels
{
    public partial class HomePageAkademikViewModel : ObservableObject
    {
        private readonly IJadwalService _jadwalService;
        private readonly ITahunAkademikService _tahunService;

        public HomePageAkademikViewModel(IJadwalService jadwalService, ITahunAkademikService tahunService)
        {
            _jadwalService = jadwalService;
            _tahunService = tahunService;

            TahunAkademikList = new ObservableCollection<JadwalOption>();
            JadwalList = new ObservableCollection<JadwalTampil>();
            FilteredJadwalList = new ObservableCollection<JadwalTampil>();
        }

        // === PROPERTIES ===
        [ObservableProperty]
        private string namaUser;

        [ObservableProperty]
        private ObservableCollection<JadwalOption> tahunAkademikList;

        [ObservableProperty]
        private JadwalOption selectedTahunAkademik;

        [ObservableProperty]
        private bool isTahunDropdownVisible;

        [ObservableProperty]
        private ObservableCollection<JadwalTampil> jadwalList;

        [ObservableProperty]
        private ObservableCollection<JadwalTampil> filteredJadwalList;

        [ObservableProperty]
        private string tahunAkademikSearchText = string.Empty;

        [ObservableProperty]
        private string userRole = App.user?.Role?.ToLower() ?? "dosen";

        public ObservableCollection<JadwalTampil> AllJadwalList { get; set; } = new();

        [RelayCommand]
        private void ToggleTahunDropdown() => IsTahunDropdownVisible = !IsTahunDropdownVisible;

        [ObservableProperty]
        private ObservableCollection<string> prodiList = new()
        {
            "Semua Prodi",
            "Sistem Informasi",
            "Teknik Informatika"
        };

        [ObservableProperty]
        private string selectedProdi = "Semua Prodi";

        [ObservableProperty]
        private bool isProdiDropdownVisible;

        [RelayCommand]
        private void ToggleProdiDropdown() => IsProdiDropdownVisible = !IsProdiDropdownVisible;

        // === INIT ===
        public async Task InitializeAsync()
        {
            try
            {
                Debug.WriteLine("[VIEWMODEL] Initializing HomePageAkademik...");
                await LoadTahunAkademikAsync();

                if (TahunAkademikList.Count > 0)
                {
                    SelectedTahunAkademik = TahunAkademikList[0];
                    await LoadJadwalAsync();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[VIEWMODEL] InitializeAsync error: {ex.Message}");
            }
        }

        private async Task LoadTahunAkademikAsync()
        {
            try
            {
                var result = await _tahunService.GetDropdownAsync();
                TahunAkademikList.Clear();

                if (result != null)
                {
                    var orderedResult = result
                        .OrderByDescending(t =>
                        {
                            var idStr = t.Id?.Replace("TA", "") ?? "0";
                            return int.TryParse(idStr, out var num) ? num : 0;
                        }).ToList();

                    foreach (var item in orderedResult)
                        TahunAkademikList.Add(item);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[VIEWMODEL] LoadTahunAkademikAsync error: {ex.Message}");
            }
        }

        public async Task LoadJadwalAsync()
        {
            if (SelectedTahunAkademik == null) return;
            Debug.WriteLine($"[DEBUG] UserRole dari App.user: {UserRole}");

            try
            {
                List<JadwalTampil> rawData;

                if (UserRole == "koordinator")
                {
                    rawData = await _jadwalService.GetJadwalWithAsistenByTahunAsync(SelectedTahunAkademik.Id);
                    Debug.WriteLine("[ROLE] Koordinator → GetJadwalWithAsistenByTahunAsync dipanggil");
                }
                else if (UserRole == "akademik")
                {
                    rawData = await _jadwalService.GetJadwalWithAsistenByTahunAsync(SelectedTahunAkademik.Id);
                    Debug.WriteLine("[ROLE] Akademik → GetJadwalWithAsistenByTahunAsync dipanggil");
                }
                else if (UserRole == "kaprodi")
                {
                    rawData = await _jadwalService.GetJadwalWithAsistenByTahunAsync(SelectedTahunAkademik.Id);
                    Debug.WriteLine("[ROLE] Kaprodi → GetJadwalWithAsistenByTahunAsync dipanggil");
                }
                else
                {
                    Debug.WriteLine("[ROLE] Tidak dikenali, default ke jadwal kosong");
                    rawData = new List<JadwalTampil>();
                }

                JadwalList.Clear();
                AllJadwalList.Clear();
                FilteredJadwalList.Clear();

                if (rawData != null && rawData.Count > 0)
                {
                    foreach (var item in rawData)
                    {
                        var jadwal = new JadwalTampil
                        {
                            JadwalID = item.JadwalID,
                            KodeMK = item.KodeMK,
                            NamaMK = item.NamaMK,
                            SKS = item.SKS,
                            Kelas = item.Kelas ?? "",
                            NIP = item.NIP,
                            NamaDosen = item.NamaDosen,
                            Hari = item.Hari,
                            WaktuMulai = item.WaktuMulai ?? "",
                            WaktuSelesai = item.WaktuSelesai ?? "",
                            Ruangan = item.Ruangan ?? "",
                            Prodi = item.Prodi ?? "",
                            Asisten1 = item.Asisten1 ?? "",
                            Asisten2 = item.Asisten2 ?? "",
                        };

                        JadwalList.Add(jadwal);
                        AllJadwalList.Add(jadwal);
                        FilteredJadwalList.Add(jadwal);
                    }
                }

                Debug.WriteLine($"[VIEWMODEL] Berhasil load {JadwalList.Count} jadwal (Role: {UserRole})");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[VIEWMODEL] LoadJadwalAsync error: {ex.Message}");
                JadwalList.Clear();
            }
        }


        public void ApplyFilters(string keyword = "")
        {
            IEnumerable<JadwalTampil> source = AllJadwalList;

            // Filter prodi
            if (SelectedProdi != "Semua Prodi")
            {
                source = source.Where(j =>
                {
                    var kode = j.KodeMK?.ToUpper() ?? "";

                    if (SelectedProdi == "Sistem Informasi") return kode.StartsWith("SI");
                    if (SelectedProdi == "Teknik Informatika") return kode.StartsWith("TK");
                    return true;
                });
            }

            // Filter keyword
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.ToLower();
                source = source.Where(j =>
                    (j.KodeMK?.ToLower().Contains(keyword) ?? false) ||
                    (j.NamaMK?.ToLower().Contains(keyword) ?? false) ||
                    (j.SKS.ToString().Contains(keyword)) ||
                    (j.Kelas?.ToLower().Contains(keyword) ?? false) ||
                    (j.NIP?.ToLower().Contains(keyword) ?? false) ||
                    (j.NamaDosen?.ToLower().Contains(keyword) ?? false) ||
                    (j.Hari?.ToLower().Contains(keyword) ?? false) ||
                    (j.WaktuMulai?.ToLower().Contains(keyword) ?? false) ||
                    (j.WaktuSelesai?.ToLower().Contains(keyword) ?? false) ||
                    (j.Ruangan?.ToLower().Contains(keyword) ?? false) ||
                    (j.Asisten1?.ToLower().Contains(keyword) ?? false) ||
                    (j.Asisten2?.ToLower().Contains(keyword) ?? false)
                );
            }

            FilteredJadwalList.Clear();
            foreach (var j in source)
                FilteredJadwalList.Add(j);
        }
    }
}
