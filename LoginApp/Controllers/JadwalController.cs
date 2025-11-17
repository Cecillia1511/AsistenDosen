using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;

namespace LoginApp.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class JadwalController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public JadwalController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public class JadwalRequest
        {
            public int Jadwal_ID { get; set; }
            public string KodeMK { get; set; }
            public string TahunAkademik { get; set; }
            public string Dosen { get; set; }
            public string Hari { get; set; }
            public string Waktu { get; set; }
            public string Ruangan { get; set; }
            public string Kelas { get; set; }
        }


        [HttpPost("Input")]
        public IActionResult InputJadwal([FromBody] JadwalRequest request)
        {
            if (request == null)
            {
                return BadRequest(new
                {
                    StatusCode = 400,
                    StatusMessage = "Request tidak valid"
                });
            }

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));

            using var checkCmd = new SqlCommand(@"
            SELECT COUNT(*) 
            FROM Jadwal
            WHERE Kode_MK = @Kode_MK
              AND TahunAkademik_ID = @TahunAkademik_ID
              AND NIP = @NIP
              AND Hari_ID = @Hari_ID
              AND Waktu_ID = @Waktu_ID
              AND Ruangan_ID = @Ruangan_ID
              AND Kelas_ID = @Kelas_ID", con);

            checkCmd.Parameters.AddWithValue("@Kode_MK", request.KodeMK);
            checkCmd.Parameters.AddWithValue("@TahunAkademik_ID", request.TahunAkademik);
            checkCmd.Parameters.AddWithValue("@NIP", request.Dosen);
            checkCmd.Parameters.AddWithValue("@Hari_ID", request.Hari);
            checkCmd.Parameters.AddWithValue("@Waktu_ID", request.Waktu);
            checkCmd.Parameters.AddWithValue("@Ruangan_ID", request.Ruangan);
            checkCmd.Parameters.AddWithValue("@Kelas_ID", request.Kelas);

            try
            {
                con.Open();

                var exists = (int)checkCmd.ExecuteScalar() > 0;
                if (exists)
                {
                    return Conflict(new
                    {
                        StatusCode = 409,
                        StatusMessage = "Jadwal sudah ada, tidak boleh duplikat."
                    });
                }

                using var cmd = new SqlCommand(@"
                INSERT INTO Jadwal (Kode_MK, TahunAkademik_ID, NIP, Hari_ID, Waktu_ID, Ruangan_ID, Kelas_ID)
                VALUES (@Kode_MK, @TahunAkademik_ID, @NIP, @Hari_ID, @Waktu_ID, @Ruangan_ID, @Kelas_ID)", con);

                cmd.Parameters.AddWithValue("@Kode_MK", request.KodeMK);
                cmd.Parameters.AddWithValue("@TahunAkademik_ID", request.TahunAkademik);
                cmd.Parameters.AddWithValue("@NIP", request.Dosen);
                cmd.Parameters.AddWithValue("@Hari_ID", request.Hari);
                cmd.Parameters.AddWithValue("@Waktu_ID", request.Waktu);
                cmd.Parameters.AddWithValue("@Ruangan_ID", request.Ruangan);
                cmd.Parameters.AddWithValue("@Kelas_ID", request.Kelas);

                int rows = cmd.ExecuteNonQuery();

                return Ok(new
                {
                    StatusCode = 200,
                    StatusMessage = "Jadwal berhasil disimpan",
                    RowsAffected = rows
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    StatusMessage = "Terjadi kesalahan saat menyimpan jadwal",
                    Error = ex.Message
                });
            }
        }


        [HttpGet("{jadwalId}")]
        public IActionResult GetJadwalById(int jadwalId)
        {
            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            using var cmd = new SqlCommand(@"
                SELECT 
                    j.Jadwal_ID,
                    j.Kode_MK,
                    m.NamaMK AS MataKuliah,
                    j.TahunAkademik_ID,
                    t.Tahun AS TahunAkademik,
                    t.Semester,
                    j.NIP,
                    d.NamaDosen AS Dosen,
                    j.Hari_ID,
                    h.NamaHari AS Hari,
                    j.Waktu_ID,
                    w.WaktuMulai,
                    w.WaktuSelesai,
                    j.Ruangan_ID,
                    r.NamaRuangan AS Ruangan,
                    j.Kelas_ID,
                    k.NamaKelas AS Kelas
                FROM Jadwal j
                INNER JOIN MataKuliahPraktikum m ON j.Kode_MK = m.Kode_MK
                INNER JOIN TahunAkademik t ON j.TahunAkademik_ID = t.TahunAkademik_ID
                INNER JOIN Hari h ON j.Hari_ID = h.Hari_ID
                INNER JOIN Waktu w ON j.Waktu_ID = w.Waktu_ID
                INNER JOIN Ruangan r ON j.Ruangan_ID = r.Ruangan_ID
                INNER JOIN Kelas k ON j.Kelas_ID = k.Kelas_ID
                INNER JOIN Dosen d ON j.NIP = d.NIP
                WHERE j.Jadwal_ID = @jadwal_ID", con);

            cmd.Parameters.AddWithValue("@jadwal_ID", jadwalId);

            try
            {
                con.Open();
                using var reader = cmd.ExecuteReader();

                if (reader.Read())
                {
                    var result = new
                    {
                        JadwalID = reader.GetInt32(reader.GetOrdinal("Jadwal_ID")),
                        KodeMK = reader.GetString(reader.GetOrdinal("Kode_MK")),
                        MataKuliah = reader.GetString(reader.GetOrdinal("MataKuliah")),

                        TahunAkademikID = reader.GetString(reader.GetOrdinal("TahunAkademik_ID")),
                        TahunAkademik = reader.GetString(reader.GetOrdinal("TahunAkademik")),
                        Semester = reader.GetString(reader.GetOrdinal("Semester")),

                        NIP = reader.GetString(reader.GetOrdinal("NIP")),
                        Dosen = reader.GetString(reader.GetOrdinal("Dosen")),

                        HariID = reader.GetString(reader.GetOrdinal("Hari_ID")),
                        Hari = reader.GetString(reader.GetOrdinal("Hari")),

                        WaktuID = reader.GetString(reader.GetOrdinal("Waktu_ID")),
                        JamMulai = reader.GetTimeSpan(reader.GetOrdinal("WaktuMulai")).ToString(@"hh\:mm"),
                        JamSelesai = reader.GetTimeSpan(reader.GetOrdinal("WaktuSelesai")).ToString(@"hh\:mm"),

                        RuanganID = reader.GetString(reader.GetOrdinal("Ruangan_ID")),
                        Ruangan = reader.GetString(reader.GetOrdinal("Ruangan")),

                        KelasID = reader.GetString(reader.GetOrdinal("Kelas_ID")),
                        Kelas = reader.GetString(reader.GetOrdinal("Kelas"))
                    };

                    return Ok(result);
                }
                else
                {
                    return NotFound(new
                    {
                        StatusCode = 404,
                        StatusMessage = "Jadwal tidak ditemukan"
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    StatusMessage = "Terjadi kesalahan saat mengambil data jadwal",
                    Error = ex.Message
                });
            }
        }


        [HttpGet("All")]
        public IActionResult GetAllJadwal()
        {
            var result = new List<object>();

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            using var cmd = new SqlCommand(@"
            SELECT 
                j.Jadwal_ID,
                mk.NamaMK,
                mk.SKS,
                ta.Tahun,
                d.NamaDosen,
                h.NamaHari,
                w.WaktuMulai,
                w.WaktuSelesai,
                r.NamaRuangan,
                k.NamaKelas
            FROM Jadwal j
            JOIN MataKuliahPraktikum mk ON j.Kode_MK = mk.Kode_MK
            JOIN TahunAkademik ta ON j.TahunAkademik_ID = ta.TahunAkademik_ID
            JOIN Dosen d ON j.NIP = d.NIP
            JOIN Hari h ON j.Hari_ID = h.Hari_ID
            JOIN Waktu w ON j.Waktu_ID = w.Waktu_ID
            JOIN Ruangan r ON j.Ruangan_ID = r.Ruangan_ID
            JOIN Kelas k ON j.Kelas_ID = k.Kelas_ID
            ", con);

            try
            {
                con.Open();
                using var reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    var jadwal = new
                    {
                        Jadwal_ID = Convert.ToInt32(reader["Jadwal_ID"]),
                        MataKuliah = reader["NamaMK"].ToString(),
                        TahunAkademik = reader["Tahun"].ToString(),
                        Dosen = reader["NamaDosen"].ToString(),
                        Hari = reader["NamaHari"].ToString(),
                        JamMulai = reader["WaktuMulai"].ToString(),
                        JamSelesai = reader["WaktuSelesai"].ToString(),
                        Ruangan = reader["NamaRuangan"].ToString(),
                        Kelas = reader["NamaKelas"].ToString()
                    };

                    result.Add(jadwal);
                }

                return Ok(new
                {
                    StatusCode = 200,
                    StatusMessage = "Data jadwal ditemukan",
                    Data = result
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    StatusMessage = "Terjadi kesalahan saat mengambil data jadwal",
                    Error = ex.Message
                });
            }
        }


        [HttpGet("tahun/{tahunId}/withAsisten")]
        public IActionResult GetByTahunWithAsisten(string tahunId)
        {
            var result = new List<object>();
            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            using var cmd = new SqlCommand(@"
                SELECT 
                    j.Jadwal_ID,
                    ta.Tahun,
                    j.Kode_MK,
                    mk.NamaMK,
                    k.NamaKelas,
                    mk.SKS,
                    j.NIP,
                    d.NamaDosen,
                    h.NamaHari,
                    w.WaktuMulai,
                    w.WaktuSelesai,
                    r.NamaRuangan,
                    ISNULL(a.Asisten1, '-') AS Asisten1,
                    ISNULL(a.Asisten2, '-') AS Asisten2
                FROM Jadwal j
                JOIN MataKuliahPraktikum mk ON j.Kode_MK = mk.Kode_MK
                JOIN TahunAkademik ta ON j.TahunAkademik_ID = ta.TahunAkademik_ID
                JOIN Dosen d ON j.NIP = d.NIP
                JOIN Hari h ON j.Hari_ID = h.Hari_ID
                JOIN Waktu w ON j.Waktu_ID = w.Waktu_ID
                JOIN Ruangan r ON j.Ruangan_ID = r.Ruangan_ID
                JOIN Kelas k ON j.Kelas_ID = k.Kelas_ID
                LEFT JOIN (
                    SELECT 
                        ja.Jadwal_ID,
                        MAX(CASE WHEN ja.rn = 1 THEN r.Nama END) AS Asisten1,
                        MAX(CASE WHEN ja.rn = 2 THEN r.Nama END) AS Asisten2
                    FROM (
                        SELECT 
                            DISTINCT Jadwal_ID, NIM,
                            ROW_NUMBER() OVER(PARTITION BY Jadwal_ID ORDER BY NIM) AS rn
                        FROM JadwalAsdos
                        WHERE Approve = 1
                    ) ja
                    JOIN RekrutmenAsdos r ON ja.NIM = r.NIM
                    GROUP BY ja.Jadwal_ID
                ) a ON a.Jadwal_ID = j.Jadwal_ID
                WHERE j.TahunAkademik_ID = @tahunId
                ORDER BY j.Kode_MK, k.NamaKelas
            ", con);


            cmd.Parameters.AddWithValue("@tahunId", tahunId);

            try
            {
                con.Open();
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    result.Add(new
                    {
                        jadwal_ID = Convert.ToInt32(reader["Jadwal_ID"]),
                        kodeMK = reader["Kode_MK"]?.ToString() ?? "",
                        mataKuliah = reader["NamaMK"]?.ToString() ?? "",
                        tahunAkademik = reader["Tahun"]?.ToString() ?? "",
                        sks = reader["SKS"]?.ToString()?.Trim() ?? "0",
                        nip = reader["NIP"]?.ToString() ?? "",
                        dosen = reader["NamaDosen"]?.ToString() ?? "",
                        hari = reader["NamaHari"]?.ToString() ?? "",
                        jamMulai = reader["WaktuMulai"]?.ToString() ?? "",
                        jamSelesai = reader["WaktuSelesai"]?.ToString() ?? "",
                        ruangan = reader["NamaRuangan"]?.ToString() ?? "",
                        kelas = reader["NamaKelas"]?.ToString() ?? "",
                        asisten1 = reader["Asisten1"]?.ToString() ?? "-",
                        asisten2 = reader["Asisten2"]?.ToString() ?? "-"
                    });
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { StatusMessage = "Error", Error = ex.Message });
            }
        }


        [HttpGet("tahun/{tahunId}")]
        public IActionResult GetByTahun(string tahunId)
        {
            var result = new List<object>();
            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            using var cmd = new SqlCommand(@"
                SELECT j.Jadwal_ID, ta.Tahun, j.Kode_MK, mk.NamaMK, k.NamaKelas, mk.SKS, j.NIP, d.NamaDosen, h.NamaHari,
                       w.WaktuMulai, w.WaktuSelesai, r.NamaRuangan
                FROM Jadwal j
                JOIN MataKuliahPraktikum mk ON j.Kode_MK = mk.Kode_MK
                JOIN TahunAkademik ta ON j.TahunAkademik_ID = ta.TahunAkademik_ID
                JOIN Dosen d ON j.NIP = d.NIP
                JOIN Hari h ON j.Hari_ID = h.Hari_ID
                JOIN Waktu w ON j.Waktu_ID = w.Waktu_ID
                JOIN Ruangan r ON j.Ruangan_ID = r.Ruangan_ID
                JOIN Kelas k ON j.Kelas_ID = k.Kelas_ID
                WHERE j.TahunAkademik_ID = @tahunId
                ORDER BY j.Kode_MK, k.NamaKelas", 
                con);
            cmd.Parameters.AddWithValue("@tahunId", tahunId);

            try
            {
                con.Open();
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    result.Add(new
                    {
                        jadwal_ID = Convert.ToInt32(reader["Jadwal_ID"]), 
                        kodeMK = reader["Kode_MK"]?.ToString() ?? "",  
                        mataKuliah = reader["NamaMK"]?.ToString() ?? "",
                        tahunAkademik = reader["Tahun"]?.ToString() ?? "",
                        sks = reader["SKS"]?.ToString()?.Trim() ?? "0", 
                        nip = reader["NIP"]?.ToString() ?? "",  
                        dosen = reader["NamaDosen"]?.ToString() ?? "",
                        hari = reader["NamaHari"]?.ToString() ?? "", 
                        jamMulai = reader["WaktuMulai"]?.ToString() ?? "",
                        jamSelesai = reader["WaktuSelesai"]?.ToString() ?? "",
                        ruangan = reader["NamaRuangan"]?.ToString() ?? "", 
                        kelas = reader["NamaKelas"]?.ToString() ?? "" 
                    });
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { StatusMessage = "Error", Error = ex.Message });
            }
        }


        [HttpPut("jadwal-update")]
        public IActionResult UpdateJadwal([FromBody] JadwalRequest request)
        {
            if (request == null || request.Jadwal_ID <= 0)
            {
                return BadRequest(new
                {
                    StatusCode = 400,
                    StatusMessage = "Request tidak valid"
                });
            }

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));

            try
            {
                con.Open();

                // 🔍 DEBUG LOG: tampilkan data yang dikirim
                Console.WriteLine("=== [DEBUG UPDATE JADWAL] ===");
                Console.WriteLine($"Jadwal_ID: {request.Jadwal_ID}");
                Console.WriteLine($"KodeMK: {request.KodeMK}");
                Console.WriteLine($"TahunAkademik_ID: {request.TahunAkademik}");
                Console.WriteLine($"NIP: {request.Dosen}");
                Console.WriteLine($"Hari_ID: {request.Hari}");
                Console.WriteLine($"Waktu_ID: {request.Waktu}");
                Console.WriteLine($"Ruangan_ID: {request.Ruangan}");
                Console.WriteLine($"Kelas_ID: {request.Kelas}");
                Console.WriteLine("==============================");

                // 🔎 Pastikan jadwal-nya ada
                using var checkCmd = new SqlCommand("SELECT COUNT(*) FROM Jadwal WHERE Jadwal_ID = @Jadwal_ID", con);
                checkCmd.Parameters.AddWithValue("@Jadwal_ID", request.Jadwal_ID);

                var exists = (int)checkCmd.ExecuteScalar() > 0;
                if (!exists)
                {
                    return NotFound(new { StatusCode = 404, StatusMessage = "Jadwal tidak ditemukan" });
                }

                // ✏️ Update jadwal
                using var updateCmd = new SqlCommand(@"
                    UPDATE Jadwal
                    SET 
                        Kode_MK = @Kode_MK,
                        TahunAkademik_ID = @TahunAkademik_ID,
                        NIP = @NIP,
                        Hari_ID = @Hari_ID,
                        Waktu_ID = @Waktu_ID,
                        Ruangan_ID = @Ruangan_ID,
                        Kelas_ID = @Kelas_ID
                    WHERE Jadwal_ID = @Jadwal_ID", con);

                updateCmd.Parameters.AddWithValue("@Kode_MK", request.KodeMK);
                updateCmd.Parameters.AddWithValue("@TahunAkademik_ID", request.TahunAkademik);
                updateCmd.Parameters.AddWithValue("@NIP", request.Dosen);
                updateCmd.Parameters.AddWithValue("@Hari_ID", request.Hari);
                updateCmd.Parameters.AddWithValue("@Waktu_ID", request.Waktu);
                updateCmd.Parameters.AddWithValue("@Ruangan_ID", request.Ruangan);
                updateCmd.Parameters.AddWithValue("@Kelas_ID", request.Kelas);
                updateCmd.Parameters.AddWithValue("@Jadwal_ID", request.Jadwal_ID);

                int rows = updateCmd.ExecuteNonQuery();

                if (rows > 0)
                {
                    return Ok(new
                    {
                        StatusCode = 200,
                        StatusMessage = "Jadwal berhasil diperbarui",
                        RowsAffected = rows
                    });
                }

                return BadRequest(new
                {
                    StatusCode = 400,
                    StatusMessage = "Tidak ada perubahan yang dilakukan"
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine("❌ [ERROR UPDATE JADWAL] " + ex.Message);

                return StatusCode(500, new
                {
                    StatusCode = 500,
                    StatusMessage = "Terjadi kesalahan saat mengupdate jadwal",
                    Error = ex.Message
                });
            }
        }

        [HttpDelete("delete/{id}")]
        public IActionResult DeleteJadwal(int id)
        {
            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));

            try
            {
                con.Open();

                // 🔍 Cek apakah jadwal-nya ada
                using var checkCmd = new SqlCommand("SELECT COUNT(*) FROM Jadwal WHERE Jadwal_ID = @id", con);
                checkCmd.Parameters.AddWithValue("@id", id);
                int exists = (int)checkCmd.ExecuteScalar();

                if (exists == 0)
                {
                    return NotFound(new
                    {
                        StatusCode = 404,
                        Message = "⚠️ Jadwal tidak ditemukan."
                    });
                }

                // 🗑️ Hapus data jadwal
                using var deleteCmd = new SqlCommand("DELETE FROM Jadwal WHERE Jadwal_ID = @id", con);
                deleteCmd.Parameters.AddWithValue("@id", id);
                int rows = deleteCmd.ExecuteNonQuery();

                if (rows > 0)
                {
                    return Ok(new
                    {
                        StatusCode = 200,
                        Message = "✅ Jadwal berhasil dihapus."
                    });
                }

                return BadRequest(new
                {
                    StatusCode = 400,
                    Message = "❌ Gagal menghapus jadwal."
                });
            }
            catch (SqlException ex)
            {
                // 💥 Jika gagal karena foreign key constraint
                if (ex.Message.Contains("REFERENCE") || ex.Number == 547)
                {
                    return Conflict(new
                    {
                        StatusCode = 409,
                        Message = "⚠️ Jadwal tidak dapat dihapus karena masih digunakan pada tabel lain.",
                        Error = ex.Message
                    });
                }

                // ⚙️ Error lain
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    Message = "❌ Terjadi kesalahan saat menghapus jadwal.",
                    Error = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    Message = "❌ Terjadi kesalahan tidak terduga.",
                    Error = ex.Message
                });
            }
        }



    }
}
