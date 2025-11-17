using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Dapper;
using LoginApp.Api.Data;
using LoginApp.Api.Models;


namespace LoginApp.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DataMasterController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly AppDbContext _context;

        public DataMasterController(IConfiguration configuration, AppDbContext context)
        {
            _configuration = configuration;
            _context = context;
        }

        private SqlConnection GetConnection()
        {
            return new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
        }

        //----------------------------------------------------------------
        [HttpPost("tahunakademik")]
        public async Task<IActionResult> AddTahunAkademik([FromBody] TahunAkademikMaster model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.Tahun))
            {
                return BadRequest(new
                {
                    StatusCode = 400,
                    Message = "❌ Data tidak valid."
                });
            }

            using var conn = GetConnection();

            // 🔹 Ambil ID terakhir untuk generate baru
            var lastId = await conn.QueryFirstOrDefaultAsync<string>(
                "SELECT TOP 1 TahunAkademik_ID FROM TahunAkademik ORDER BY TahunAkademik_ID DESC"
            );

            int newNumber = 0;
            if (!string.IsNullOrEmpty(lastId) && lastId.StartsWith("TA"))
            {
                int.TryParse(lastId.Substring(2), out newNumber);
                newNumber++;
            }
            string newId = $"TA{newNumber:00}";

            // 🔹 Default IsActive = false (0)
            model.TahunAkademik_ID = newId;
            model.IsActive = false;

            var query = @"INSERT INTO TahunAkademik (TahunAkademik_ID, Tahun, Semester, IsActive)
                          VALUES (@TahunAkademik_ID, @Tahun, @Semester, @IsActive)";

            int rows = await conn.ExecuteAsync(query, model);

            if (rows > 0)
            {
                return Ok(new
                {
                    StatusCode = 200,
                    Message = "✅ Tahun akademik berhasil ditambahkan",
                    Data = new
                    {
                        model.TahunAkademik_ID,
                        model.Tahun,
                        model.Semester,
                        model.IsActive
                    }
                });
            }

            return StatusCode(500, new
            {
                StatusCode = 500,
                Message = "❌ Gagal menambahkan tahun akademik."
            });
        }

        [HttpGet("tahunakademik")]
        public async Task<IActionResult> GetAllTahunAkademik()
        {
            using var conn = GetConnection();
            var result = await conn.QueryAsync("SELECT * FROM TahunAkademik ORDER BY TahunAkademik_ID DESC");
            return Ok(new
            {
                StatusCode = 200,
                Message = "✅ Data Tahun Akademik berhasil diambil",
                Data = result
            });
        }

        [HttpPut("tahunakademik/update/{id}")]
        public IActionResult UpdateTahunAkademik(string id, [FromBody] TahunAkademikUpdateRequest model)
        {
            if (model == null)
            {
                return BadRequest(new
                {
                    StatusCode = 400,
                    Message = "❌ Data tidak valid."
                });
            }

            using (var connection = GetConnection())
            {
                connection.Open();
                var query = @"UPDATE TahunAkademik 
                      SET Tahun = @Tahun,
                          Semester = @Semester
                      WHERE TahunAkademik_ID = @TahunAkademik_ID";

                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@TahunAkademik_ID", id);
                    command.Parameters.AddWithValue("@Tahun", model.Tahun);
                    command.Parameters.AddWithValue("@Semester", model.Semester);

                    int rows = command.ExecuteNonQuery();

                    if (rows > 0)
                    {
                        return Ok(new
                        {
                            StatusCode = 200,
                            Message = "✅ Data tahun akademik berhasil diperbarui"
                        });
                    }
                    else
                    {
                        return NotFound(new
                        {
                            StatusCode = 404,
                            Message = "⚠️ Data tidak ditemukan"
                        });
                    }
                }
            }
        }

        [HttpDelete("tahunakademik/{id}")]
        public async Task<IActionResult> DeleteTahunAkademik(string id)
        {
            using var conn = GetConnection();
            var query = "DELETE FROM TahunAkademik WHERE TahunAkademik_ID = @Id";
            int rows = await conn.ExecuteAsync(query, new { Id = id });

            if (rows > 0)
            {
                return Ok(new
                {
                    StatusCode = 200,
                    Message = "✅ Tahun akademik berhasil dihapus."
                });
            }

            return NotFound(new
            {
                StatusCode = 404,
                Message = "⚠️ Tahun akademik tidak ditemukan."
            });
        }


        //----------------------------------------------------------------
        [HttpPost("dosen")]
        public async Task<IActionResult> AddDosen([FromBody] DosenMaster model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.NamaDosen))
                return BadRequest(new { Message = "❌ Nama dosen tidak boleh kosong." });

            if (string.IsNullOrWhiteSpace(model.NIP))
                return BadRequest(new { Message = "❌ NIP wajib diisi (tidak auto-generate)." });

            using var conn = GetConnection();
            var query = @"INSERT INTO Dosen (NIP, NamaDosen) VALUES (@NIP, @NamaDosen)";
            int rows = await conn.ExecuteAsync(query, model);

            if (rows > 0)
                return Ok(new { Message = "✅ Dosen berhasil ditambahkan.", Data = model });

            return StatusCode(500, new { Message = "❌ Gagal menambahkan dosen." });
        }

        [HttpGet("dosen")]
        public async Task<IActionResult> GetAllDosen()
        {
            using var conn = GetConnection();
            var result = await conn.QueryAsync("SELECT * FROM Dosen ORDER BY NIP");
            return Ok(new { StatusCode = 200, Message = "✅ Data dosen berhasil diambil", Data = result });
        }

        [HttpPut("dosen/update/{oldNip}")]
        public async Task<IActionResult> UpdateDosen(string oldNip, [FromBody] DosenMaster model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.NIP) || string.IsNullOrWhiteSpace(model.NamaDosen))
            {
                return BadRequest(new
                {
                    StatusCode = 400,
                    Message = "❌ Data tidak valid. NIP dan NamaDosen wajib diisi."
                });
            }

            using var conn = GetConnection();
            var query = @"UPDATE Dosen 
                  SET NIP = @NewNIP, NamaDosen = @NamaDosen 
                  WHERE NIP = @OldNIP";

            int rows = await conn.ExecuteAsync(query, new
            {
                NewNIP = model.NIP,
                model.NamaDosen,
                OldNIP = oldNip
            });

            if (rows > 0)
            {
                return Ok(new
                {
                    StatusCode = 200,
                    Message = "✅ Data dosen berhasil diperbarui.",
                    Data = model
                });
            }

            return NotFound(new
            {
                StatusCode = 404,
                Message = "⚠️ Dosen dengan NIP tersebut tidak ditemukan."
            });
        }

        [HttpDelete("dosen/{nip}")]
        public async Task<IActionResult> DeleteDosen(string nip)
        {
            using var conn = GetConnection();
            var query = "DELETE FROM Dosen WHERE NIP = @NIP";
            int rows = await conn.ExecuteAsync(query, new { NIP = nip });

            if (rows > 0)
            {
                return Ok(new
                {
                    StatusCode = 200,
                    Message = "✅ Dosen berhasil dihapus."
                });
            }

            return NotFound(new
            {
                StatusCode = 404,
                Message = "⚠️ Dosen tidak ditemukan."
            });
        }


        //----------------------------------------------------------------
        [HttpPost("matakuliahpraktikum")]
        public async Task<IActionResult> AddMataKuliah([FromBody] MataKuliahPraktikumMaster model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.NamaMK))
                return BadRequest(new { Message = "❌ Nama mata kuliah tidak boleh kosong." });

            using var conn = GetConnection();
            var query = @"INSERT INTO MataKuliahPraktikum (Kode_MK, NamaMK, SKS, Kategori_ID)
                  VALUES (@Kode_MK, @NamaMK, @SKS, @Kategori_ID)";
            int rows = await conn.ExecuteAsync(query, model);

            if (rows > 0)
                return Ok(new { Message = "✅ Mata kuliah berhasil ditambahkan.", Data = model });

            return StatusCode(500, new { Message = "❌ Gagal menambahkan mata kuliah." });
        }

        [HttpGet("matakuliahpraktikum")]
        public async Task<IActionResult> GetAllMataKuliah()
        {
            using var conn = GetConnection();

            var query = @"
                SELECT 
                    mk.Kode_MK,
                    mk.NamaMK,
                    mk.SKS,
                    mk.Kategori_ID,
                    k.NamaKategori AS NamaKategori
                FROM MataKuliahPraktikum mk
                LEFT JOIN Kategori k ON mk.Kategori_ID = k.Kategori_ID
                ORDER BY mk.Kode_MK;
            ";

            var result = await conn.QueryAsync(query);
            return Ok(new
            {
                StatusCode = 200,
                Message = "✅ Data mata kuliah berhasil diambil",
                Data = result
            });
        }

        [HttpPut("matakuliahpraktikum/update/{oldKode}")]
        public async Task<IActionResult> UpdateMataKuliah(string oldKode, [FromBody] MataKuliahPraktikumMaster model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.Kode_MK) || string.IsNullOrWhiteSpace(model.NamaMK))
            {
                return BadRequest(new
                {
                    StatusCode = 400,
                    Message = "❌ Data tidak valid. Kode_MK dan NamaMK wajib diisi."
                });
            }

            using var conn = GetConnection();
            var query = @"UPDATE MataKuliahPraktikum 
                  SET Kode_MK = @NewKode,
                      NamaMK = @NamaMK, 
                      SKS = @SKS, 
                      Kategori_ID = @Kategori_ID
                  WHERE Kode_MK = @OldKode";

            int rows = await conn.ExecuteAsync(query, new
            {
                NewKode = model.Kode_MK,
                model.NamaMK,
                model.SKS,
                model.Kategori_ID,
                OldKode = oldKode
            });

            if (rows > 0)
            {
                return Ok(new
                {
                    StatusCode = 200,
                    Message = "✅ Mata kuliah berhasil diperbarui.",
                    Data = model
                });
            }

            return NotFound(new
            {
                StatusCode = 404,
                Message = "⚠️ Mata kuliah tidak ditemukan."
            });
        }

        [HttpDelete("matakuliahpraktikum/{kode}")]
        public async Task<IActionResult> DeleteMataKuliah(string kode)
        {
            using var conn = GetConnection();
            var query = "DELETE FROM MataKuliahPraktikum WHERE Kode_MK = @Kode";
            int rows = await conn.ExecuteAsync(query, new { Kode = kode });

            if (rows > 0)
            {
                return Ok(new
                {
                    StatusCode = 200,
                    Message = "✅ Mata kuliah berhasil dihapus."
                });
            }

            return NotFound(new
            {
                StatusCode = 404,
                Message = "⚠️ Mata kuliah tidak ditemukan."
            });
        }


        //----------------------------------------------------------------
        [HttpPost("kelas")]
        public async Task<IActionResult> AddKelas([FromBody] KelasMaster model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.NamaKelas))
                return BadRequest(new { Message = "❌ Nama kelas tidak boleh kosong." });

            using var conn = GetConnection();
            var lastId = await conn.QueryFirstOrDefaultAsync<string>(
                "SELECT TOP 1 Kelas_ID FROM Kelas ORDER BY Kelas_ID DESC");

            int newNumber = 0;
            if (!string.IsNullOrEmpty(lastId) && lastId.StartsWith("K"))
            {
                int.TryParse(lastId.Substring(1), out newNumber);
                newNumber++;
            }

            string newId = $"K{newNumber}";
            model.Kelas_ID = newId;

            var query = @"INSERT INTO Kelas (Kelas_ID, NamaKelas)
                  VALUES (@Kelas_ID, @NamaKelas)";
            int rows = await conn.ExecuteAsync(query, model);

            if (rows > 0)
                return Ok(new { Message = "✅ Kelas berhasil ditambahkan.", Data = model });

            return StatusCode(500, new { Message = "❌ Gagal menambahkan kelas." });
        }

        [HttpGet("kelas")]
        public async Task<IActionResult> GetAllKelas()
        {
            using var conn = GetConnection();
            var result = await conn.QueryAsync("SELECT * FROM Kelas ORDER BY Kelas_ID");
            return Ok(new { StatusCode = 200, Message = "✅ Data kelas berhasil diambil", Data = result });
        }

        [HttpPut("kelas/update/{id}")]
        public async Task<IActionResult> UpdateKelas(string id, [FromBody] KelasMaster model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.NamaKelas))
            {
                return BadRequest(new
                {
                    StatusCode = 400,
                    Message = "❌ Data tidak valid. NamaKelas wajib diisi."
                });
            }

            using var conn = GetConnection();
            var query = @"UPDATE Kelas 
                  SET NamaKelas = @NamaKelas 
                  WHERE Kelas_ID = @Kelas_ID";

            int rows = await conn.ExecuteAsync(query, new
            {
                Kelas_ID = id,
                model.NamaKelas
            });

            if (rows > 0)
            {
                return Ok(new
                {
                    StatusCode = 200,
                    Message = "✅ Kelas berhasil diperbarui.",
                    Data = model
                });
            }

            return NotFound(new
            {
                StatusCode = 404,
                Message = "⚠️ Kelas tidak ditemukan."
            });
        }

        [HttpDelete("kelas/{id}")]
        public async Task<IActionResult> DeleteKelas(string id)
        {
            using var conn = GetConnection();
            var query = "DELETE FROM Kelas WHERE Kelas_ID = @Id";
            int rows = await conn.ExecuteAsync(query, new { Id = id });

            if (rows > 0)
            {
                return Ok(new
                {
                    StatusCode = 200,
                    Message = "✅ Kelas berhasil dihapus."
                });
            }

            return NotFound(new
            {
                StatusCode = 404,
                Message = "⚠️ Kelas tidak ditemukan."
            });
        }


        //----------------------------------------------------------------
        [HttpPost("ruangan")]
        public async Task<IActionResult> AddRuangan([FromBody] RuanganMaster model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.NamaRuangan))
                return BadRequest(new { Message = "❌ Nama ruangan tidak boleh kosong." });

            using var conn = GetConnection();
            var lastId = await conn.QueryFirstOrDefaultAsync<string>(
                "SELECT TOP 1 Ruangan_ID FROM Ruangan ORDER BY Ruangan_ID DESC");

            int newNumber = 0;
            if (!string.IsNullOrEmpty(lastId) && lastId.StartsWith("R"))
            {
                int.TryParse(lastId.Substring(1), out newNumber);
                newNumber++;
            }

            string newId = $"R{newNumber:00}";
            model.Ruangan_ID = newId;

            var query = @"INSERT INTO Ruangan (Ruangan_ID, NamaRuangan)
                  VALUES (@Ruangan_ID, @NamaRuangan)";
            int rows = await conn.ExecuteAsync(query, model);

            if (rows > 0)
                return Ok(new { Message = "✅ Ruangan berhasil ditambahkan.", Data = model });

            return StatusCode(500, new { Message = "❌ Gagal menambahkan ruangan." });
        }

        [HttpGet("ruangan")]
        public async Task<IActionResult> GetAllRuangan()
        {
            using var conn = GetConnection();
            var result = await conn.QueryAsync("SELECT * FROM Ruangan ORDER BY Ruangan_ID");
            return Ok(new { StatusCode = 200, Message = "✅ Data ruangan berhasil diambil", Data = result });
        }

        [HttpPut("ruangan/update/{id}")]
        public async Task<IActionResult> UpdateRuangan(string id, [FromBody] RuanganMaster model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.NamaRuangan))
            {
                return BadRequest(new
                {
                    StatusCode = 400,
                    Message = "❌ Data tidak valid. NamaRuangan wajib diisi."
                });
            }

            using var conn = GetConnection();
            var query = @"UPDATE Ruangan 
                  SET NamaRuangan = @NamaRuangan 
                  WHERE Ruangan_ID = @Ruangan_ID";

            int rows = await conn.ExecuteAsync(query, new
            {
                Ruangan_ID = id,
                model.NamaRuangan
            });

            if (rows > 0)
            {
                return Ok(new
                {
                    StatusCode = 200,
                    Message = "✅ Ruangan berhasil diperbarui.",
                    Data = model
                });
            }

            return NotFound(new
            {
                StatusCode = 404,
                Message = "⚠️ Ruangan tidak ditemukan."
            });
        }

        [HttpDelete("ruangan/{id}")]
        public async Task<IActionResult> DeleteRuangan(string id)
        {
            using var conn = GetConnection();
            var query = "DELETE FROM Ruangan WHERE Ruangan_ID = @Id";
            int rows = await conn.ExecuteAsync(query, new { Id = id });

            if (rows > 0)
            {
                return Ok(new
                {
                    StatusCode = 200,
                    Message = "✅ Ruangan berhasil dihapus."
                });
            }

            return NotFound(new
            {
                StatusCode = 404,
                Message = "⚠️ Ruangan tidak ditemukan."
            });
        }


        //----------------------------------------------------------------
        [HttpPost("matakuliahperiode")]
        public async Task<IActionResult> AddPeriode([FromBody] MataKuliahPeriode model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.Kode_MK) || string.IsNullOrWhiteSpace(model.TahunAkademik_ID))
                return BadRequest(new { Message = "❌ Data tidak valid." });

            using var conn = GetConnection();

            // Debug log
            System.Diagnostics.Debug.WriteLine($"[DEBUG] Connection: {conn.ConnectionString}");
            System.Diagnostics.Debug.WriteLine($"[DEBUG] Insert Data: {model.Kode_MK}, {model.TahunAkademik_ID}");

            // Cek duplikat
            var exists = await conn.QueryFirstOrDefaultAsync<int>(
                "SELECT COUNT(1) FROM MataKuliahPeriode WHERE Kode_MK = @Kode_MK AND TahunAkademik_ID = @TahunAkademik_ID",
                model);
            if (exists > 0)
                return BadRequest(new { Message = "❌ Data periode untuk mata kuliah ini sudah ada." });

            try
            {
                var query = "INSERT INTO MataKuliahPeriode (Kode_MK, TahunAkademik_ID) VALUES (@Kode_MK, @TahunAkademik_ID)";
                int rows = await conn.ExecuteAsync(query, model);
                System.Diagnostics.Debug.WriteLine($"[DEBUG] Rows affected: {rows}");

                return rows > 0
                    ? Ok(new { StatusCode = 200, Message = "✅ MataKuliahPeriode berhasil ditambahkan.", Data = model })
                    : StatusCode(500, new { Message = "❌ Gagal menambahkan data." });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ERROR] {ex.Message}");
                return StatusCode(500, new { Message = "❌ Error saat menyimpan ke database.", Detail = ex.Message });
            }
        }


        [HttpGet("matakuliahperiode")]
        public async Task<IActionResult> GetAllPeriode()
        {
            using var conn = GetConnection();
            var result = await conn.QueryAsync(@"
                SELECT mp.Kode_MK, mp.TahunAkademik_ID,
                       mk.NamaMK,
                       ta.Tahun,
                       ta.Semester
                FROM MataKuliahPeriode mp
                INNER JOIN MataKuliahPraktikum mk ON mp.Kode_MK = mk.Kode_MK
                INNER JOIN TahunAkademik ta ON mp.TahunAkademik_ID = ta.TahunAkademik_ID
                ORDER BY ta.Tahun, ta.Semester, mk.NamaMK
            ");
            return Ok(new { StatusCode = 200, Message = "✅ Data MataKuliahPeriode berhasil diambil", Data = result });
        }

        [HttpPut("matakuliahperiode/{kodeMK}/{tahunID}")]
        public async Task<IActionResult> UpdatePeriode(string kodeMK, string tahunID, [FromBody] MataKuliahPeriode model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.Kode_MK) || string.IsNullOrWhiteSpace(model.TahunAkademik_ID))
                return BadRequest(new { Message = "❌ Data tidak valid." });

            using var conn = GetConnection();
            var query = @"UPDATE MataKuliahPeriode 
                          SET Kode_MK = @Kode_MK, TahunAkademik_ID = @TahunAkademik_ID 
                          WHERE Kode_MK = @OldKode_MK AND TahunAkademik_ID = @OldTahunAkademik_ID";

            int rows = await conn.ExecuteAsync(query, new
            {
                model.Kode_MK,
                model.TahunAkademik_ID,
                OldKode_MK = kodeMK,
                OldTahunAkademik_ID = tahunID
            });

            return rows > 0
                ? Ok(new { StatusCode = 200, Message = "✅ MataKuliahPeriode berhasil diperbarui.", Data = model })
                : NotFound(new { StatusCode = 404, Message = "⚠️ Data tidak ditemukan." });
        }


        //----------------------------------------------------------------
        [HttpPost("matakuliahdosen")]
        public async Task<IActionResult> AddMataKuliahDosen([FromBody] MataKuliahDosen model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.Kode_MK) || string.IsNullOrWhiteSpace(model.TahunAkademik_ID) || string.IsNullOrWhiteSpace(model.NIP))
                return BadRequest(new { Message = "❌ Data tidak valid." });

            using var conn = GetConnection();

            // Cek duplikat
            var exists = await conn.QueryFirstOrDefaultAsync<int>(
                "SELECT COUNT(1) FROM MataKuliahDosen WHERE Kode_MK = @Kode_MK AND TahunAkademik_ID = @TahunAkademik_ID AND NIP = @NIP",
                model);
            if (exists > 0)
                return BadRequest(new { Message = "❌ Data MataKuliahDosen ini sudah ada." });

            var query = @"INSERT INTO MataKuliahDosen (Kode_MK, TahunAkademik_ID, NIP) 
                          VALUES (@Kode_MK, @TahunAkademik_ID, @NIP)";
            int rows = await conn.ExecuteAsync(query, model);

            return rows > 0
                ? Ok(new { StatusCode = 200, Message = "✅ MataKuliahDosen berhasil ditambahkan.", Data = model })
                : StatusCode(500, new { Message = "❌ Gagal menambahkan data." });
        }

        [HttpGet("matakuliahdosen/{tahunID}")]
        public async Task<IActionResult> GetMataKuliahDosenByTahun(string tahunID)
        {
            using var conn = GetConnection();
            var result = await conn.QueryAsync(@"
                SELECT md.Kode_MK, md.TahunAkademik_ID, md.NIP,
                       mk.NamaMK, ta.Tahun, ta.Semester, d.NamaDosen
                FROM MataKuliahDosen md
                INNER JOIN MataKuliahPraktikum mk ON md.Kode_MK = mk.Kode_MK
                INNER JOIN TahunAkademik ta ON md.TahunAkademik_ID = ta.TahunAkademik_ID
                INNER JOIN Dosen d ON md.NIP = d.NIP
                WHERE md.TahunAkademik_ID = @TahunAkademik_ID
                ORDER BY mk.NamaMK, d.NamaDosen
            ", new { TahunAkademik_ID = tahunID });

            return Ok(new { StatusCode = 200, Message = "✅ Data MataKuliahDosen berhasil diambil", Data = result });
        }

        [HttpPut("matakuliahdosen/{kodeMK}/{tahunID}/{nip}")]
        public async Task<IActionResult> UpdateMataKuliahDosen(string kodeMK, string tahunID, string nip, [FromBody] MataKuliahDosen model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.Kode_MK) || string.IsNullOrWhiteSpace(model.TahunAkademik_ID) || string.IsNullOrWhiteSpace(model.NIP))
                return BadRequest(new { Message = "❌ Data tidak valid." });

            using var conn = GetConnection();
            var query = @"UPDATE MataKuliahDosen 
                          SET Kode_MK = @Kode_MK, TahunAkademik_ID = @TahunAkademik_ID, NIP = @NIP
                          WHERE Kode_MK = @OldKode_MK AND TahunAkademik_ID = @OldTahunAkademik_ID AND NIP = @OldNIP";

            int rows = await conn.ExecuteAsync(query, new
            {
                model.Kode_MK,
                model.TahunAkademik_ID,
                model.NIP,
                OldKode_MK = kodeMK,
                OldTahunAkademik_ID = tahunID,
                OldNIP = nip
            });

            return rows > 0
                ? Ok(new { StatusCode = 200, Message = "✅ MataKuliahDosen berhasil diperbarui.", Data = model })
                : NotFound(new { StatusCode = 404, Message = "⚠️ Data tidak ditemukan." });
        }



    }
}
