using System;
using System.Collections.ObjectModel;
using System.Net.Http;
using System.Net.Http.Json;
using Microsoft.Maui.Controls;

namespace AsistenDosen.MAUI.ViewsAkademik
{
    public partial class TahunAkademik : ContentPage
    {
        private readonly HttpClient _httpClient = new HttpClient();
        private const string BaseUrl = "https://localhost:44356/api/DataMaster/tahunakademik";

        public ObservableCollection<TahunAkademikMaster> TahunList { get; set; } = new();

        private bool _isEditMode = false;
        private string _editId = null;

        public TahunAkademik()
        {
            InitializeComponent();
            TahunAkademikList.ItemsSource = TahunList;
            LoadData();
        }

        private async void LoadData()
        {
            try
            {
                var response = await _httpClient.GetFromJsonAsync<ApiResponse>(BaseUrl);
                TahunList.Clear();

                foreach (var item in response.data)
                    TahunList.Add(item);
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Gagal memuat data: {ex.Message}", "OK");
            }
        }

        private async void OnSimpanClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(EntryTahun.Text) || PickerSemester.SelectedItem == null)
            {
                await DisplayAlert("Peringatan", "Harap isi semua field.", "OK");
                return;
            }

            try
            {
                if (_isEditMode)
                {
                    // === MODE EDIT ===
                    var updateData = new
                    {
                        Tahun = EntryTahun.Text,
                        Semester = PickerSemester.SelectedItem.ToString()
                    };

                    var result = await _httpClient.PutAsJsonAsync($"{BaseUrl}/update/{_editId}", updateData);

                    if (result.IsSuccessStatusCode)
                    {
                        await DisplayAlert("Sukses", "Data berhasil diperbarui.", "OK");
                        _isEditMode = false;
                        _editId = null;
                        BtnSimpan.Text = "Simpan";
                        EntryTahun.Text = string.Empty;
                        PickerSemester.SelectedItem = null;
                        LoadData();
                    }
                    else
                    {
                        await DisplayAlert("Gagal", "Gagal memperbarui data.", "OK");
                    }
                }
                else
                {
                    // === MODE TAMBAH ===
                    int nextNumber = TahunList.Count > 0
                        ? int.Parse(TahunList[^1].TahunAkademik_ID.Substring(2)) + 1
                        : 1;

                    var newData = new TahunAkademikMaster
                    {
                        TahunAkademik_ID = $"TA{nextNumber:00}",
                        Tahun = EntryTahun.Text,
                        Semester = PickerSemester.SelectedItem.ToString(),
                        IsActive = false
                    };

                    var result = await _httpClient.PostAsJsonAsync(BaseUrl, newData);

                    if (result.IsSuccessStatusCode)
                    {
                        await DisplayAlert("Sukses", "Data berhasil disimpan.", "OK");
                        EntryTahun.Text = string.Empty;
                        PickerSemester.SelectedItem = null;
                        LoadData();
                    }
                    else
                    {
                        await DisplayAlert("Gagal", "Terjadi kesalahan saat menyimpan data.", "OK");
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", ex.Message, "OK");
            }
        }

        private async void OnEditClicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is TahunAkademikMaster data)
            {
                // 🚫 Cegah edit jika aktif
                if (data.IsActive)
                {
                    await DisplayAlert("Tidak Dapat Diedit",
                        "Tahun akademik yang sedang aktif tidak dapat diedit.",
                        "OK");
                    return;
                }

                // ✅ Lanjut edit jika tidak aktif
                EntryTahun.Text = data.Tahun;
                PickerSemester.SelectedItem = data.Semester;
                _editId = data.TahunAkademik_ID;
                _isEditMode = true;
                BtnSimpan.Text = "Update";

                await MainScrollView.ScrollToAsync(0, 0, true);
            }
        }

        private async void OnDeleteClicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is TahunAkademikMaster data)
            {
                // 🚫 Cegah hapus jika aktif
                if (data.IsActive)
                {
                    await DisplayAlert("Tidak Dapat Dihapus",
                        "Tahun akademik yang sedang aktif tidak dapat dihapus.",
                        "OK");
                    return;
                }

                bool confirm = await DisplayAlert("Konfirmasi",
                    $"Apakah Anda yakin ingin menghapus data {data.Tahun} - {data.Semester} ?",
                    "Ya", "Batal");

                if (!confirm)
                    return;

                try
                {
                    var result = await _httpClient.DeleteAsync($"{BaseUrl}/{data.TahunAkademik_ID}");

                    if (result.IsSuccessStatusCode)
                    {
                        await DisplayAlert("Sukses", "Data berhasil dihapus.", "OK");
                        LoadData();
                    }
                    else
                    {
                        await DisplayAlert("Gagal", "Gagal menghapus data.", "OK");
                    }
                }
                catch (Exception ex)
                {
                    await DisplayAlert("Error", $"Terjadi kesalahan: {ex.Message}", "OK");
                }
            }
        }



        // Model Data
        public class TahunAkademikMaster
        {
            public string TahunAkademik_ID { get; set; }
            public string Tahun { get; set; }
            public string Semester { get; set; }
            public bool IsActive { get; set; }
        }

        public class ApiResponse
        {
            public int statusCode { get; set; }
            public string message { get; set; }
            public TahunAkademikMaster[] data { get; set; }
        }
    }
}
