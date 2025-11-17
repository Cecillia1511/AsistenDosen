using LoginApp.Api.Data;
using LoginApp.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data.SqlClient;

namespace LoginApp.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PendaftaranController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _env;
        private readonly AppDbContext _context;

        public PendaftaranController(IWebHostEnvironment env, AppDbContext context, IConfiguration configuration)
        {
            _env = env;
            _context = context;
            _configuration = configuration;
        }


        [HttpPost("daftar")]
        public async Task<IActionResult> Daftar([FromForm] PendaftaranAsdosRequest request)
        {
            try
            {
                // Simpan file
                string cvPath = await SaveFile(request.CurriculumVitae, "cv");
                string suratPath = await SaveFile(request.SuratLamaran, "surat");
                string transkripPath = await SaveFile(request.Transkrip, "transkrip");

                // 2Buat objek RekrutmenAsdos
                var rekrutmen = new RekrutmenAsdos
                {
                    Rekrutmen_ID = 0, // akan di-generate oleh DB   
                    Nama = request.Nama,
                    NIM = request.NIM,
                    Prodi = request.Prodi,
                    Email = request.Email,
                    NomorTelp = request.NomorTelp,
                    PengalamanMengajar = request.PengalamanMengajar,
                    VideoUrl = request.VideoUrl,
                    CurriculumVitae = cvPath,
                    SuratLamaran = suratPath,
                    Transkrip = transkripPath,
                    TanggalDaftar = DateTime.Now
                };

                // Transaction untuk simpan Rekrutmen + Detail
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    _context.RekrutmenAsdos.Add(rekrutmen);
                    await _context.SaveChangesAsync();

                    if (request.MatkulDipilih != null && request.MatkulDipilih.Count > 0)
                    {
                        foreach (var kodeMK in request.MatkulDipilih)
                        {
                            _context.RekrutmenDetail.Add(new RekrutmenDetail
                            {
                                Rekrutmen_ID = rekrutmen.Rekrutmen_ID,
                                NIM = rekrutmen.NIM,
                                TahunAkademik_ID = request.TahunAkademik_ID,
                                Kode_MK = kodeMK
                            });
                        }
                        await _context.SaveChangesAsync();
                    }

                    await transaction.CommitAsync();
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }

                // Return response
                return Ok(new
                {
                    StatusCode = 200,
                    Message = "Pendaftaran berhasil!",
                    Rekrutmen_ID = rekrutmen.Rekrutmen_ID
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    StatusCode = 500,
                    Message = "Terjadi kesalahan saat mendaftar",
                    error = ex.InnerException?.Message ?? ex.Message
                });
            }
        }


        private async Task<string> SaveFile(IFormFile file, string folderName)
        {
            if (file == null || file.Length == 0) return null;

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", folderName);
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            var fileName = $"{Guid.NewGuid()}_{file.FileName}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // return path relatif agar bisa disimpan di DB
            return $"/uploads/{folderName}/{fileName}";
        }


        [HttpPost("set-tahun-akademik")]
        public async Task<IActionResult> SetTahunAkademik([FromBody] TahunAkademikRequest req)
        {
            var tahun = await _context.TahunAkademik.FindAsync(req.TahunAkademik_ID);
            if (tahun == null)
                return NotFound("Tahun akademik tidak ditemukan");

            // reset semua ke false
            foreach (var t in _context.TahunAkademik)
                t.IsActive = false;

            // set yang dipilih jadi aktif
            tahun.IsActive = true;
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Tahun akademik berhasil diset", TahunAkademik = tahun });
        }


        [HttpGet("tahun-akademik-active")]
        public async Task<IActionResult> GetActiveTahunAkademik()
        {
            var active = await _context.TahunAkademik
                .Where(t => t.IsActive == true)
                .Select(t => new {
                    Id = t.TahunAkademik_ID,
                    Label = t.Tahun + " - " + t.Semester
                })
                .FirstOrDefaultAsync();

            if (active == null)
                return NotFound(new { Message = "Belum ada tahun akademik aktif" });

            return Ok(active);
        }


        [HttpGet("tahun-akademik")]
        public IActionResult GetTahunAkademik()
        {
            var result = new List<object>();

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            using var cmd = new SqlCommand(@"
                SELECT TahunAkademik_ID, Tahun, Semester
                FROM TahunAkademik", con);

            try
            {
                con.Open();
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    result.Add(new
                    {
                        Id = reader["TahunAkademik_ID"].ToString(),
                        Tahun = reader["Tahun"].ToString(),
                        SKS = reader["Semester"].ToString()
                    });
                }

                return Ok(new
                {
                    StatusCode = 200,
                    Data = result
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    Message = "Gagal mengambil Tahun Akademik",
                    Error = ex.Message
                });
            }
        }


        [HttpGet("tahun/{tahunId}")]
        public IActionResult GetMatkulByTahun(string tahunId)
        {
            var resultSI = new List<object>();
            var resultTI = new List<object>();

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            using var cmd = new SqlCommand(@"
                SELECT DISTINCT 
                    mp.Kode_MK, 
                    mp.NamaMK, 
                    mp.SKS, 
                    ta.Tahun, 
                    ta.Semester
                FROM MataKuliahPraktikum mp
                JOIN MataKuliahPeriode mper ON mp.Kode_MK = mper.Kode_MK
                JOIN TahunAkademik ta ON mper.TahunAkademik_ID = ta.TahunAkademik_ID
                WHERE mper.TahunAkademik_ID = @tahunId
                ORDER BY mp.Kode_MK", con);

            cmd.Parameters.AddWithValue("@tahunId", tahunId);

            try
            {
                con.Open();
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    var kodeMK = reader["Kode_MK"].ToString();
                    var matkul = new
                    {
                        kodeMK = kodeMK,
                        namaMK = reader["NamaMK"]?.ToString() ?? "",
                        sks = reader["SKS"]?.ToString()?.Trim() ?? "0",
                        tahunAkademik = reader["Tahun"]?.ToString() ?? "",
                        semester = reader["Semester"]?.ToString() ?? ""
                    };

                    if (kodeMK.StartsWith("SI"))
                        resultSI.Add(matkul);
                    else if (kodeMK.StartsWith("TK"))
                        resultTI.Add(matkul);
                }

                return Ok(new
                {
                    StatusCode = 200,
                    TahunAkademik = tahunId,
                    Prodi_SI = resultSI,
                    Prodi_TI = resultTI
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    StatusMessage = "Terjadi kesalahan saat mengambil data mata kuliah",
                    Error = ex.Message
                });
            }
        }


        [HttpGet("jadwal-mahasiswa/{nim}/{tahunId}")]
        public IActionResult GetJadwalMahasiswa(string nim, string tahunId)
        {
            var result = new List<object>();

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            using var cmd = new SqlCommand(@"
                SELECT 
                j.Jadwal_ID,
                j.Kode_MK,
                mk.NamaMK,
                mk.SKS,
                k.NamaKelas,
                h.NamaHari,
                w.WaktuMulai,
                w.WaktuSelesai
                    FROM Jadwal j
                    JOIN MataKuliahPraktikum mk ON j.Kode_MK = mk.Kode_MK
                    JOIN Kelas k ON j.Kelas_ID = k.Kelas_ID
                    JOIN Hari h ON j.Hari_ID = h.Hari_ID
                    JOIN Waktu w ON j.Waktu_ID = w.Waktu_ID
                    WHERE j.TahunAkademik_ID = @tahunId
                        AND j.Kode_MK IN (
                      SELECT rd.Kode_MK
                      FROM RekrutmenDetail rd
                      WHERE rd.NIM = @nim AND rd.TahunAkademik_ID = @tahunId
                  )
                ORDER BY j.Kode_MK, k.NamaKelas", con);

            cmd.Parameters.AddWithValue("@nim", nim);
            cmd.Parameters.AddWithValue("@tahunId", tahunId);

            try
            {
                con.Open();
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    result.Add(new
                    {
                        Jadwal_ID = Convert.ToInt32(reader["Jadwal_ID"]),
                        KodeMK = reader["Kode_MK"]?.ToString() ?? "",
                        NamaMK = reader["NamaMK"]?.ToString() ?? "",
                        SKS = reader["SKS"]?.ToString()?.Trim() ?? "0",
                        NamaKelas = reader["NamaKelas"]?.ToString() ?? "",
                        NamaHari = reader["NamaHari"]?.ToString() ?? "",
                        WaktuMulai = reader["WaktuMulai"]?.ToString() ?? "",
                        WaktuSelesai = reader["WaktuSelesai"]?.ToString() ?? ""
                    });
                }

                return Ok(new
                {
                    StatusCode = 200,
                    Message = "Data jadwal mahasiswa ditemukan",
                    Data = result
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    Message = "Terjadi kesalahan saat mengambil data jadwal mahasiswa",
                    Error = ex.Message
                });
            }
        }


        [HttpGet("matkul-dipilih/{nim}")]
        public IActionResult GetMatkulDipilih(string nim)
        {
            if (string.IsNullOrEmpty(nim))
            {
                return BadRequest(new
                {
                    StatusCode = 400,
                    Message = "NIM tidak boleh kosong"
                });
            }

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            using var cmd = new SqlCommand();
            cmd.Connection = con;

            try
            {
                con.Open();
                cmd.CommandText = @"
                    SELECT 
                        ja.Jadwal_ID,
                        mk.Kode_MK,
                        mk.NamaMK,
                        k.NamaKelas,
                        h.NamaHari,
                        w.WaktuMulai,
                        w.WaktuSelesai
                    FROM JadwalAsdos ja
                    INNER JOIN Jadwal j ON ja.Jadwal_ID = j.Jadwal_ID
                    INNER JOIN MataKuliahPraktikum mk ON j.Kode_MK = mk.Kode_MK
                    INNER JOIN Hari h ON j.Hari_ID = h.Hari_ID
                    INNER JOIN Kelas k ON j.Kelas_ID = k.Kelas_ID
                    INNER JOIN Waktu w ON j.Waktu_ID = w.Waktu_ID
                    WHERE ja.NIM = @NIM
                    ORDER BY mk.NamaMK";

                cmd.Parameters.AddWithValue("@NIM", nim);

                using var reader = cmd.ExecuteReader();

                var list = new List<object>();
                while (reader.Read())
                {
                    list.Add(new
                    {
                        JadwalID = reader["Jadwal_ID"],
                        KodeMK = reader["Kode_MK"],
                        NamaMK = reader["NamaMK"],
                        Kelas = reader["NamaKelas"],
                        Hari = reader["NamaHari"],
                        JamMulai = reader["WaktuMulai"],
                        JamSelesai = reader["WaktuSelesai"]
                    });
                }

                return Ok(new
                {
                    StatusCode = 200,
                    Message = "Daftar mata kuliah yang telah dipilih berhasil dimuat",
                    Data = list
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    Message = "Terjadi kesalahan saat mengambil data",
                    Error = ex.Message
                });
            }
        }


        [HttpPost("pilih-jadwal")]
        public IActionResult PilihJadwal([FromBody] PilihJadwalRequest request)
        {
            if (request == null || request.JadwalIDs == null || !request.JadwalIDs.Any())
            {
                return BadRequest(new
                {
                    StatusCode = 400,
                    Message = "Data tidak valid"
                });
            }

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            using var cmd = new SqlCommand();
            cmd.Connection = con;

            try
            {
                con.Open();

                foreach (var jadwalId in request.JadwalIDs)
                {
                    // cek apakah data sudah ada sebelumnya
                    cmd.CommandText = @"
                        IF NOT EXISTS (
                            SELECT 1 FROM JadwalAsdos WHERE Jadwal_ID = @JadwalID AND NIM = @NIM
                        )
                        INSERT INTO JadwalAsdos (Jadwal_ID, NIM, Approve)
                        VALUES (@JadwalID, @NIM, 0)";

                    cmd.Parameters.Clear();
                    cmd.Parameters.AddWithValue("@JadwalID", jadwalId);
                    cmd.Parameters.AddWithValue("@NIM", request.NIM);

                    cmd.ExecuteNonQuery();
                }

                return Ok(new
                {
                    StatusCode = 200,
                    Message = "Pilihan jadwal berhasil disimpan"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    Message = "Terjadi kesalahan saat menyimpan pilihan jadwal",
                    Error = ex.Message
                });
            }
        }


        [HttpGet("cek-jadwal/{nim}")]
        public IActionResult CekJadwal(string nim)
        {
            if (string.IsNullOrEmpty(nim))
            {
                return BadRequest(new
                {
                    StatusCode = 400,
                    Message = "NIM tidak boleh kosong"
                });
            }

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            using var cmd = new SqlCommand(@"
                    SELECT Jadwal_ID 
                    FROM JadwalAsdos 
                    WHERE NIM = @NIM", con);

            cmd.Parameters.AddWithValue("@NIM", nim);

            try
            {
                con.Open();
                var reader = cmd.ExecuteReader();
                var existingJadwal = new List<int>();

                while (reader.Read())
                {
                    existingJadwal.Add(Convert.ToInt32(reader["Jadwal_ID"]));
                }

                return Ok(new
                {
                    StatusCode = 200,
                    Message = "Data jadwal yang sudah pernah dipilih berhasil diambil",
                    JadwalIDs = existingJadwal
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    Message = "Terjadi kesalahan saat memeriksa jadwal",
                    Error = ex.Message
                });
            }
        }



        [HttpPost("approve-jadwal")]
        public IActionResult ApproveJadwal([FromBody] ApproveJadwalRequest request)
        {
            if (request == null || request.JadwalIDs == null || !request.JadwalIDs.Any() || string.IsNullOrEmpty(request.NIM))
            {
                return BadRequest(new
                {
                    StatusCode = 400,
                    Message = "Data tidak valid"
                });
            }

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            con.Open();

            var approvedList = new List<object>();

            try
            {
                foreach (var jadwalId in request.JadwalIDs)
                {
                    // 🔹 Ambil detail jadwal yang sedang diproses
                    var detailCmd = new SqlCommand(@"
                        SELECT 
                            j.Jadwal_ID,
                            mk.NamaMK,
                            k.NamaKelas,
                            h.NamaHari,
                            w.WaktuMulai,
                            w.WaktuSelesai
                        FROM Jadwal j
                        JOIN MataKuliahPraktikum mk ON j.Kode_MK = mk.Kode_MK
                        JOIN Kelas k ON j.Kelas_ID = k.Kelas_ID
                        JOIN Hari h ON j.Hari_ID = h.Hari_ID
                        JOIN Waktu w ON j.Waktu_ID = w.Waktu_ID
                        WHERE j.Jadwal_ID = @JadwalID", con);

                    detailCmd.Parameters.AddWithValue("@JadwalID", jadwalId);

                    using var reader = detailCmd.ExecuteReader();
                    if (!reader.Read()) continue;

                    string namaMK = reader["NamaMK"].ToString();
                    string namaKelas = reader["NamaKelas"].ToString();
                    string hari = reader["NamaHari"].ToString();
                    TimeSpan mulai = (TimeSpan)reader["WaktuMulai"];
                    TimeSpan selesai = (TimeSpan)reader["WaktuSelesai"];
                    reader.Close();

                    // 🔹 Kalau mau unapprove, langsung update tanpa cek bentrok
                    if (!request.Approve)
                    {
                        var unapproveCmd = new SqlCommand(@"
                            UPDATE JadwalAsdos
                            SET Approve = 0
                            WHERE Jadwal_ID = @JadwalID AND NIM = @NIM", con);

                        unapproveCmd.Parameters.AddWithValue("@JadwalID", jadwalId);
                        unapproveCmd.Parameters.AddWithValue("@NIM", request.NIM);
                        unapproveCmd.ExecuteNonQuery();

                        approvedList.Add(new
                        {
                            NIM = request.NIM,
                            NamaMk = namaMK,
                            NamaKelas = namaKelas,
                            Hari = hari,
                            Status = "Unapproved"
                        });

                        continue;
                    }

                    // 🔹 Cek jadwal bentrok yang sudah di-approve
                    var conflictCmd = new SqlCommand(@"
                        SELECT TOP 1 mk.NamaMK, k.NamaKelas, h.NamaHari, w.WaktuMulai, w.WaktuSelesai
                        FROM JadwalAsdos JA
                        JOIN Jadwal J ON JA.Jadwal_ID = J.Jadwal_ID
                        JOIN Hari H ON J.Hari_ID = H.Hari_ID
                        JOIN Waktu W ON J.Waktu_ID = W.Waktu_ID
                        JOIN MataKuliahPraktikum MK ON J.Kode_MK = MK.Kode_MK
                        JOIN Kelas K ON J.Kelas_ID = K.Kelas_ID
                        WHERE JA.NIM = @NIM AND JA.Approve = 1
                        AND H.NamaHari = @Hari
                        AND (
                            (@Mulai BETWEEN W.WaktuMulai AND W.WaktuSelesai)
                            OR (@Selesai BETWEEN W.WaktuMulai AND W.WaktuSelesai)
                            OR (W.WaktuMulai BETWEEN @Mulai AND @Selesai)
                        )", con);

                    conflictCmd.Parameters.AddWithValue("@NIM", request.NIM);
                    conflictCmd.Parameters.AddWithValue("@Hari", hari);
                    conflictCmd.Parameters.AddWithValue("@Mulai", mulai);
                    conflictCmd.Parameters.AddWithValue("@Selesai", selesai);

                    using var conflictReader = conflictCmd.ExecuteReader();
                    if (conflictReader.Read())
                    {
                        string bentrokMk = conflictReader["NamaMK"].ToString();
                        string bentrokKelas = conflictReader["NamaKelas"].ToString();
                        string bentrokHari = conflictReader["NamaHari"].ToString();
                        TimeSpan bentrokMulai = (TimeSpan)conflictReader["WaktuMulai"];
                        TimeSpan bentrokSelesai = (TimeSpan)conflictReader["WaktuSelesai"];

                        return Conflict(new
                        {
                            StatusCode = 409,
                            Message = $"❌ Jadwal {namaMK} ({namaKelas}) - {hari} {mulai:hh\\:mm}-{selesai:hh\\:mm} " +
                                      $"bentrok dengan jadwal {bentrokMk} ({bentrokKelas}) - {bentrokHari} {bentrokMulai:hh\\:mm}-{bentrokSelesai:hh\\:mm} yang sudah di-approve."
                        });
                    }
                    conflictReader.Close();

                    // 🔹 Cek jumlah asisten yang sudah approve di jadwal ini
                    var countCmd = new SqlCommand(@"
                        SELECT COUNT(*) 
                        FROM JadwalAsdos 
                        WHERE Jadwal_ID = @JadwalID AND Approve = 1", con);

                    countCmd.Parameters.AddWithValue("@JadwalID", jadwalId);
                    int jumlahAsisten = (int)countCmd.ExecuteScalar();

                    if (jumlahAsisten >= 2)
                    {
                        // 🔹 Ambil siapa saja asisten yang sudah approve
                        var listAsisten = new List<object>();
                        using (var namaCmd = new SqlCommand(@"
                            SELECT A.NIM, R.Nama
                            FROM JadwalAsdos A
                            JOIN AsistenDosen M ON A.NIM = M.NIM
                            JOIN RekrutmenAsdos R ON M.Rekrutmen_ID = R.Rekrutmen_ID
                            WHERE A.Jadwal_ID = @JadwalID AND A.Approve = 1", con))
                        {
                            namaCmd.Parameters.AddWithValue("@JadwalID", jadwalId);
                            using (var r = namaCmd.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    listAsisten.Add(new
                                    {
                                        NIM = r["NIM"].ToString().Trim(),
                                        Nama = r["Nama"].ToString().Trim()
                                    });
                                }
                            }
                        }

                        return BadRequest(new
                        {
                            statusCode = 400,
                            message = $"Jadwal {namaMK} ({namaKelas}) - {hari} {mulai:hh\\:mm}-{selesai:hh\\:mm} sudah memiliki 2 asisten yang di-approve.",
                            asistenSudahApprove = listAsisten
                        });
                    }


                    // ✅ Kalau tidak bentrok → update approve
                    var approveCmd = new SqlCommand(@"
                        UPDATE JadwalAsdos
                        SET Approve = 1
                        WHERE Jadwal_ID = @JadwalID AND NIM = @NIM", con);

                    approveCmd.Parameters.AddWithValue("@JadwalID", jadwalId);
                    approveCmd.Parameters.AddWithValue("@NIM", request.NIM);
                    approveCmd.ExecuteNonQuery();

                    approvedList.Add(new
                    {
                        NIM = request.NIM,
                        NamaMk = namaMK,
                        NamaKelas = namaKelas,
                        Hari = hari,
                        Status = "Approved"
                    });
                }

                // 🔹 Urutkan hasil: NIM → NamaMk → NamaKelas
                var sortedList = approvedList
                    .OrderBy(x => x.GetType().GetProperty("NIM")?.GetValue(x))
                    .ThenBy(x => x.GetType().GetProperty("NamaMk")?.GetValue(x))
                    .ThenBy(x => x.GetType().GetProperty("NamaKelas")?.GetValue(x))
                    .ToList();

                return Ok(new
                {
                    StatusCode = 200,
                    Message = "✅ Semua jadwal berhasil di-approve.",
                    Data = sortedList
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    Message = "Terjadi kesalahan saat melakukan approve jadwal.",
                    Error = ex.Message
                });
            }
        }


        [HttpGet("list-approve/{tahunId}")]
        public IActionResult GetListApprove(string tahunId)
        {
            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            con.Open();

            var cmd = new SqlCommand(@"
                SELECT DISTINCT 
                    j.Jadwal_ID AS jadwal_ID,
                    ra.NIM,
                    ra.Nama,
                    mk.NamaMK,
                    k.NamaKelas,
                    h.NamaHari AS Hari,
                    w.WaktuMulai AS jamMulai,
                    w.WaktuSelesai AS jamSelesai,
                    ja.Approve AS isApproved -- ✅ Tambahkan ini
                FROM JadwalAsdos ja
                JOIN Jadwal j ON ja.Jadwal_ID = j.Jadwal_ID
                JOIN RekrutmenAsdos ra ON ja.NIM = ra.NIM
                JOIN MataKuliahPraktikum mk ON j.Kode_MK = mk.Kode_MK
                JOIN Kelas k ON j.Kelas_ID = k.Kelas_ID
                JOIN Hari h ON j.Hari_ID = h.Hari_ID
                JOIN Waktu w ON j.Waktu_ID = w.Waktu_ID
                WHERE j.TahunAkademik_ID = @TahunId
                ORDER BY ra.NIM;", con);

            cmd.Parameters.AddWithValue("@TahunId", tahunId);

            var reader = cmd.ExecuteReader();
            var list = new List<object>();

            while (reader.Read())
            {
                list.Add(new
                {
                    jadwal_ID = reader["jadwal_ID"],
                    NIM = reader["NIM"],
                    Nama = reader["Nama"],
                    NamaMk = reader["NamaMK"],
                    NamaKelas = reader["NamaKelas"],
                    Hari = reader["Hari"],
                    jamMulai = ((TimeSpan)reader["jamMulai"]).ToString(@"hh\:mm"),
                    jamSelesai = ((TimeSpan)reader["jamSelesai"]).ToString(@"hh\:mm"),
                    isApproved = Convert.ToBoolean(reader["isApproved"]) // ✅ Pastikan dikirim boolean
                });
            }

            return Ok(new
            {
                statusCode = 200,
                message = "Data pengajuan berhasil diambil.",
                data = list
            });
        }


        [HttpPost("toggle-approve-jadwal")]
        public IActionResult ToggleApproveJadwal([FromBody] ApproveJadwalRequest request)
        {
            if (request == null || request.JadwalIDs == null || !request.JadwalIDs.Any() || string.IsNullOrEmpty(request.NIM))
                return BadRequest(new { StatusCode = 400, Message = "Data tidak valid" });

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            con.Open();

            var toggledList = new List<object>();

            foreach (var jadwalId in request.JadwalIDs)
            {
                // Toggle: kalau 1 jadi 0, kalau 0 jadi 1
                var cmd = new SqlCommand(@"
                    UPDATE JadwalAsdos
                    SET Approve = CASE WHEN Approve = 1 THEN 0 ELSE 1 END
                    WHERE Jadwal_ID = @JadwalID AND NIM = @NIM", con);

                cmd.Parameters.AddWithValue("@JadwalID", jadwalId);
                cmd.Parameters.AddWithValue("@NIM", request.NIM);
                cmd.ExecuteNonQuery();

                toggledList.Add(new
                {
                    NIM = request.NIM,
                    JadwalID = jadwalId,
                    Status = "Toggled"
                });
            }

            return Ok(new
            {
                StatusCode = 200,
                Message = "Status approve jadwal berhasil di-toggle",
                Data = toggledList
            });
        }


        [HttpGet("get-nim/{email}")]
        public IActionResult GetNimByEmail(string email)
        {
            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            using var cmd = new SqlCommand(@"
        SELECT 
            SUBSTRING(Email, CHARINDEX('.', Email) + 1, CHARINDEX('@', Email) - CHARINDEX('.', Email) - 1) AS NIM
        FROM [User]
        WHERE Email = @Email", con);

            cmd.Parameters.AddWithValue("@Email", email);

            try
            {
                con.Open();
                var nim = cmd.ExecuteScalar()?.ToString();
                if (string.IsNullOrEmpty(nim))
                    return NotFound(new { Message = "NIM tidak ditemukan untuk email ini" });

                return Ok(new { StatusCode = 200, Message = "NIM ditemukan", NIM = nim });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Message = "Terjadi kesalahan saat mengambil NIM",
                    Error = ex.Message
                });
            }
        }


        [HttpGet("list/{tahunId?}")]
        public async Task<IActionResult> GetDaftarPendaftar(string? tahunId)
        {
            try
            {
                var query = from r in _context.RekrutmenAsdos
                            join d in _context.RekrutmenDetail
                                on r.Rekrutmen_ID equals d.Rekrutmen_ID
                            select new { r, d };

                // Filter kalau tahun akademik dikirim
                if (!string.IsNullOrEmpty(tahunId))
                {
                    query = query.Where(x => x.d.TahunAkademik_ID == tahunId);
                }

                var data = await query
                    .GroupBy(x => new
                    {
                        x.r.Rekrutmen_ID,
                        x.r.Nama,
                        x.r.NIM,
                        x.r.Prodi,
                        x.r.Email,
                        x.r.NomorTelp,
                        x.r.PengalamanMengajar,
                        x.r.VideoUrl,
                        x.r.CurriculumVitae,
                        x.r.SuratLamaran,
                        x.r.Transkrip,
                        x.r.TanggalDaftar
                    })
                    .Select(g => new
                    {
                        g.Key.Rekrutmen_ID,
                        g.Key.Nama,
                        g.Key.NIM,
                        g.Key.Prodi,
                        g.Key.Email,
                        g.Key.NomorTelp,
                        g.Key.PengalamanMengajar,
                        g.Key.VideoUrl,
                        g.Key.CurriculumVitae,
                        g.Key.SuratLamaran,
                        g.Key.Transkrip,
                        g.Key.TanggalDaftar,
                        MataKuliah = g.Select(x => new
                        {
                            x.d.Kode_MK,
                            NamaMK = _context.MataKuliah
                                .Where(mk => mk.Kode_MK == x.d.Kode_MK)
                                .Select(mk => mk.NamaMK)
                                .FirstOrDefault()
                        }).ToList()
                    })
                    .ToListAsync();

                return Ok(data);
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    StatusCode = 500,
                    Message = "Terjadi kesalahan saat mengambil data pendaftar",
                    Error = ex.InnerException?.Message ?? ex.Message
                });
            }
        }

    }
}
