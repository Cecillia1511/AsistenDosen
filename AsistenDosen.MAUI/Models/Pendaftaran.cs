using AsistenDosen.MAUI.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using Newtonsoft.Json;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using static AsistenDosen.MAUI.ViewModels.PersetujuanViewModel;

namespace AsistenDosen.MAUI.Models
{
    public partial class PengajuanItem : ObservableObject
    {
        [JsonProperty("jadwal_ID")]
        public int JadwalId { get; set; }
        public string NIM { get; set; }
        public string Nama { get; set; }
        public string NamaMk { get; set; }
        public string NamaKelas { get; set; }
        public string Hari { get; set; }

        [JsonProperty("jamMulai")]
        public string WaktuMulai { get; set; }
        [JsonProperty("jamSelesai")]
        public string WaktuSelesai { get; set; }

        public string JamRange => $"{WaktuMulai} - {WaktuSelesai}";

        // 🔹 Status approve dari database
        private bool _isApproved;
        [JsonProperty("isApproved")] // ini dari API
        public bool IsApproved
        {
            get => _isApproved;
            set
            {
                SetProperty(ref _isApproved, value);
                OnPropertyChanged(nameof(ButtonText));
                OnPropertyChanged(nameof(ButtonColor));
            }
        }

        // 🔹 Button text & color
        public string ButtonText => IsApproved ? "Approved" : "Reject";
        public Color ButtonColor => IsApproved ? Colors.Green : Colors.DarkRed;
    }

    public class TahunAkademikItem
    {
        public string Id { get; set; }
        public string Label { get; set; }
    }

    public class TahunAkademikResponse
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("label")]
        public string Label { get; set; }
        [JsonProperty("statusCode")]
        public int StatusCode { get; set; }

        [JsonProperty("data")]
        public List<TahunAkademikItemData> Data { get; set; }
    }

    public class TahunAkademikItemData
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("tahun")]
        public string Tahun { get; set; }

        [JsonProperty("sks")]
        public string SKS { get; set; }
    }

    public class MatkulItem
    {
        public int Jadwal_ID { get; set; }
        [JsonProperty("kodeMK")]
        public string KodeMK { get; set; }

        [JsonProperty("namaMK")]
        public string NamaMK { get; set; }

        [JsonProperty("sks")]
        public string SKS { get; set; }

        [JsonProperty("tahunAkademik")]
        public string TahunAkademik { get; set; }

        [JsonProperty("semester")]
        public string Semester { get; set; }
        public string NamaKelas { get; set; }
        public string Hari { get; set; }
        public string JamRange { get; set; }

        [JsonProperty("dosen")]
        public string Dosen { get; set; }

        [JsonProperty("ruangan")]
        public string Ruangan { get; set; }

        [JsonProperty("partnerNIM")]
        public string PartnerNIM { get; set; }

        [JsonProperty("partnerNama")]
        public string PartnerNama { get; set; }

        public string PartnerAsisten => string.IsNullOrWhiteSpace(PartnerNama)
            ? "-"
            : $"{PartnerNama} ({PartnerNIM?.Trim()})";
    }

    public class MatkulByTahunResponse
    {
        [JsonProperty("statusCode")]
        public int StatusCode { get; set; }

        [JsonProperty("tahunAkademik")]
        public string TahunAkademik { get; set; }

        [JsonProperty("prodi_SI")]
        public List<MatkulItem> Prodi_SI { get; set; }

        [JsonProperty("prodi_TI")]
        public List<MatkulItem> Prodi_TI { get; set; }
    }

    public class FileOpenRequest
    {
        public PendaftarItem Item { get; set; }
        public string FileType { get; set; }
    }

    public class PilihJadwalRequest
    {
        public string NIM { get; set; }
        public List<int> JadwalIDs { get; set; }
    }

    public class PengajuanResponse
    {
        [JsonProperty("data")]
        public List<PengajuanItem> Data { get; set; }
    }

}
