using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoginApp.Api.Models
{
    public class Pendaftaran
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Rekrutmen_ID { get; set; }
        public string Nama { get; set; }
        public string NIM { get; set; }
        public string Prodi { get; set; }
        public string Email { get; set; }
        public string Telepon { get; set; }
        public string Pengalaman { get; set; }
        public string TahunAkademik { get; set; }

        // Matkul pilihan
        public List<string> MatkulSI { get; set; } = new();
        public List<string> MatkulTI { get; set; } = new();

        // Upload file
        public string VideoUrl { get; set; }
        public string CVFile { get; set; }
        public string SuratFile { get; set; }
        public string TranskripFile { get; set; }
    }

    public class PendaftaranAsdosRequest
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Rekrutmen_ID { get; set; }
        public string NIM { get; set; }
        public string Nama { get; set; }
        public string Prodi { get; set; }
        public string Email { get; set; }
        public string NomorTelp { get; set; }
        public string PengalamanMengajar { get; set; }
        public string VideoUrl { get; set; }
        public IFormFile CurriculumVitae { get; set; }
        public IFormFile SuratLamaran { get; set; }
        public IFormFile Transkrip { get; set; }
        public string TahunAkademik_ID { get; set; }
        public List<string> MatkulDipilih { get; set; } // berisi Kode_MK
    }

    

    public class RekrutmenAsdos
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Rekrutmen_ID { get; set; }
        public string Nama { get; set; }
        public string NIM { get; set; }
        public string Prodi { get; set; }
        public string Email { get; set; }
        public string NomorTelp { get; set; }
        public string PengalamanMengajar { get; set; }
        public string VideoUrl { get; set; }
        public string CurriculumVitae { get; set; }
        public string SuratLamaran { get; set; }
        public string Transkrip { get; set; }
        public DateTime TanggalDaftar { get; set; }
    }

    public class RekrutmenMatkul
    {
        public int Id { get; set; }
        public int Rekrutmen_ID { get; set; }
        public int MataKuliahId { get; set; }
    }

    public class RekrutmenDetail
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int RekrutmenDetail_ID { get; set; } // primary key auto-increment
        public int Rekrutmen_ID { get; set; }       // FK ke RekrutmenAsdos
        public string Kode_MK { get; set; }         // FK ke MataKuliahPeriode
        public string TahunAkademik_ID { get; set; }
        public string NIM { get; set; }
    }

    public class TahunAkademik
    {
        [Key]
        [Column("TahunAkademik_ID")]
        public string TahunAkademik_ID { get; set; }
        public string Tahun { get; set; }       // Contoh: 2025/2026
        public string Semester { get; set; }    // Ganjil / Genap
        public bool IsActive { get; set; }      // Untuk menandai tahun aktif
    }

    public class TahunAkademikRequest
    {
        public string TahunAkademik_ID { get; set; }
    }



    [Table("MataKuliahPraktikum")] // nama tabel di database
    public class MataKuliahPraktikum
    {
        [Key]
        public string Kode_MK { get; set; }

        public string NamaMK { get; set; }

        public int SKS { get; set; }

        public int Kategori_ID { get; set; }
    }

    public class PilihJadwalRequest
    {
        public string NIM { get; set; }
        public List<int> JadwalIDs { get; set; }
    }

    public class ApproveJadwalRequest
    {
        public string NIM { get; set; }
        public List<int> JadwalIDs { get; set; }
        public bool Approve { get; set; }
    }

}
