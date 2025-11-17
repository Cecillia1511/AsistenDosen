using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using Microsoft.Maui.Controls;

namespace AsistenDosen.MAUI.ViewsAkademik
{
    public partial class MataKuliahPeriode : ContentPage
    {
        private readonly HttpClient _httpClient = new();
        private const string BaseUrl = "https://localhost:44356/api/DataMaster";

        public ObservableCollection<TahunAkademikModel> TahunList { get; set; } = new();
        public ObservableCollection<MataKuliahModel> MataKuliahList { get; set; } = new();
        public ObservableCollection<PeriodeModel> PeriodeList { get; set; } = new();

        // ✳️ Koleksi hasil filter & search
        public ObservableCollection<PeriodeModel> FilteredPeriodeList { get; set; } = new();

        public ObservableCollection<MataKuliahModel> MataKuliahSI { get; set; } = new();
        public ObservableCollection<MataKuliahModel> MataKuliahTI { get; set; } = new();

        private TahunAkademikModel selectedTahun;
        private TahunAkademikModel filterTahun;

        public MataKuliahPeriode()
        {
            InitializeComponent();
            BindingContext = this;
            LoadTahunAkademik();
            LoadMataKuliah();
            LoadPeriode();
        }

        private async void LoadTahunAkademik()
        {
            var resp = await _httpClient.GetFromJsonAsync<ApiResponse<TahunAkademikModel[]>>($"{BaseUrl}/tahunakademik");
            TahunList.Clear();
            if (resp?.Data != null)
            {
                var sorted = resp.Data.OrderByDescending(t => t.Tahun).ThenByDescending(t => t.Semester);
                foreach (var t in sorted)
                    TahunList.Add(t);
            }

            PickerTahunAkademik.ItemsSource = TahunList;
            FilterTahunPicker.ItemsSource = TahunList;
        }

        private async void LoadMataKuliah()
        {
            var resp = await _httpClient.GetFromJsonAsync<ApiResponse<MataKuliahModel[]>>($"{BaseUrl}/matakuliahpraktikum");
            MataKuliahSI.Clear();
            MataKuliahTI.Clear();

            if (resp?.Data != null)
            {
                foreach (var m in resp.Data)
                {
                    var mk = new MataKuliahModel { Kode_MK = m.Kode_MK, NamaMK = m.NamaMK };
                    if (m.Kode_MK.StartsWith("SI"))
                        MataKuliahSI.Add(mk);
                    else if (m.Kode_MK.StartsWith("TK"))
                        MataKuliahTI.Add(mk);

                    MataKuliahList.Add(mk);
                }
            }

            CVMataKuliahSI.ItemsSource = MataKuliahSI;
            CVMataKuliahTI.ItemsSource = MataKuliahTI;
        }

        private async void LoadPeriode()
        {
            var resp = await _httpClient.GetFromJsonAsync<ApiResponse<PeriodeModel[]>>($"{BaseUrl}/matakuliahperiode");
            PeriodeList.Clear();
            FilteredPeriodeList.Clear();

            if (resp?.Data != null)
            {
                foreach (var p in resp.Data)
                {
                    PeriodeList.Add(p);
                    FilteredPeriodeList.Add(p); // awalnya semua tampil
                }
            }

            CVPeriode.ItemsSource = FilteredPeriodeList;
        }

        // ✳️ Filter Tahun Akademik
        private void OnFilterTahunChanged(object sender, EventArgs e)
        {
            filterTahun = FilterTahunPicker.SelectedItem as TahunAkademikModel;
            ApplyFilterAndSearch();
        }

        // ✳️ Search Mata Kuliah
        private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilterAndSearch();
        }

        // ✳️ Gabungan Filter + Search
        private void ApplyFilterAndSearch()
        {
            var keyword = SearchBarPeriode.Text?.Trim().ToLower() ?? "";
            var filtered = PeriodeList.AsEnumerable();

            if (filterTahun != null)
                filtered = filtered.Where(p => p.TahunAkademik_ID == filterTahun.TahunAkademik_ID);

            if (!string.IsNullOrEmpty(keyword))
                filtered = filtered.Where(p => p.NamaMK.ToLower().Contains(keyword) ||
                                               p.Kode_MK.ToLower().Contains(keyword));

            CVPeriode.ItemsSource = filtered.ToList();
        }


        private async void OnSimpanClicked(object sender, EventArgs e)
        {
            if (PickerTahunAkademik.SelectedItem == null)
            {
                await DisplayAlert("Peringatan", "Harap pilih Tahun Akademik.", "OK");
                return;
            }

            selectedTahun = PickerTahunAkademik.SelectedItem as TahunAkademikModel;
            var selectedMataKuliah = MataKuliahList.Where(m => m.IsSelected).ToList();
            if (!selectedMataKuliah.Any())
            {
                await DisplayAlert("Peringatan", "Harap pilih minimal 1 Mata Kuliah.", "OK");
                return;
            }

            foreach (var mk in selectedMataKuliah)
            {
                var model = new { Kode_MK = mk.Kode_MK, TahunAkademik_ID = selectedTahun.TahunAkademik_ID };
                await _httpClient.PostAsJsonAsync($"{BaseUrl}/matakuliahperiode", model);
            }

            await DisplayAlert("Sukses", "✅ Data berhasil disimpan.", "OK");
            LoadPeriode();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            LoadMataKuliah();
            LoadPeriode();    
        }


        // ===== Model =====
        public class TahunAkademikModel
        {
            public string TahunAkademik_ID { get; set; }
            public string Tahun { get; set; }
            public string Semester { get; set; }
            public string TahunSemesterDisplay => $"{Tahun} - {Semester}";
        }

        public class MataKuliahModel
        {
            public string Kode_MK { get; set; }
            public string NamaMK { get; set; }
            public bool IsSelected { get; set; }
        }

        public class PeriodeModel
        {
            public string Kode_MK { get; set; }
            public string NamaMK { get; set; }
            public string TahunAkademik_ID { get; set; }
            public string Tahun { get; set; }
            public string Semester { get; set; }
            public string TahunSemesterDisplay => $"{Tahun} - {Semester}";
        }

        public class ApiResponse<T>
        {
            public int StatusCode { get; set; }
            public string Message { get; set; }
            public T Data { get; set; }
        }
    }
}
