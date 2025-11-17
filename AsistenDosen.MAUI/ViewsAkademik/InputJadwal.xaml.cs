using AsistenDosen.Maui.Models;
using Microsoft.Maui.Controls;

namespace AsistenDosen.MAUI.ViewsAkademik;

public partial class InputJadwal : ContentPage
{
    private InputJadwalViewModel Vm => BindingContext as InputJadwalViewModel;

    public InputJadwal()
    {
        InitializeComponent();
        BindingContext = new InputJadwalViewModel();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (Vm != null)
            await Vm.LoadDropdownsAsync();
    }

    // Helper method untuk semua dropdown
    private void OnItemSelected(
        SelectionChangedEventArgs e,
        Action<JadwalOption> setSelected,
        Action setDropdownClose,
        CollectionView collectionView)
    {
        if (e.CurrentSelection.FirstOrDefault() is JadwalOption selected)
        {
            setSelected(selected);
            setDropdownClose();

            collectionView.SelectedItem = null;
        }
    }

    private async void OnTahunAkademikSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is JadwalOption selected)
        {
            Vm.SelectedTahunAkademik = selected;
            Vm.IsTahunAkademikDropdownVisible = false;

            // 🔹 Load mata kuliah berdasarkan tahun terpilih
            await Vm.LoadMataKuliahByTahunAsync(selected.Id);
        }
    }

    private void OnMataKuliahSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is JadwalOption selected)
        {
            Vm.SelectedMataKuliah = selected;
            Vm.IsMataKuliahDropdownVisible = false;

            // 🔹 Load dosen berdasarkan MK terpilih
            Vm.LoadDosenByMataKuliah(selected.Id);
        }
    }


    private void OnKelasSelected(object sender, SelectionChangedEventArgs e) =>
        OnItemSelected(e,
            selected => Vm.SelectedKelas = selected,
            () => Vm.IsKelasDropdownVisible = false,
            (CollectionView)sender);

    private void OnDosenSelected(object sender, SelectionChangedEventArgs e) =>
        OnItemSelected(e,
            selected => Vm.SelectedDosen = selected,
            () => Vm.IsDosenDropdownVisible = false,
            (CollectionView)sender);

    private void OnHariSelected(object sender, SelectionChangedEventArgs e) =>
        OnItemSelected(e,
            selected => Vm.SelectedHari = selected,
            () => Vm.IsHariDropdownVisible = false,
            (CollectionView)sender);

    private void OnWaktuSelected(object sender, SelectionChangedEventArgs e) =>
        OnItemSelected(e,
            selected => Vm.SelectedWaktu = selected,
            () => Vm.IsWaktuDropdownVisible = false,
            (CollectionView)sender);

    private void OnRuanganSelected(object sender, SelectionChangedEventArgs e) =>
        OnItemSelected(e,
            selected => Vm.SelectedRuangan = selected,
            () => Vm.IsRuanganDropdownVisible = false,
            (CollectionView)sender);

}