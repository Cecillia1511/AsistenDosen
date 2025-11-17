using AsistenDosen.MAUI.ViewModels;
using System.Text.Json.Serialization;

namespace AsistenDosen.Maui.Models;

public class JadwalOption
{
    public string Id { get; set; }
    public string Label { get; set; }
    public string Tahun { get; set; }
    public string Semester { get; set; }
}

public class JadwalTampil
{
    [JsonPropertyName("jadwal_ID")]
    public int JadwalID { get; set; }

    [JsonPropertyName("semester")]
    public string Semester { get; set; } = "";

    [JsonPropertyName("tahunAkademik")]
    public string TahunAkademik { get; set; } = "";

    [JsonPropertyName("kodeMK")]
    public string KodeMK { get; set; } = "";

    [JsonPropertyName("mataKuliah")]
    public string NamaMK { get; set; } = "";

    [JsonPropertyName("sks")]
    public int SKS { get; set; }

    [JsonPropertyName("kelas")]
    public string Kelas { get; set; } = "";

    [JsonPropertyName("nip")]
    public string NIP { get; set; } = "";

    [JsonPropertyName("dosen")]
    public string NamaDosen { get; set; } = "";

    [JsonPropertyName("hari")]
    public string Hari { get; set; } = "";

    [JsonPropertyName("jamMulai")]
    public string WaktuMulai { get; set; } = "";

    [JsonPropertyName("jamSelesai")]
    public string WaktuSelesai { get; set; } = "";

    [JsonPropertyName("ruangan")]
    public string Ruangan { get; set; } = "";

    [JsonPropertyName("prodi")]
    public string Prodi { get; set; } = "";

    [JsonPropertyName("asisten1")]
    public string Asisten1 { get; set; } = "";

    [JsonPropertyName("asisten2")]
    public string Asisten2 { get; set; } = "";


    // 🔹 Properti turunan (tidak perlu ada di database)
    [JsonIgnore]
    public bool AdaAsisten => !string.IsNullOrWhiteSpace(Asisten1) || !string.IsNullOrWhiteSpace(Asisten2);

    [JsonIgnore]
    public int JumlahAsisten
    {
        get
        {
            int count = 0;
            if (!string.IsNullOrWhiteSpace(Asisten1)) count++;
            if (!string.IsNullOrWhiteSpace(Asisten2)) count++;
            return count;
        }
    }

}


public class JadwalInputModel
{
    public string KodeMK { get; set; }
    public string MataKuliah { get; set; }
    public string Dosen { get; set; }
    public string Hari { get; set; }
    public string Waktu { get; set; }
    public string Ruangan { get; set; }
    public string Kelas { get; set; }
    public string Prodi { get; set; }
    public string TahunAkademik { get; set; }
}


public class TahunAkademikActiveResponse
{
    public string Id { get; set; }
    public string Label { get; set; }
}

public class JadwalResponse
{
    public int StatusCode { get; set; }
    public string Message { get; set; }
    public List<JadwalItem> Data { get; set; }
}

public class NimResponse
{
    public int StatusCode { get; set; }
    public string Message { get; set; }
    public string Nim { get; set; }
}

public class CekJadwalResponse
{
    public int StatusCode { get; set; }
    public string Message { get; set; }
    public List<int> JadwalIDs { get; set; } = new();
}
