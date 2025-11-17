namespace LoginApp.Api.Models
{
    public class DataMaster
    {
    }

    public class TahunAkademikMaster
    {
        public string TahunAkademik_ID { get; set; }
        public string Tahun { get; set; }
        public string Semester { get; set; }
        public bool IsActive { get; set; }
    }
    public class TahunAkademikUpdateRequest
    {
        public string Tahun { get; set; }
        public string Semester { get; set; }
    }


    public class DosenMaster
    {
        public string NIP { get; set; }
        public string NamaDosen { get; set; }
    }

    public class MataKuliahPraktikumMaster
    {
        public string Kode_MK { get; set; }
        public string NamaMK { get; set; }
        public int SKS { get; set; }
        public string Kategori_ID { get; set; }
    }

    public class KelasMaster
    {
        public string Kelas_ID { get; set; }
        public string NamaKelas { get; set; }
    }

    public class RuanganMaster
    {
        public string Ruangan_ID { get; set; }
        public string NamaRuangan { get; set; }
    }

    public class MataKuliahPeriode
    {
        public string Kode_MK { get; set; }
        public string TahunAkademik_ID { get; set; }
    }

    public class MataKuliahDosen
    {
        public string Kode_MK { get; set; }
        public string TahunAkademik_ID { get; set; }
        public string NIP { get; set; }
    }
}
