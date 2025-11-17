using AsistenDosen.MAUI.Models;
using AsistenDosen.MAUI.ViewModels;
using Microsoft.Maui.Controls;

namespace AsistenDosen.MAUI.ViewsAkademik
{
    public partial class EditJadwal : ContentPage
    {
        private readonly EditJadwalViewModel _viewModel;

        public EditJadwal(int jadwalId)
        {
            InitializeComponent();
            _viewModel = new EditJadwalViewModel(jadwalId);
            BindingContext = _viewModel;
        }

        // ============ EVENT HANDLER DROPDOWN ============
        private void OnTahunAkademikSelected(object sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection?.FirstOrDefault() is EditJadwalViewModel.TahunAkademikItem selected)
            {
                _viewModel.SelectTahunAkademik(selected);
            }
        }

        private void OnMataKuliahSelected(object sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection?.FirstOrDefault() is EditJadwalViewModel.MataKuliahItem selected)
            {
                _viewModel.SelectMataKuliah(selected);
            }
        }

        private void OnKelasSelected(object sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection?.FirstOrDefault() is EditJadwalViewModel.KelasItem selected)
            {
                _viewModel.SelectKelas(selected);
            }
        }

        private void OnDosenSelected(object sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection?.FirstOrDefault() is EditJadwalViewModel.DosenItem selected)
            {
                _viewModel.SelectDosen(selected);
            }
        }

        private void OnHariSelected(object sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection?.FirstOrDefault() is EditJadwalViewModel.HariItem selected)
            {
                _viewModel.SelectHari(selected);
            }
        }

        private void OnWaktuSelected(object sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection?.FirstOrDefault() is EditJadwalViewModel.WaktuItem selected)
            {
                _viewModel.SelectWaktu(selected);
            }
        }

        private void OnRuanganSelected(object sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection?.FirstOrDefault() is EditJadwalViewModel.RuanganItem selected)
            {
                _viewModel.SelectRuangan(selected);
            }
        }
    }
}
