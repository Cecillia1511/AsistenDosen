using AsistenDosen.MAUI.Models;
using AsistenDosen.MAUI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Threading.Tasks;

namespace AsistenDosen.MAUI.ViewModels
{
    public partial class JadwalMengajarViewModel : ObservableObject
    {
        private readonly IJadwalService _jadwalService;

        [ObservableProperty] bool isLoading;
        [ObservableProperty] string nama;
        [ObservableProperty] string nim;
        [ObservableProperty] ObservableCollection<MatkulItem> mataKuliahList = new();

        public JadwalMengajarViewModel()
        {
            _jadwalService = new JadwalService(App.Configuration);
        }

        public async Task InitializeAsync(string nama, string nim)
        {
            Debug.WriteLine($"[INIT] Nama diterima: '{nama}', NIM: '{nim}'");
            Nama = nama;
            Nim = nim;

            Debug.WriteLine($"[INIT] Asisten: {Nama} ({Nim})");
            await LoadJadwalAsync();
        }

        public async Task LoadJadwalAsync()
        {
            if (string.IsNullOrWhiteSpace(Nim))
            {
                Debug.WriteLine("[LoadJadwalAsync] ⚠️ NIM kosong, data tidak bisa dimuat.");
                return;
            }

            try
            {
                IsLoading = true;
                Debug.WriteLine($"[DEBUG] Ambil jadwal dari server untuk NIM: {Nim}");

                var result = await _jadwalService.GetJadwalMengajarAsync(Nim);

                MataKuliahList.Clear();
                if (result != null && result.Count > 0)
                {
                    foreach (var mk in result)
                        MataKuliahList.Add(mk);

                    Debug.WriteLine($"[DEBUG] ✅ Total jadwal ditemukan: {MataKuliahList.Count}");
                }
                else
                {
                    Debug.WriteLine($"[DEBUG] ⚠️ Tidak ada jadwal untuk {Nim}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ERROR] Gagal load jadwal: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
