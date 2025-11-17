using AsistenDosen.MAUI.Models;
using AsistenDosen.MAUI.ViewModels;

namespace AsistenDosen.MAUI.ViewsKoordinator
{
    public partial class DataPendaftaran : ContentPage
    {
        private readonly PendaftaranViewModel _viewModel;

        public DataPendaftaran()
        {
            InitializeComponent();
            _viewModel = new PendaftaranViewModel();
            BindingContext = _viewModel;

            Loaded += DataPendaftaran_Loaded;
        }

        private async void DataPendaftaran_Loaded(object sender, EventArgs e)
        {
            try
            {
                await _viewModel.LoadTahunAkademikAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Gagal memuat data: {ex.Message}", "OK");
            }
        }


        private async void OnTahunSelected(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (e.CurrentSelection.FirstOrDefault() is TahunAkademikItem selected)
                {
                    _viewModel.SelectedTahunAkademik = selected;
                    _viewModel.TahunAkademikLabel = selected.Label;
                    _viewModel.IsTahunAkademikDropdownVisible = false;

                    await _viewModel.LoadDataPendaftarAsync(selected.Id);
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Gagal memuat data pendaftar: {ex.Message}", "OK");
            }
        }

        private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            string query = e.NewTextValue?.Trim().ToLower() ?? "";

            if (_viewModel?.AllPendaftar == null || _viewModel.AllPendaftar.Count == 0)
                return;

            IEnumerable<PendaftarItem> filtered;

            if (string.IsNullOrWhiteSpace(query))
            {
                filtered = _viewModel.AllPendaftar;
            }
            else
            {
                filtered = _viewModel.AllPendaftar.Where(x =>
                {
                    var nim = x.Nim?.ToLower() ?? "";
                    var nama = x.Nama?.ToLower() ?? "";
                    var prodi = x.Prodi?.ToLower() ?? "";
                    var email = x.Email?.ToLower() ?? "";

                    // gabungkan semua nama matkul (karena tiap pendaftar bisa punya banyak)
                    var matkul = string.Join(" ", x.MataKuliahList?
                        .Select(m => m.NamaMK?.ToLower()) ?? Array.Empty<string>());

                    return nim.Contains(query) ||
                           nama.Contains(query) ||
                           prodi.Contains(query) ||
                           email.Contains(query) ||
                           matkul.Contains(query);
                });
            }

            // 🔹 Update CollectionView di UI
            MainThread.BeginInvokeOnMainThread(() =>
            {
                _viewModel.PendaftarList.Clear();
                foreach (var item in filtered)
                    _viewModel.PendaftarList.Add(item);
            });

        }


    }
}
