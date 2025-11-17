using LoginApp.Api.Data;
using LoginApp.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.TeamFoundation.Common;
using System.Data.SqlClient;

namespace AsistenDosen.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AsistenDosenController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly AppDbContext _context;

        public AsistenDosenController(IConfiguration configuration, AppDbContext context)
        {
            _configuration = configuration;
            _context = context;
        }


        [HttpGet("search")]
        public IActionResult SearchPendaftar(string nama)
        {
            if (string.IsNullOrWhiteSpace(nama))
                return BadRequest(new { StatusCode = 400, Message = "Nama tidak boleh kosong." });

            var resultList = new List<object>();

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            using var cmd = new SqlCommand(@"
                SELECT DISTINCT NIM, Nama, Email
                FROM RekrutmenAsdos
                WHERE Nama LIKE '%' + @Nama + '%'
                ORDER BY Nama;", con);

            cmd.Parameters.AddWithValue("@Nama", nama);

            try
            {
                con.Open();
                using var reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    resultList.Add(new
                    {
                        NIM = reader["NIM"].ToString(),
                        Nama = reader["Nama"].ToString(),
                        Email = reader["Email"].ToString()
                    });
                }

                return Ok(new
                {
                    StatusCode = 200,
                    Message = "✅ Data berhasil diambil.",
                    Data = resultList
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    Message = "⚠️ Terjadi kesalahan saat mengambil data asisten.",
                    Error = ex.Message
                });
            }
        }


        [HttpGet]
        [Route("by-tahun-akademik")]
        public IActionResult GetAsistenDosenByTahunAkademik(string tahunAkademikId)
        {
            if (string.IsNullOrWhiteSpace(tahunAkademikId))
                return BadRequest(new
                {
                    StatusCode = 400,
                    Message = "TahunAkademik_ID wajib diisi."
                });

            var resultList = new List<object>();
            var addedNIMs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string tahunLabel = string.Empty;

            try
            {
                using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
                string query = @"
                    SELECT DISTINCT
                        ta.Semester,
                        ta.Tahun,
                        LTRIM(RTRIM(r.NIM)) AS NIM,
                        r.Nama
                    FROM JadwalAsdos ja
                    INNER JOIN Jadwal j ON ja.Jadwal_ID = j.Jadwal_ID
                    INNER JOIN RekrutmenAsdos r ON ja.NIM = r.NIM
                    INNER JOIN TahunAkademik ta ON j.TahunAkademik_ID = ta.TahunAkademik_ID
                    WHERE ta.TahunAkademik_ID = @TahunAkademikID
                      AND ja.Approve = 1
                    ORDER BY r.Nama";

                using var cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@TahunAkademikID", tahunAkademikId);

                con.Open();
                using var reader = cmd.ExecuteReader();

                int nomor = 1;
                while (reader.Read())
                {
                    if (string.IsNullOrEmpty(tahunLabel))
                        tahunLabel = $"{reader["Semester"]} {reader["Tahun"]}";

                    var nim = reader["NIM"].ToString()?.Trim();
                    if (!string.IsNullOrEmpty(nim) && !addedNIMs.Contains(nim))
                    {
                        resultList.Add(new
                        {
                            Nomor = nomor++,
                            NIM = nim,
                            Nama = reader["Nama"].ToString()
                        });
                        addedNIMs.Add(nim);
                    }
                }

                return Ok(new
                {
                    StatusCode = 200,
                    TahunAkademik = tahunLabel,
                    TotalAsisten = resultList.Count,
                    Data = resultList
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    Message = "Gagal mengambil data Asisten Dosen.",
                    Error = ex.Message
                });
            }
        }



        [HttpGet("akun-by-tahun-akademik")]
        public IActionResult GetAsistenDosenByTahunAkademikAkun(string tahunAkademikId)
        {
            if (string.IsNullOrWhiteSpace(tahunAkademikId))
                return BadRequest(new
                {
                    StatusCode = 400,
                    Message = "TahunAkademik_ID wajib diisi."
                });

            var resultList = new List<object>();

            try
            {
                using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
                string query = @"
                    SELECT 
                        u.User_ID,
                        u.Nama,
                        u.Username,
                        u.Email,
                        ta.Semester,
                        ta.Tahun
                    FROM [User] u
                    CROSS JOIN TahunAkademik ta
                    WHERE u.Role_ID = 2 
                      AND ta.TahunAkademik_ID = @TahunAkademikID
                    ORDER BY u.Nama";

                using var cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@TahunAkademikID", tahunAkademikId);

                con.Open();
                using var reader = cmd.ExecuteReader();

                string tahunLabel = string.Empty;
                int nomor = 1;

                while (reader.Read())
                {
                    if (string.IsNullOrEmpty(tahunLabel))
                        tahunLabel = $"{reader["Semester"]} {reader["Tahun"]}";

                    resultList.Add(new
                    {
                        Nomor = nomor++,
                        User_ID = reader["User_ID"],
                        Nama = reader["Nama"].ToString(),
                        Username = reader["Username"].ToString(),
                        Email = reader["Email"].ToString(),
                        TahunAkademik = tahunLabel
                    });
                }

                return Ok(new
                {
                    StatusCode = 200,
                    TahunAkademik = tahunLabel,
                    TotalAsisten = resultList.Count,
                    Data = resultList
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    Message = "Gagal mengambil data akun Asisten Dosen.",
                    Error = ex.Message
                });
            }
        }



        [HttpGet("approved-jadwal/{nim}")]
        public IActionResult GetApprovedJadwalByNim(string nim, [FromQuery] string? tahunAkademikId = null)
        {
            if (string.IsNullOrEmpty(nim))
            {
                return BadRequest(new
                {
                    StatusCode = 400,
                    Message = "❌ NIM tidak boleh kosong"
                });
            }

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));

            // 🔹 Buat query base
            var query = @"
                SELECT DISTINCT
                    j.Jadwal_ID,
                    mk.Kode_MK,
                    mk.NamaMK,
                    d.NamaDosen,
                    k.NamaKelas,
                    h.NamaHari,
                    w.WaktuMulai,
                    w.WaktuSelesai,
                    r.NamaRuangan,
                    ISNULL(r2.Nama, '-') AS PartnerNama,
                    ISNULL(r2.NIM, '-') AS PartnerNIM
                FROM JadwalAsdos ja
                JOIN Jadwal j ON ja.Jadwal_ID = j.Jadwal_ID
                JOIN MataKuliahPraktikum mk ON j.Kode_MK = mk.Kode_MK
                JOIN Kelas k ON j.Kelas_ID = k.Kelas_ID
                JOIN Hari h ON j.Hari_ID = h.Hari_ID
                JOIN Waktu w ON j.Waktu_ID = w.Waktu_ID
                JOIN TahunAkademik ta ON j.TahunAkademik_ID = ta.TahunAkademik_ID
                JOIN Dosen d ON j.NIP = d.NIP
                JOIN Ruangan r ON j.Ruangan_ID = r.Ruangan_ID
                LEFT JOIN JadwalAsdos ja2 
                    ON ja2.Jadwal_ID = ja.Jadwal_ID 
                    AND ja2.NIM <> ja.NIM 
                    AND ja2.Approve = 1
                LEFT JOIN RekrutmenAsdos r2 ON ja2.NIM = r2.NIM
                WHERE ja.NIM = @NIM 
                  AND ja.Approve = 1
            ";

            // 🔸 Filter berdasarkan tahun akademik
            if (!string.IsNullOrEmpty(tahunAkademikId))
                query += " AND ta.TahunAkademik_ID = @TahunAkademik_ID ";
            else
                query += " AND ta.IsActive = 1 "; // fallback ke tahun aktif

            query += " ORDER BY h.NamaHari, w.WaktuMulai;";

            try
            {
                using var cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@NIM", nim);

                if (!string.IsNullOrEmpty(tahunAkademikId))
                    cmd.Parameters.AddWithValue("@TahunAkademik_ID", tahunAkademikId);

                con.Open();
                using var reader = cmd.ExecuteReader();

                var jadwalList = new List<object>();
                while (reader.Read())
                {
                    var waktuMulai = (TimeSpan)reader["WaktuMulai"];
                    var waktuSelesai = (TimeSpan)reader["WaktuSelesai"];

                    jadwalList.Add(new
                    {
                        Jadwal_ID = reader["Jadwal_ID"],
                        KodeMK = reader["Kode_MK"].ToString(),
                        NamaMK = reader["NamaMK"].ToString(),
                        Dosen = reader["NamaDosen"].ToString(),
                        NamaKelas = reader["NamaKelas"].ToString(),
                        Hari = reader["NamaHari"].ToString(),
                        JamRange = $"{waktuMulai:hh\\:mm} - {waktuSelesai:hh\\:mm}",
                        Ruangan = reader["NamaRuangan"].ToString(),
                        PartnerNIM = reader["PartnerNIM"].ToString(),
                        PartnerNama = reader["PartnerNama"].ToString()
                    });
                }

                return Ok(new
                {
                    StatusCode = 200,
                    Message = jadwalList.Count == 0
                        ? "ℹ️ Tidak ada jadwal approve untuk tahun akademik ini."
                        : "✅ Data jadwal approve berhasil diambil.",
                    Data = jadwalList
                });
            }
            catch (SqlException sqlEx)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    Message = "⚠️ Terjadi kesalahan pada query database.",
                    Error = sqlEx.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    Message = "⚠️ Terjadi kesalahan saat mengambil data jadwal approve.",
                    Error = ex.Message
                });
            }
        }



        [HttpPost("presensi/checkin")]
        public IActionResult CheckIn([FromBody] CheckInRequest request)
        {
            if (request == null || string.IsNullOrEmpty(request.NIM))
                return BadRequest(new { StatusCode = 400, Message = "❌ NIM tidak boleh kosong" });

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            con.Open();
            using var tran = con.BeginTransaction();

            try
            {
                // 1️⃣ Cek apakah NIM ini masih punya presensi belum checkout untuk Jadwal hari ini
                const string checkUnfinishedPresensiQuery = @"
                    SELECT COUNT(*) 
                    FROM PresensiAsisten pa
                    JOIN Pertemuan p ON pa.Pertemuan_ID = p.Pertemuan_ID
                    WHERE pa.NIM = @NIM
                      AND pa.JamKeluar IS NULL
                      AND p.Jadwal_ID = @Jadwal_ID
                      AND CONVERT(date, p.TanggalPertemuan) = CONVERT(date, GETDATE());";

                using (var checkCmd = new SqlCommand(checkUnfinishedPresensiQuery, con, tran))
                {
                    checkCmd.Parameters.AddWithValue("@NIM", request.NIM);
                    checkCmd.Parameters.AddWithValue("@Jadwal_ID", request.Jadwal_ID);

                    int unfinishedCount = (int)checkCmd.ExecuteScalar();
                    if (unfinishedCount > 0)
                    {
                        tran.Rollback();
                        return BadRequest(new { StatusCode = 400, Message = "❌ Kamu masih belum check-out dari pertemuan sebelumnya." });
                    }
                }

                // 2️⃣ Buat pertemuan baru khusus untuk NIM ini
                const string insertPertemuanQuery = @"
                    INSERT INTO Pertemuan (TanggalPertemuan, StatusPertemuan, JamMulai, Jadwal_ID)
                    OUTPUT INSERTED.Pertemuan_ID
                    VALUES (GETDATE(), 'Berlangsung', GETDATE(), @Jadwal_ID);";

                int pertemuanId;
                using (var insertCmd = new SqlCommand(insertPertemuanQuery, con, tran))
                {
                    insertCmd.Parameters.AddWithValue("@Jadwal_ID", request.Jadwal_ID);
                    pertemuanId = Convert.ToInt32(insertCmd.ExecuteScalar());
                }

                // 3️⃣ Insert presensi untuk NIM ini, Partner masih NULL
                const string insertPresensiQuery = @"
                    INSERT INTO PresensiAsisten (Pertemuan_ID, NIM, JamMasuk, StatusHadir, Partner)
                    VALUES (@Pertemuan_ID, @NIM, GETDATE(), 'Hadir', NULL);";

                using (var insertCmd = new SqlCommand(insertPresensiQuery, con, tran))
                {
                    insertCmd.Parameters.AddWithValue("@Pertemuan_ID", pertemuanId);
                    insertCmd.Parameters.AddWithValue("@NIM", request.NIM);
                    insertCmd.ExecuteNonQuery();
                }

                tran.Commit();

                return Ok(new
                {
                    StatusCode = 200,
                    Message = "✅ Check-in berhasil!",
                    Pertemuan_ID = pertemuanId,
                    JamMasuk = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
            catch (Exception ex)
            {
                tran.Rollback();
                return StatusCode(500, new { StatusCode = 500, Message = "⚠️ Gagal check-in", Error = ex.Message });
            }
        }


        [HttpPost("presensi/checkout")]
        public IActionResult CheckOut([FromBody] CheckOutRequest request)
        {
            if (request == null || string.IsNullOrEmpty(request.NIM))
                return BadRequest(new { StatusCode = 400, Message = "❌ NIM tidak boleh kosong." });

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            con.Open();
            using var tran = con.BeginTransaction();

            try
            {
                int? pertemuanId = null;

                // 🔍 Ambil pertemuan terbaru milik NIM yang masih berlangsung (belum checkout)
                const string getPertemuanBerlangsungQuery = @"
                    SELECT TOP 1 p.Pertemuan_ID
                    FROM PresensiAsisten pa
                    JOIN Pertemuan p ON pa.Pertemuan_ID = p.Pertemuan_ID
                    WHERE pa.NIM = @NIM
                      AND p.Jadwal_ID = @Jadwal_ID
                      AND pa.JamKeluar IS NULL
                      AND CONVERT(date, p.TanggalPertemuan) = CONVERT(date, GETDATE())
                    ORDER BY p.JamMulai DESC;";

                using (var cmd = new SqlCommand(getPertemuanBerlangsungQuery, con, tran))
                {
                    cmd.Parameters.AddWithValue("@Jadwal_ID", request.Jadwal_ID);
                    cmd.Parameters.AddWithValue("@NIM", request.NIM);
                    var result = cmd.ExecuteScalar();
                    if (result != null)
                        pertemuanId = Convert.ToInt32(result);
                }

                if (pertemuanId == null)
                {
                    tran.Rollback();
                    return NotFound(new { StatusCode = 404, Message = "⚠️ Tidak ada pertemuan yang berlangsung untuk NIM ini." });
                }

                // 🕓 Update JamKeluar & Partner
                const string updatePresensiQuery = @"
                    UPDATE PresensiAsisten
                    SET JamKeluar = GETDATE(),
                        StatusHadir = 'Hadir',
                        Partner = @Partner
                    WHERE Pertemuan_ID = @Pertemuan_ID AND NIM = @NIM;";

                using (var updateCmd = new SqlCommand(updatePresensiQuery, con, tran))
                {
                    updateCmd.Parameters.AddWithValue("@Pertemuan_ID", pertemuanId);
                    updateCmd.Parameters.AddWithValue("@NIM", request.NIM);
                    updateCmd.Parameters.AddWithValue("@Partner", string.IsNullOrEmpty(request.Partner) ? DBNull.Value : request.Partner);
                    updateCmd.ExecuteNonQuery();
                }

                // 📝 Update Pertemuan (Materi, JamSelesai, Status, dan KeteranganKP)
                const string updatePertemuanQuery = @"
                    UPDATE Pertemuan
                    SET Materi = @Materi,
                        JamSelesai = GETDATE(),
                        StatusPertemuan = 'Selesai',
                        KeteranganKP = @KeteranganKP
                    WHERE Pertemuan_ID = @Pertemuan_ID;";

                using (var updateCmd = new SqlCommand(updatePertemuanQuery, con, tran))
                {
                    updateCmd.Parameters.AddWithValue("@Pertemuan_ID", pertemuanId);
                    updateCmd.Parameters.AddWithValue("@Materi", string.IsNullOrEmpty(request.Materi) ? "-" : request.Materi);
                    updateCmd.Parameters.AddWithValue("@KeteranganKP", string.IsNullOrEmpty(request.KeteranganKP) ? DBNull.Value : request.KeteranganKP);
                    updateCmd.ExecuteNonQuery();
                }

                tran.Commit();

                return Ok(new
                {
                    StatusCode = 200,
                    Message = "✅ Check-out berhasil! Pertemuan selesai dan disimpan.",
                    Pertemuan_ID = pertemuanId,
                    JamKeluar = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    KeteranganKP = request.KeteranganKP
                });
            }
            catch (Exception ex)
            {
                tran.Rollback();
                return StatusCode(500, new { StatusCode = 500, Message = "⚠️ Gagal check-out", Error = ex.Message });
            }
        }



        [HttpGet("presensi/asisten/{nim}")]
        public IActionResult GetPresensiByAsisten(string nim, string tahunAkademikId)
        {
            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            con.Open();

            try
            {
                const string query = @"
            SELECT 
                p.Pertemuan_ID,
                mk.NamaMK,     
                j.Kode_MK,
                k.NamaKelas AS Kelas,
                CASE 
                    WHEN j.Kode_MK LIKE 'SI%' THEN 'SI'
                    WHEN j.Kode_MK LIKE 'TK%' THEN 'TI'
                    ELSE 'Unknown'
                END AS Prodi,
                p.TanggalPertemuan,
                p.JamMulai,
                p.JamSelesai,
                p.Materi,
                p.KeteranganKP,
                pa.Partner,
                ISNULL(p.StatusApprove, 'Pending') AS StatusPertemuan
            FROM PresensiAsisten pa
            JOIN Pertemuan p ON pa.Pertemuan_ID = p.Pertemuan_ID
            JOIN Jadwal j ON p.Jadwal_ID = j.Jadwal_ID
            JOIN Kelas k ON j.Kelas_ID = k.Kelas_ID
            JOIN MataKuliahPraktikum mk ON j.Kode_MK = mk.Kode_MK
            JOIN TahunAkademik ta ON j.TahunAkademik_ID = ta.TahunAkademik_ID
            WHERE pa.NIM = @NIM
              AND ta.TahunAkademik_ID = @TahunAkademikID
            ORDER BY p.JamMulai DESC;";

                using var cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@NIM", nim);
                cmd.Parameters.AddWithValue("@TahunAkademikID", tahunAkademikId);

                using var reader = cmd.ExecuteReader();
                var result = new List<object>();

                while (reader.Read())
                {
                    result.Add(new
                    {
                        Pertemuan_ID = reader["Pertemuan_ID"],
                        NamaMK = reader["NamaMK"],
                        Kelas = reader["Kelas"],
                        Prodi = reader["Prodi"],
                        TanggalPertemuan = reader["TanggalPertemuan"],
                        JamMulai = reader["JamMulai"],
                        JamSelesai = reader["JamSelesai"] == DBNull.Value ? null : reader["JamSelesai"],
                        Materi = reader["Materi"] == DBNull.Value ? null : reader["Materi"],
                        Partner = reader["Partner"] == DBNull.Value ? null : reader["Partner"],
                        KeteranganKP = reader["KeteranganKP"] == DBNull.Value ? null : reader["KeteranganKP"],
                        StatusPertemuan = reader["StatusPertemuan"]
                    });
                }

                return Ok(new
                {
                    StatusCode = 200,
                    Message = "✅ Data presensi berhasil diambil.",
                    Data = result
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    Message = "⚠️ Gagal mengambil data presensi.",
                    Error = ex.Message
                });
            }
        }



        [HttpPut("presensi/approve/{pertemuanId}")]
        public IActionResult UpdateStatusApprove(int pertemuanId, [FromBody] string status)
        {
            if (status != "Approved" && status != "Rejected" && status != "Pending")
                return BadRequest(new { StatusCode = 400, Message = "❌ Status tidak valid." });

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            con.Open();

            const string query = @"
                UPDATE Pertemuan
                SET 
                    StatusApprove = @Status,
                    ApprovedBy = 'Koordinator',
                    ApprovedDate = CASE WHEN @Status = 'Approved' THEN GETDATE() ELSE NULL END
                WHERE Pertemuan_ID = @Pertemuan_ID;";

            using var cmd = new SqlCommand(query, con);
            cmd.Parameters.AddWithValue("@Status", status);
            cmd.Parameters.AddWithValue("@Pertemuan_ID", pertemuanId);

            int result = cmd.ExecuteNonQuery();

            if (result > 0)
            {
                return Ok(new
                {
                    StatusCode = 200,
                    Message = $"✅ Status berhasil diubah menjadi {status}.",
                    Pertemuan_ID = pertemuanId
                });
            }
            else
            {
                return NotFound(new
                {
                    StatusCode = 404,
                    Message = "❌ Pertemuan tidak ditemukan."
                });
            }
        }



        [HttpGet("presensi/pending")]
        public IActionResult GetPresensiPending()
        {
            var result = new List<object>();

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            const string query = @"
                SELECT 
                    p.Pertemuan_ID,
                    p.TanggalPertemuan,
                    p.Materi,
                    p.StatusApprove,
                    mk.NamaMK,
                    d.NamaDosen,
                    k.NamaKelas
                FROM Pertemuan p
                JOIN Jadwal j ON p.Jadwal_ID = j.Jadwal_ID
                JOIN MataKuliahPraktikum mk ON j.Kode_MK = mk.Kode_MK
                JOIN Dosen d ON j.NIP = d.NIP
                JOIN Kelas k ON j.Kelas_ID = k.Kelas_ID
                WHERE p.StatusApprove = 'Pending'
                ORDER BY p.TanggalPertemuan DESC";

            try
            {
                con.Open();
                using var cmd = new SqlCommand(query, con);
                using var reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    result.Add(new
                    {
                        Pertemuan_ID = reader["Pertemuan_ID"],
                        TanggalPertemuan = reader["TanggalPertemuan"],
                        Materi = reader["Materi"],
                        StatusApprove = reader["StatusApprove"],
                        MataKuliah = reader["NamaMK"],
                        Dosen = reader["NamaDosen"],
                        Kelas = reader["NamaKelas"]
                    });
                }

                return Ok(new
                {
                    StatusCode = 200,
                    StatusMessage = "✅ Data presensi yang belum di-approve berhasil diambil.",
                    TotalPending = result.Count,
                    Data = result
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    StatusMessage = "⚠️ Terjadi kesalahan saat mengambil data presensi pending.",
                    Error = ex.Message
                });
            }
        }


        [HttpGet("presensi/rekap/asisten/{nim}")]
        public IActionResult GetRekapPresensiByAsisten(string nim, string tahunAkademikId)
        {
            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            con.Open();

            try
            {
                const string query = @"
            SELECT 
                j.Kode_MK,
                mk.NamaMK,
                k.NamaKelas AS Kelas,
                CASE 
                    WHEN j.Kode_MK LIKE 'SI%' THEN 'SI'
                    WHEN j.Kode_MK LIKE 'TK%' THEN 'TI'
                    ELSE 'Unknown'
                END AS Prodi,
                p.TanggalPertemuan,
                p.JamMulai,
                p.JamSelesai,
                p.Materi,
                pa.Partner,
                p.KeteranganKP
            FROM PresensiAsisten pa
            JOIN Pertemuan p ON pa.Pertemuan_ID = p.Pertemuan_ID
            JOIN Jadwal j ON p.Jadwal_ID = j.Jadwal_ID
            JOIN Kelas k ON j.Kelas_ID = k.Kelas_ID
            JOIN MataKuliahPraktikum mk ON j.Kode_MK = mk.Kode_MK
            JOIN TahunAkademik ta ON j.TahunAkademik_ID = ta.TahunAkademik_ID
            WHERE pa.NIM = @NIM
              AND p.StatusApprove = 'Approved'
              AND ta.TahunAkademik_ID = @TahunAkademikID
            ORDER BY j.Kode_MK, p.TanggalPertemuan DESC;";

                using var cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@NIM", nim);
                cmd.Parameters.AddWithValue("@TahunAkademikID", tahunAkademikId);

                using var reader = cmd.ExecuteReader();
                var result = new List<object>();

                while (reader.Read())
                {
                    result.Add(new
                    {
                        KodeMK = reader["Kode_MK"],
                        NamaMK = reader["NamaMK"],
                        Kelas = reader["Kelas"],
                        Prodi = reader["Prodi"],
                        TanggalPertemuan = reader["TanggalPertemuan"],
                        JamMulai = reader["JamMulai"],
                        JamSelesai = reader["JamSelesai"],
                        Materi = reader["Materi"],
                        Partner = reader["Partner"],
                        KeteranganKP = reader["KeteranganKP"] == DBNull.Value ? null : reader["KeteranganKP"]
                    });
                }

                return Ok(new
                {
                    StatusCode = 200,
                    Message = "✅ Data rekap presensi asisten berhasil diambil (Approved saja).",
                    Data = result
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    Message = "⚠️ Gagal mengambil data rekap presensi.",
                    Error = ex.Message
                });
            }
        }


        /*Tampilan untuk HomePage all*/
        [HttpGet("dashboard/statistik")]
        public IActionResult GetDashboardStats()
        {
            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            con.Open();

            // Ambil TahunAkademik yang aktif
            string activeTahunId;
            using (var cmd = new SqlCommand("SELECT TOP 1 TahunAkademik_ID FROM TahunAkademik WHERE IsActive = 1", con))
            {
                activeTahunId = cmd.ExecuteScalar()?.ToString();
                if (string.IsNullOrEmpty(activeTahunId))
                    return BadRequest(new { StatusCode = 400, Message = "Tidak ada tahun akademik aktif." });
            }

            var stats = new
            {
                TotalAsisten = 0,
                TotalMataKuliah = 0,
                TotalPending = 0,
                TotalPresensiHariIni = 0
            };

            // Total Asisten di tahun akademik aktif (sudah approve)
            using (var cmd = new SqlCommand(@"
                SELECT COUNT(DISTINCT ja.NIM)
                FROM JadwalAsdos ja
                JOIN Jadwal j ON ja.Jadwal_ID = j.Jadwal_ID
                WHERE j.TahunAkademik_ID = @TahunAkademikID AND ja.Approve = 1", con))
            {
                cmd.Parameters.AddWithValue("@TahunAkademikID", activeTahunId);
                stats = stats with { TotalAsisten = (int)cmd.ExecuteScalar() };
            }

            // Total Mata Kuliah di tahun akademik aktif
            using (var cmd = new SqlCommand(@"
                SELECT COUNT(DISTINCT j.Kode_MK)
                FROM Jadwal j
                WHERE j.TahunAkademik_ID = @TahunAkademikID", con))
            {
                cmd.Parameters.AddWithValue("@TahunAkademikID", activeTahunId);
                stats = stats with { TotalMataKuliah = (int)cmd.ExecuteScalar() };
            }

            // Total Pending
            using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Pertemuan WHERE StatusApprove = 'Pending'", con))
                stats = stats with { TotalPending = (int)cmd.ExecuteScalar() };

            // 🔹 Total Presensi Hari Ini
            using (var cmd = new SqlCommand(@"
                SELECT COUNT(*) 
                FROM Pertemuan 
                WHERE StatusApprove = 'Approved'
                  AND CAST(TanggalPertemuan AS DATE) = CAST(GETDATE() AS DATE)", con)) { stats = stats with { TotalPresensiHariIni = (int)cmd.ExecuteScalar() }; }


            return Ok(new
            {
                StatusCode = 200,
                Message = "Statistik dashboard berhasil diambil",
                Data = stats
            });
        }


        [HttpGet("aktivitas-hari-ini")]
        public IActionResult GetAktivitasHariIni()
        {
            var aktivitasList = new List<object>();
            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));

            try
            {
                con.Open();
                var today = DateTime.Today; // tanggal hari ini (00:00:00)
                var tomorrow = today.AddDays(1); // untuk batas atas

                // 1️⃣ Presensi pending hari ini (pakai JamMasuk, bukan tanggal pertemuan)
                var todayDateOnly = DateTime.Today;

                using (var cmd = new SqlCommand(@"
                    SELECT 
                        p.Pertemuan_ID,
                        p.TanggalPertemuan,
                        mk.NamaMK,
                        d.NamaDosen,
                        ISNULL(a.Nama, '-') AS NamaAsisten
                    FROM Pertemuan p
                    JOIN Jadwal j ON p.Jadwal_ID = j.Jadwal_ID
                    JOIN MataKuliahPraktikum mk ON j.Kode_MK = mk.Kode_MK
                    JOIN Dosen d ON j.NIP = d.NIP
                    LEFT JOIN (
                        SELECT DISTINCT Pertemuan_ID, NIM 
                        FROM PresensiAsisten
                    ) pa ON p.Pertemuan_ID = pa.Pertemuan_ID
                    LEFT JOIN RekrutmenAsdos a ON pa.NIM = a.NIM
                    WHERE 
                        p.StatusApprove = 'Pending'
                        AND CAST(p.TanggalPertemuan AS DATE) = @TodayDate
                    GROUP BY 
                        p.Pertemuan_ID, p.TanggalPertemuan, mk.NamaMK, d.NamaDosen, a.Nama
                    ORDER BY 
                        p.TanggalPertemuan DESC", con))
                {
                    cmd.Parameters.AddWithValue("@TodayDate", todayDateOnly);

                    using var reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        aktivitasList.Add(new
                        {
                            Tanggal = Convert.ToDateTime(reader["TanggalPertemuan"]),
                            Deskripsi = $"Presensi {reader["NamaMK"]} ({reader["NamaDosen"]}) oleh {reader["NamaAsisten"]} masih menunggu approval."
                        });
                    }
                }




                // 2️⃣ Mahasiswa mendaftar jadi asisten hari ini
                using (var cmd = new SqlCommand(@"
                    SELECT Nama, Prodi, TanggalDaftar
                    FROM RekrutmenAsdos
                    WHERE TanggalDaftar >= @Today AND TanggalDaftar < @Tomorrow
                    ORDER BY TanggalDaftar DESC", con))
                {
                    cmd.Parameters.AddWithValue("@Today", today);
                    cmd.Parameters.AddWithValue("@Tomorrow", tomorrow);

                    using var reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        aktivitasList.Add(new
                        {
                            Tanggal = Convert.ToDateTime(reader["TanggalDaftar"]),
                            Deskripsi = $"{reader["Nama"]} dari {reader["Prodi"]} mendaftar menjadi asisten dosen."
                        });
                    }
                }

                //3 Permintaan lupa password hari ini
                using (var cmd = new SqlCommand(@"
                    SELECT Nama, Username, Email, RequestForgotPasswordAt
                    FROM [User]
                    WHERE RequestForgotPasswordAt IS NOT NULL
                      AND RequestForgotPasswordAt >= @Today AND RequestForgotPasswordAt < @Tomorrow
                    ORDER BY RequestForgotPasswordAt DESC", con))
                {
                    cmd.Parameters.AddWithValue("@Today", today);
                    cmd.Parameters.AddWithValue("@Tomorrow", tomorrow);

                    using var reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        aktivitasList.Add(new
                        {
                            Tanggal = Convert.ToDateTime(reader["RequestForgotPasswordAt"]),
                            Deskripsi = $"Pengguna {reader["Nama"]} ({reader["Username"]}) mengajukan permintaan lupa password."
                        });
                    }
                }

                var result = aktivitasList
                    .OrderByDescending(x => ((DateTime)x.GetType().GetProperty("Tanggal")!.GetValue(x)))
                    .Take(10)
                    .ToList();

                return Ok(new
                {
                    StatusCode = 200,
                    StatusMessage = "✅ Aktivitas hari ini berhasil diambil.",
                    Total = result.Count,
                    Data = result
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    StatusMessage = "⚠️ Gagal mengambil aktivitas hari ini.",
                    Error = ex.Message
                });
            }
        }



        [HttpGet("singkat/hari-ini")]
        public IActionResult GetJadwalSingkatHariIni()
        {
            var result = new List<object>();
            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));

            // Ambil nama hari dari DateTime (pakai format Indonesia)
            var hariIni = DateTime.Now.ToString("dddd", new System.Globalization.CultureInfo("id-ID"));

            // Ambil TahunAkademik yang aktif
            string tahunAkademikAktif;
            using (var cmdTA = new SqlCommand("SELECT TOP 1 TahunAkademik_ID FROM TahunAkademik WHERE IsActive = 1", con))
            {
                con.Open();
                tahunAkademikAktif = cmdTA.ExecuteScalar()?.ToString();
                con.Close();

                if (string.IsNullOrEmpty(tahunAkademikAktif))
                    return BadRequest(new { StatusCode = 400, Message = "Tidak ada tahun akademik aktif." });
            }

            using var cmd = new SqlCommand(@"
                SELECT 
                    mk.NamaMK,
                    k.NamaKelas,
                    h.NamaHari,
                    w.WaktuMulai,
                    w.WaktuSelesai,
                    ISNULL(a.Asisten1, '-') AS Asisten1,
                    ISNULL(a.Asisten2, '-') AS Asisten2
                FROM Jadwal j
                JOIN MataKuliahPraktikum mk ON j.Kode_MK = mk.Kode_MK
                JOIN Hari h ON j.Hari_ID = h.Hari_ID
                JOIN Waktu w ON j.Waktu_ID = w.Waktu_ID
                JOIN Kelas k ON j.Kelas_ID = k.Kelas_ID
                JOIN TahunAkademik ta ON j.TahunAkademik_ID = ta.TahunAkademik_ID
                LEFT JOIN (
                    SELECT 
                        ja.Jadwal_ID,
                        MAX(CASE WHEN ja.rn = 1 THEN r.Nama END) AS Asisten1,
                        MAX(CASE WHEN ja.rn = 2 THEN r.Nama END) AS Asisten2
                    FROM (
                        SELECT DISTINCT Jadwal_ID, NIM,
                               ROW_NUMBER() OVER(PARTITION BY Jadwal_ID ORDER BY NIM) AS rn
                        FROM JadwalAsdos
                        WHERE Approve = 1
                    ) ja
                    JOIN RekrutmenAsdos r ON ja.NIM = r.NIM
                    GROUP BY ja.Jadwal_ID
                ) a ON a.Jadwal_ID = j.Jadwal_ID
                WHERE h.NamaHari = @hariIni
                  AND j.TahunAkademik_ID = @TahunAkademikAktif
                ORDER BY w.WaktuMulai ASC;
            ", con);

            cmd.Parameters.AddWithValue("@hariIni", hariIni);
            cmd.Parameters.AddWithValue("@TahunAkademikAktif", tahunAkademikAktif);

            try
            {
                con.Open();
                using var reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    result.Add(new
                    {
                        MataKuliah = reader["NamaMK"].ToString(),
                        Kelas = reader["NamaKelas"].ToString(),
                        Hari = reader["NamaHari"].ToString(),
                        JamMulai = reader["WaktuMulai"].ToString(),
                        JamSelesai = reader["WaktuSelesai"].ToString(),
                        Asisten1 = reader["Asisten1"].ToString(),
                        Asisten2 = reader["Asisten2"].ToString()
                    });
                }

                if (result.Count == 0)
                {
                    return Ok(new
                    {
                        StatusCode = 204,
                        StatusMessage = $"Tidak ada jadwal untuk hari {hariIni} di tahun akademik aktif.",
                        Data = new List<object>()
                    });
                }

                return Ok(new
                {
                    StatusCode = 200,
                    StatusMessage = $"Jadwal singkat untuk hari {hariIni} di tahun akademik aktif ditemukan.",
                    Data = result
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    StatusMessage = "Terjadi kesalahan saat mengambil jadwal singkat",
                    Error = ex.Message
                });
            }
            finally
            {
                con.Close();
            }
        }



        [HttpGet("dashboard/asisten/{nim}")]
        public IActionResult GetDashboardAsisten(string nim)
        {
            if (string.IsNullOrWhiteSpace(nim))
            {
                return BadRequest(new
                {
                    StatusCode = 400,
                    Message = "❌ NIM tidak boleh kosong"
                });
            }

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));

            try
            {
                con.Open();

                string hariIni = DateTime.Now.DayOfWeek switch
                {
                    DayOfWeek.Monday => "Senin",
                    DayOfWeek.Tuesday => "Selasa",
                    DayOfWeek.Wednesday => "Rabu",
                    DayOfWeek.Thursday => "Kamis",
                    DayOfWeek.Friday => "Jumat",
                    DayOfWeek.Saturday => "Sabtu",
                    _ => "Minggu"
                };

                // === 1️⃣ Ambil jadwal hari ini ===
                const string queryJadwalHariIni = @"
                    SELECT DISTINCT 
                        mk.NamaMK, 
                        k.NamaKelas, 
                        w.WaktuMulai, 
                        w.WaktuSelesai
                    FROM JadwalAsdos ja
                    INNER JOIN Jadwal j ON ja.Jadwal_ID = j.Jadwal_ID
                    INNER JOIN Hari h ON j.Hari_ID = h.Hari_ID
                    INNER JOIN TahunAkademik ta ON j.TahunAkademik_ID = ta.TahunAkademik_ID
                    INNER JOIN Waktu w ON j.Waktu_ID = w.Waktu_ID
                    INNER JOIN MataKuliahPraktikum mk ON j.Kode_MK = mk.Kode_MK
                    INNER JOIN Kelas k ON j.Kelas_ID = k.Kelas_ID
                    WHERE ja.NIM = @NIM
                      AND ja.Approve = 1
                      AND ta.IsActive = 1
                      AND h.NamaHari = @HariIni;";

                var jadwalHariIni = new List<string>();
                using (var cmd = new SqlCommand(queryJadwalHariIni, con))
                {
                    cmd.Parameters.AddWithValue("@NIM", nim);
                    cmd.Parameters.AddWithValue("@HariIni", hariIni);

                    using var reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        string namaMK = reader["NamaMK"].ToString();
                        string namaKelas = reader["NamaKelas"].ToString();

                        string jamMulai = reader["WaktuMulai"] is TimeSpan tsMulai
                            ? tsMulai.ToString(@"hh\:mm")
                            : Convert.ToDateTime(reader["WaktuMulai"]).ToString("HH:mm");

                        string jamSelesai = reader["WaktuSelesai"] is TimeSpan tsSelesai
                            ? tsSelesai.ToString(@"hh\:mm")
                            : Convert.ToDateTime(reader["WaktuSelesai"]).ToString("HH:mm");

                        jadwalHariIni.Add($"• {namaMK} kelas {namaKelas} ({jamMulai}–{jamSelesai})");
                    }
                }

                int jumlahJadwalHariIni = jadwalHariIni.Count;
                string reminderHariIni = jumlahJadwalHariIni > 0
                    ? $"Hari ini kamu mengajar:\n{string.Join("\n", jadwalHariIni)}\nJangan lupa hadir tepat waktu!"
                    : "Tidak ada jadwal pertemuan hari ini.";


                // === 2️⃣ Hitung jumlah jadwal aktif (alias pertemuan minggu ini) ===
                const string queryJadwalAktif = @"
                    SELECT COUNT(DISTINCT j.Jadwal_ID)
                    FROM JadwalAsdos ja
                    JOIN Jadwal j ON ja.Jadwal_ID = j.Jadwal_ID
                    JOIN TahunAkademik ta ON j.TahunAkademik_ID = ta.TahunAkademik_ID
                    WHERE ja.NIM = @NIM
                      AND ja.Approve = 1
                      AND ta.IsActive = 1;";

                int jumlahPertemuanMingguIni;
                using (var cmd = new SqlCommand(queryJadwalAktif, con))
                {
                    cmd.Parameters.AddWithValue("@NIM", nim);
                    jumlahPertemuanMingguIni = (int)cmd.ExecuteScalar();
                }

                // === 3️⃣ Ambil status presensi terakhir ===
                const string queryPresensi = @"
                    SELECT TOP 1 pa.JamMasuk, pa.JamKeluar
                    FROM PresensiAsisten pa
                    INNER JOIN Pertemuan p ON pa.Pertemuan_ID = p.Pertemuan_ID
                    WHERE pa.NIM = @NIM
                    ORDER BY p.TanggalPertemuan DESC, pa.JamMasuk DESC;";

                string statusPresensiTerakhir = "Belum Check-in";
                using (var cmd = new SqlCommand(queryPresensi, con))
                {
                    cmd.Parameters.AddWithValue("@NIM", nim);
                    using var reader = cmd.ExecuteReader();

                    if (reader.Read())
                    {
                        var jamMasuk = reader["JamMasuk"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["JamMasuk"]);
                        var jamKeluar = reader["JamKeluar"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["JamKeluar"]);

                        if (jamMasuk == null)
                            statusPresensiTerakhir = "Belum Check-in";
                        else if (jamKeluar == null)
                            statusPresensiTerakhir = "Sudah Check-in, jangan lupa absen selesai.";
                        else
                            statusPresensiTerakhir = "Absensi selesai.";
                    }
                }

                return Ok(new
                {
                    StatusCode = 200,
                    Message = "✅ Dashboard berhasil diambil",
                    Data = new
                    {
                        JumlahJadwalHariIni = jumlahJadwalHariIni,
                        JumlahPertemuanMingguIni = jumlahPertemuanMingguIni,
                        StatusPresensiTerakhir = statusPresensiTerakhir,
                        ReminderHariIni = reminderHariIni
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    Message = "⚠️ Terjadi kesalahan saat mengambil dashboard",
                    Error = ex.Message
                });
            }
        }


        [HttpGet("dashboard-ringkasan/mahasiswa/{username}")]
        public async Task<IActionResult> GetRingkasanMahasiswaByUsername(string username)
        {
            try
            {
                // 1️⃣ Cari user berdasarkan username
                var user = await _context.User
                    .Where(u => u.Username == username)
                    .Select(u => new { u.User_ID, u.Username, u.Email })
                    .FirstOrDefaultAsync();

                if (user == null)
                {
                    return NotFound(new
                    {
                        StatusCode = 404,
                        Message = $"User dengan username '{username}' tidak ditemukan"
                    });
                }

                // 2️⃣ Cari mahasiswa berdasarkan User_ID
                var mahasiswa = await _context.Mahasiswa
                    .Where(m => m.Id == user.User_ID)
                    .Select(m => new { m.NIM })
                    .FirstOrDefaultAsync();

                if (mahasiswa == null)
                {
                    return NotFound(new
                    {
                        StatusCode = 404,
                        Message = $"Mahasiswa untuk username '{username}' tidak ditemukan"
                    });
                }

                string nim = mahasiswa.NIM;

                // 3️⃣ Cek status pendaftaran mahasiswa
                var sudahDaftar = await _context.RekrutmenAsdos
                    .AnyAsync(r => r.NIM == nim);

                string statusPendaftaran = sudahDaftar ? "Sudah Mendaftar" : "Belum Mendaftar";

                // 4️⃣ Hitung jumlah jadwal berdasarkan tahun akademik aktif
                int jumlahJadwal = 0;
                using (var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen")))
                {
                    // Ambil TahunAkademik yang aktif
                    string tahunAkademikAktif;
                    using (var cmdTA = new SqlCommand("SELECT TOP 1 TahunAkademik_ID FROM TahunAkademik WHERE IsActive = 1", con))
                    {
                        await con.OpenAsync();
                        tahunAkademikAktif = (await cmdTA.ExecuteScalarAsync())?.ToString();
                        await con.CloseAsync();

                        if (string.IsNullOrEmpty(tahunAkademikAktif))
                            throw new Exception("Tidak ada tahun akademik aktif.");
                    }

                    // Hitung jumlah jadwal untuk tahun akademik aktif
                    using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Jadwal WHERE TahunAkademik_ID = @TahunAkademikAktif", con))
                    {
                        cmd.Parameters.AddWithValue("@TahunAkademikAktif", tahunAkademikAktif);
                        await con.OpenAsync();
                        jumlahJadwal = (int)await cmd.ExecuteScalarAsync();
                        await con.CloseAsync();
                    }
                }

                // 5️⃣ Hitung jumlah mahasiswa yang sudah daftar rekrutmen
                int jumlahMahasiswaDaftar = await _context.RekrutmenAsdos.CountAsync();

                // 6️⃣ Status rekrutmen aktif
                var rekrutmenAktif = await _context.RekrutmenAsdos
                    .OrderByDescending(r => r.TanggalDaftar)
                    .Select(r => r.TanggalDaftar)
                    .FirstOrDefaultAsync();

                string statusRekrutmen = rekrutmenAktif != default(DateTime) ? "Aktif" : "Tidak Aktif";

                // 7️⃣ Return hasil ringkasan
                var result = new
                {
                    Username = user.Username,
                    Email = user.Email,
                    NIM = nim,
                    StatusPendaftaran = statusPendaftaran,
                    JumlahJadwal = jumlahJadwal,
                    JumlahMahasiswaDaftar = jumlahMahasiswaDaftar,
                    StatusRekrutmen = statusRekrutmen
                };

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    Message = "Terjadi kesalahan saat mengambil data ringkasan mahasiswa",
                    Error = ex.InnerException?.Message ?? ex.Message
                });
            }
        }


    }
}
