using AsistenDosen.MAUI.Models;
using Newtonsoft.Json;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using AsistenDosen.MAUI.ViewsKoordinator;
using AsistenDosen.MAUI.ViewsKaprodi;

namespace AsistenDosen.MAUI.ViewModels
{
    public class AkunAsistenDosenViewModel : BindableObject
    {
        public ObservableCollection<AsistenDosenModel> AsistenList { get; set; }
        public ObservableCollection<AsistenDosenModel> FilteredAsistenList { get; set; }
        public ObservableCollection<TahunAkademikItem> TahunAkademikList { get; set; }

        private bool _isTahunDropdownVisible;
        public bool IsTahunDropdownVisible
        {
            get => _isTahunDropdownVisible;
            set { _isTahunDropdownVisible = value; OnPropertyChanged(); }
        }

        private string _searchText;
        public string SearchText
        {
            get => _searchText;
            set { _searchText = value; OnPropertyChanged(); ApplyFilter(); }
        }

        private TahunAkademikItem _selectedTahunAkademik;
        public TahunAkademikItem SelectedTahunAkademik
        {
            get => _selectedTahunAkademik;
            set
            {
                if (_selectedTahunAkademik != value)
                {
                    _selectedTahunAkademik = value;
                    OnPropertyChanged();
                    if (_selectedTahunAkademik != null)
                        _ = LoadAsistenDosen();
                }
            }
        }

        private string _currentUserRole;
        public string CurrentUserRole
        {
            get => _currentUserRole;
            set
            {
                _currentUserRole = value;
                OnPropertyChanged();
            }
        }

        public ICommand ToggleTahunDropdownCommand { get; }
        public ICommand NavigateToDetailCommand { get; }

        public AkunAsistenDosenViewModel(string role)
        {
            CurrentUserRole = role;

            // Inisialisasi list
            AsistenList = new ObservableCollection<AsistenDosenModel>();
            FilteredAsistenList = new ObservableCollection<AsistenDosenModel>();
            TahunAkademikList = new ObservableCollection<TahunAkademikItem>();

            System.Diagnostics.Debug.WriteLine($"[DEBUG] CurrentUserRole di ViewModel: '{CurrentUserRole}'");

            // Toggle dropdown tahun akademik
            ToggleTahunDropdownCommand = new Command(() =>
            {
                IsTahunDropdownVisible = !IsTahunDropdownVisible;
            });

            // Command navigasi ke detail sesuai role
            NavigateToDetailCommand = new Command<AsistenDosenModel>(async (asisten) =>
            {
                if (asisten == null || SelectedTahunAkademik == null)
                    return;

                var tahunId = SelectedTahunAkademik.Id;

                // Debug output sebelum navigasi
                System.Diagnostics.Debug.WriteLine($"[DEBUG] NavigateToDetailCommand triggered. Role: '{CurrentUserRole}'");

                if (CurrentUserRole == "Koordinator")
                {
                    await Application.Current.MainPage.Navigation.PushAsync(
                        new DetailAsistenPage(asisten, SelectedTahunAkademik.Id));
                }
                else if (CurrentUserRole == "Kaprodi")
                {
                    await Application.Current.MainPage.Navigation.PushAsync(
                        new DetailAsistenPage2(asisten, SelectedTahunAkademik.Id));
                }
            });

            // Load tahun akademik
            Task.Run(async () => await LoadTahunAkademik());
        }

        private async Task LoadTahunAkademik()
        {
            try
            {
                using var client = new HttpClient();
                var response = await client.GetStringAsync("https://localhost:44356/api/pendaftaran/tahun-akademik");

                // Deserialize ke generic ApiResponse<List<TahunAkademikApiItem>>
                var resultObj = JsonConvert.DeserializeObject<ApiResponse<List<TahunAkademikApiItem>>>(response);
                if (resultObj == null || resultObj.StatusCode != 200 || resultObj.Data == null) return;

                // Urutkan di background (tidak butuh UI thread)
                var orderedData = resultObj.Data
                    .OrderByDescending(x =>
                    {
                        var digits = System.Text.RegularExpressions.Regex.Match(x.Id ?? "", @"\d+").Value;
                        return int.TryParse(digits, out var num) ? num : 0;
                    })
                    .ToList();

                // Update koleksi dan pilih default di UI thread
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    TahunAkademikList.Clear();
                    foreach (var item in orderedData)
                    {
                        TahunAkademikList.Add(new TahunAkademikItem
                        {
                            Id = item.Id,
                            Label = $"{item.SKS} - {item.Tahun}"
                        });
                    }

                    // <-- PENTING: set property (bukan backing field) supaya setter terpanggil
                    if (TahunAkademikList.Count > 0)
                    {
                        SelectedTahunAkademik = TahunAkademikList.First();
                    }
                });
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Error",
                    $"Terjadi kesalahan saat mengambil Tahun Akademik: {ex.Message}", "OK");
            }
        }


        private async Task LoadAsistenDosen()
        {
            if (SelectedTahunAkademik == null) return;

            try
            {
                using var client = new HttpClient();
                var url = $"https://localhost:44356/api/asistendosen/by-tahun-akademik?tahunAkademikId={SelectedTahunAkademik.Id}";
                var response = await client.GetStringAsync(url);
                var resultObj = JsonConvert.DeserializeObject<AsistenApiResponse>(response);

                if (resultObj.StatusCode == 200)
                {
                    AsistenList.Clear();
                    foreach (var item in resultObj.Data)
                    {
                        AsistenList.Add(new AsistenDosenModel
                        {
                            NIM = item.NIM,
                            Nama = item.Nama,
                            TahunAkademik = resultObj.TahunAkademik
                        });
                    }
                    ApplyFilter();
                }
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Error",
                    $"Terjadi kesalahan saat mengambil Asisten Dosen: {ex.Message}", "OK");
            }
        }

        private void ApplyFilter()
        {
            FilteredAsistenList.Clear();
            var filtered = AsistenList
                .Where(a =>
                    string.IsNullOrWhiteSpace(SearchText) ||
                    a.NIM.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                    a.Nama.Contains(SearchText, StringComparison.OrdinalIgnoreCase))
                .OrderBy(a => a.NIM)
                .ToList();

            int nomor = 1;
            foreach (var item in filtered)
            {
                FilteredAsistenList.Add(new AsistenDosenModel
                {
                    Nomor = nomor++,
                    NIM = item.NIM,
                    Nama = item.Nama,
                    TahunAkademik = item.TahunAkademik,
                    TahunAkademikId = SelectedTahunAkademik.Id
                });
            }
        }

        #region API Response Models
        public class ApiResponse<T>
        {
            public int StatusCode { get; set; }
            public string Message { get; set; }
            public T Data { get; set; }
        }

        private class TahunAkademikApiItem
        {
            public string Id { get; set; }
            public string Tahun { get; set; }
            public string SKS { get; set; }
        }
        private class AsistenApiResponse
        {
            public int StatusCode { get; set; }
            public string TahunAkademik { get; set; }
            public AsistenApiItem[] Data { get; set; }
        }
        private class AsistenApiItem
        {
            public int Nomor { get; set; }
            public string NIM { get; set; }
            public string Nama { get; set; }
        }

        public class UserSession
        {
            // Singleton instance
            private static UserSession _current;
            public static UserSession Current => _current ??= new UserSession();

            // Properties
            public string Username { get; set; }
            public string Role { get; set; }

            private UserSession() { }
        }

        #endregion
    }
}
