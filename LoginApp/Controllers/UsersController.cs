using Dapper;
using LoginApp.Api.Data;
using LoginApp.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis.Scripting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Text.RegularExpressions;

namespace LoginApp.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly AppDbContext _context;
        public UsersController(IConfiguration configuration, AppDbContext context)
        {
            _configuration = configuration;
            _context = context;
        }

        private SqlConnection GetConnection()
        {
            return new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
        }


        [HttpGet]
        public async Task<ActionResult<IEnumerable<User>>> GetAllUsers()
        {
            using var con = GetConnection();
            var users = await con.QueryAsync<User>("SELECT * FROM [User]");
            return Ok(users);
        }


        //register user (koordinator, akademik, kaprodi)
        [HttpPost("register")]
        public IActionResult Register([FromBody] User user)
        {
            var allowedRoleIds = new[] { 1, 2, 3, 4, 5 };

            if (string.IsNullOrWhiteSpace(user.Username) ||
                string.IsNullOrWhiteSpace(user.Password) ||
                string.IsNullOrWhiteSpace(user.Nama) ||
                string.IsNullOrWhiteSpace(user.Email) ||
                user.Role_ID == 0)
            {
                return BadRequest(new Response
                {
                    StatusCode = 400,
                    StatusMessage = "Nama, Username, Password, Email, dan Role_ID wajib diisi"
                });
            }

            if (!allowedRoleIds.Contains(user.Role_ID))
            {
                return BadRequest(new Response
                {
                    StatusCode = 400,
                    StatusMessage = "Role_ID tidak valid. Gunakan salah satu dari: 1 (Koordinator), 2 (AsistenDosen), 3 (Akademik), 4 (Kaprodi), 5 (Mahasiswa)"
                });
            }

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            con.Open();

            // 🔍 Cek apakah username sudah ada
            using var checkCmd = new SqlCommand("SELECT COUNT(*) FROM [User] WHERE LOWER(Username) = @Username", con);
            checkCmd.Parameters.AddWithValue("@Username", user.Username.ToLower());
            int count = (int)checkCmd.ExecuteScalar();

            if (count > 0)
            {
                return BadRequest(new Response
                {
                    StatusCode = 400,
                    StatusMessage = "Username sudah digunakan"
                });
            }

            // 🔐 Insert user baru
            using var cmd = new SqlCommand(@"
                INSERT INTO [User] (Nama, Username, Password, Email, Role_ID)
                VALUES (@Nama, @Username, @Password, @Email, @Role_ID)", con);

            cmd.Parameters.AddWithValue("@Nama", user.Nama);
            cmd.Parameters.AddWithValue("@Username", user.Username);
            cmd.Parameters.AddWithValue("@Password", BCrypt.Net.BCrypt.HashPassword(user.Password));
            cmd.Parameters.AddWithValue("@Email", user.Email);
            cmd.Parameters.AddWithValue("@Role_ID", user.Role_ID);

            int result = cmd.ExecuteNonQuery();
            con.Close();

            if (result > 0)
            {
                return Ok(new Response
                {
                    StatusCode = 200,
                    StatusMessage = "Registrasi berhasil"
                });
            }

            return BadRequest(new Response
            {
                StatusCode = 400,
                StatusMessage = "Registrasi gagal"
            });
        }


        //login user (semua role)
        [HttpPost("login")]
        public IActionResult Login([FromBody] UserRequest user)
        {
            if (string.IsNullOrWhiteSpace(user.Username) || string.IsNullOrWhiteSpace(user.Password))
            {
                return BadRequest(new Response
                {
                    StatusCode = 400,
                    StatusMessage = "Username and Password are required"
                });
            }

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            using var cmd = new SqlCommand("SELECT * FROM [User] WHERE LOWER(Username) = @Username", con);
            cmd.Parameters.AddWithValue("@Username", user.Username.ToLower());

            con.Open();
            using var reader = cmd.ExecuteReader();

            if (!reader.Read())
            {
                return Unauthorized(new Response
                {
                    StatusCode = 401,
                    StatusMessage = "Invalid username or password"
                });
            }

            var storedHashedPassword = reader["Password"].ToString();
            bool isValid = BCrypt.Net.BCrypt.Verify(user.Password, storedHashedPassword);

            if (!isValid)
            {
                return Unauthorized(new Response
                {
                    StatusCode = 401,
                    StatusMessage = "Invalid username or password"
                });
            }

            int roleId = Convert.ToInt32(reader["Role_ID"]);
            string roleName = roleId switch
            {
                1 => "Koordinator",
                2 => "Asisten Dosen",
                3 => "Akademik",
                4 => "Kaprodi",
                5 => "Mahasiswa",
                _ => "Tidak dikenal"
            };

            var foundUser = new
            {
                User_ID = Convert.ToInt32(reader["User_ID"]),
                Nama = reader["Nama"].ToString(),
                Username = reader["Username"].ToString(),
                Email = reader["Email"].ToString(),
                Role = roleName
            };

            return Ok(new
            {
                StatusCode = 200,
                StatusMessage = "Login successful",
                Data = foundUser
            });
        }


        //register asisten dosen (Role_ID = 2)
        [HttpPost("register/asistendosen")]
        public IActionResult RegisterAsistenDosen([FromBody] User user)
        {
            if (string.IsNullOrWhiteSpace(user.Username) ||
                string.IsNullOrWhiteSpace(user.Password) ||
                string.IsNullOrWhiteSpace(user.Nama) ||
                string.IsNullOrWhiteSpace(user.Email))
            {
                return BadRequest(new Response
                {
                    StatusCode = 400,
                    StatusMessage = "Nama, Username, Password, dan Email wajib diisi"
                });
            }

            if (!Regex.IsMatch(user.Username, @"^\d{9}$"))
            {
                return BadRequest(new Response
                {
                    StatusCode = 400,
                    StatusMessage = "NIM harus tepat 9 digit angka"
                });
            }

            if (!user.Username.StartsWith("825") && !user.Username.StartsWith("535"))
            {
                return BadRequest(new Response
                {
                    StatusCode = 400,
                    StatusMessage = "NIM harus dimulai dengan 825 atau 535 (khusus FTI Untar)"
                });
            }

            try
            {
                using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
                con.Open();

                using var transaction = con.BeginTransaction();

                try
                {
                    // cek duplikat username
                    using (var checkCmd = new SqlCommand(
                        @"SELECT COUNT(*) FROM [User] WHERE LOWER(Username) = @Username", con, transaction))
                    {
                        checkCmd.Parameters.AddWithValue("@Username", user.Username.ToLower());
                        int count = (int)checkCmd.ExecuteScalar();
                        if (count > 0)
                        {
                            return BadRequest(new Response
                            {
                                StatusCode = 400,
                                StatusMessage = "Username sudah digunakan"
                            });
                        }
                    }

                    // insert ke user
                    int newUserId;
                    using (var cmd = new SqlCommand(
                        @"INSERT INTO [User] (Nama, Username, Password, Email, Role_ID) 
                  OUTPUT INSERTED.User_ID
                  VALUES (@Nama, @Username, @Password, @Email, @Role_ID)", con, transaction))
                    {
                        cmd.Parameters.AddWithValue("@Nama", user.Nama);
                        cmd.Parameters.AddWithValue("@Username", user.Username);
                        cmd.Parameters.AddWithValue("@Password", BCrypt.Net.BCrypt.HashPassword(user.Password));
                        cmd.Parameters.AddWithValue("@Email", user.Email);
                        cmd.Parameters.AddWithValue("@Role_ID", 2);

                        newUserId = (int)cmd.ExecuteScalar();
                    }

                    // ambil Rekrutmen_ID dari RekrutmenAsdos sesuai NIM
                    int? rekrutmenId = null;
                    using (var getRek = new SqlCommand(
                        @"SELECT TOP 1 Rekrutmen_ID FROM RekrutmenAsdos WHERE NIM = @NIM", con, transaction))
                    {
                        getRek.Parameters.AddWithValue("@NIM", user.Username);
                        var result = getRek.ExecuteScalar();
                        if (result != null) rekrutmenId = (int)result;
                    }

                    if (rekrutmenId == null)
                    {
                        transaction.Rollback();
                        return BadRequest(new Response
                        {
                            StatusCode = 400,
                            StatusMessage = "Mahasiswa belum pernah mendaftar rekrutmen asdos!"
                        });
                    }

                    // insert ke AsistenDosen
                    using (var cmd2 = new SqlCommand(
                        @"INSERT INTO AsistenDosen (NIM, Rekrutmen_ID) 
                  VALUES (@NIM, @Rekrutmen_ID)", con, transaction))
                    {
                        cmd2.Parameters.AddWithValue("@NIM", user.Username);
                        cmd2.Parameters.AddWithValue("@Rekrutmen_ID", rekrutmenId);
                        cmd2.ExecuteNonQuery();
                    }

                    transaction.Commit();

                    return Ok(new Response
                    {
                        StatusCode = 200,
                        StatusMessage = "Registrasi Asisten Dosen berhasil"
                    });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return StatusCode(500, new Response
                    {
                        StatusCode = 500,
                        StatusMessage = $"Transaksi gagal: {ex.Message}"
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new Response
                {
                    StatusCode = 500,
                    StatusMessage = $"Kesalahan server: {ex.Message}"
                });
            }
        }


        //menapilkan data asisten dosen
        [HttpGet("AsistenDosen")]
        public IActionResult GetAsistenDosen()
        {
            var result = new List<object>();

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            using var cmd = new SqlCommand("SELECT User_ID, Nama, Username, Email FROM [User] WHERE Role_ID = @Role_ID", con);
            cmd.Parameters.AddWithValue("@Role_ID", 2);

            con.Open();
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                var user = new
                {
                    User_ID = Convert.ToInt32(reader["User_ID"]),
                    Nama = reader["Nama"].ToString(),
                    Username = reader["Username"].ToString(),
                    Email = reader["Email"].ToString(),
                    Role = "Asisten Dosen"
                };

                result.Add(user);
            }

            con.Close();
            return Ok(new
            {
                StatusCode = 200,
                StatusMessage = "Data ditemukan",
                Data = result
            });
        }


        [HttpGet("nama/nim/{nim}")]
        public IActionResult GetNamaByNim(string nim)
        {
            try
            {
                var query = @"
                    SELECT u.Nama
                    FROM [User] u
                    JOIN [Mahasiswa] m ON u.User_ID = m.User_ID
                    JOIN [AsistenDosen] ad ON ad.NIM = m.NIM
                    WHERE ad.NIM = @nim
                    ";

                using (var connection = new SqlConnection(_configuration.GetConnectionString("AsistenDosen")))
                {
                    var nama = connection.QueryFirstOrDefault<string>(query, new { nim });

                    if (nama == null)
                        return NotFound(new { message = "Nama tidak ditemukan" });

                    return Ok(new { name = nama });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }


        // Menampilkan semua data user beserta nama role-nya
        [HttpGet("User/List")]
        public IActionResult GetUsers()
        {
            try
            {
                var result = new List<object>();

                using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
                using var cmd = new SqlCommand(@"
                    SELECT 
                        u.User_ID,
                        u.Nama,
                        u.Username,
                        u.Password,
                        u.Email,
                        r.RoleName
                    FROM [User] u
                    INNER JOIN [Role] r ON u.Role_ID = r.Role_ID
                    ORDER BY u.User_ID ASC", con);

                con.Open();
                using var reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    string originalPassword = reader["Password"].ToString();
                    string maskedPassword = new string('*', originalPassword.Length > 3 ? 3 : originalPassword.Length) + new string('*', Math.Max(0, originalPassword.Length - 3));

                    var user = new
                    {
                        User_ID = Convert.ToInt32(reader["User_ID"]),
                        Nama = reader["Nama"].ToString(),
                        Username = reader["Username"].ToString(),
                        Password = maskedPassword,
                        Email = reader["Email"].ToString(),
                        Role = reader["RoleName"].ToString()
                    };

                    result.Add(user);
                }

                con.Close();

                return Ok(new
                {
                    StatusCode = 200,
                    StatusMessage = "✅ Data user berhasil diambil",
                    TotalData = result.Count,
                    Data = result
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    StatusMessage = "❌ Terjadi kesalahan",
                    Error = ex.Message
                });
            }
        }


        // Menampilkan 1 user berdasarkan ID
        [HttpGet("User/{id}")]
        public IActionResult GetUserById(int id)
        {
            try
            {
                using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
                using var cmd = new SqlCommand(@"
                    SELECT 
                        u.User_ID,
                        u.Nama,
                        u.Username,
                        u.Password,
                        u.Email,
                        r.RoleName
                    FROM [User] u
                    INNER JOIN [Role] r ON u.Role_ID = r.Role_ID
                    WHERE u.User_ID = @User_ID", con);

                cmd.Parameters.AddWithValue("@User_ID", id);

                con.Open();
                using var reader = cmd.ExecuteReader();

                if (!reader.Read())
                {
                    return NotFound(new
                    {
                        StatusCode = 404,
                        StatusMessage = "❌ User tidak ditemukan"
                    });
                }

                string originalPassword = reader["Password"].ToString();
                string maskedPassword = new string('*', originalPassword.Length > 3 ? 3 : originalPassword.Length) + new string('*', Math.Max(0, originalPassword.Length - 3));

                var user = new
                {
                    User_ID = Convert.ToInt32(reader["User_ID"]),
                    Nama = reader["Nama"].ToString(),
                    Username = reader["Username"].ToString(),
                    Password = maskedPassword,
                    Email = reader["Email"].ToString(),
                    Role = reader["RoleName"].ToString()
                };

                con.Close();

                return Ok(new
                {
                    StatusCode = 200,
                    StatusMessage = "✅ Data user berhasil diambil",
                    Data = user
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    StatusMessage = "❌ Terjadi kesalahan",
                    Error = ex.Message
                });
            }
        }


        [HttpPut("User/{id}")]
        public IActionResult UpdateUser(int id, [FromBody] UserUpdateModel model)
        {
            try
            {
                if (model == null)
                {
                    return BadRequest(new { StatusCode = 400, StatusMessage = "❌ Data yang dikirim tidak valid" });
                }

                using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
                con.Open();

                // Password hanya jika model.Password != null)
                var setClauses = new List<string>();
                var parameters = new List<SqlParameter>();

                // Nama
                setClauses.Add("Nama = @Nama");
                parameters.Add(new SqlParameter("@Nama", (object)model.Nama ?? DBNull.Value));

                // Username
                setClauses.Add("Username = @Username");
                parameters.Add(new SqlParameter("@Username", (object)model.Username ?? DBNull.Value));

                // Email
                setClauses.Add("Email = @Email");
                parameters.Add(new SqlParameter("@Email", (object)model.Email ?? DBNull.Value));

                // Role_ID via subquery (tetap lakukan)
                setClauses.Add("Role_ID = (SELECT TOP 1 Role_ID FROM [Role] WHERE RoleName = @RoleName)");
                parameters.Add(new SqlParameter("@RoleName", (object)model.Role ?? DBNull.Value));

                // Password: hanya kalau ada
                if (!string.IsNullOrWhiteSpace(model.Password))
                {
                    // hash password dulu
                    string hash = BCrypt.Net.BCrypt.HashPassword(model.Password);
                    setClauses.Add("Password = @Password");
                    parameters.Add(new SqlParameter("@Password", hash));
                }

                // gabungkan set clauses
                string setClause = string.Join(", ", setClauses);

                using var cmd = new SqlCommand($@"
                    UPDATE [User]
                    SET {setClause}
                    WHERE User_ID = @User_ID", con);

                // tambahkan params
                cmd.Parameters.AddRange(parameters.ToArray());
                cmd.Parameters.AddWithValue("@User_ID", id);

                int rowsAffected = cmd.ExecuteNonQuery();

                con.Close();

                if (rowsAffected == 0)
                {
                    return NotFound(new { StatusCode = 404, StatusMessage = "❌ User tidak ditemukan" });
                }

                return Ok(new { StatusCode = 200, StatusMessage = "✅ Data user berhasil diperbarui" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    StatusMessage = "❌ Terjadi kesalahan server",
                    Error = ex.Message
                });
            }
        }



        [HttpPost("auth/forgot-password")]
        public IActionResult RequestForgotPassword([FromBody] ForgetPasswordRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Email))
            {
                return BadRequest(new { StatusCode = 400, Message = "Username dan email wajib diisi." });
            }

            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            con.Open();

            // ✅ Cek user berdasarkan username + email
            var checkCmd = new SqlCommand("SELECT COUNT(*) FROM [User] WHERE Username = @Username AND Email = @Email", con);
            checkCmd.Parameters.AddWithValue("@Username", req.Username);
            checkCmd.Parameters.AddWithValue("@Email", req.Email);
            int exists = (int)checkCmd.ExecuteScalar();

            if (exists == 0)
            {
                return NotFound(new { StatusCode = 404, Message = "User tidak ditemukan, periksa username atau email." });
            }

            // 🕒 Update kolom waktu permintaan
            var updateCmd = new SqlCommand(@"
        UPDATE [User]
        SET RequestForgotPasswordAt = GETDATE()
        WHERE Username = @Username AND Email = @Email", con);
            updateCmd.Parameters.AddWithValue("@Username", req.Username);
            updateCmd.Parameters.AddWithValue("@Email", req.Email);
            updateCmd.ExecuteNonQuery();

            return Ok(new
            {
                StatusCode = 200,
                Message = "✅ Permintaan lupa password berhasil dikirim ke koordinator."
            });
        }

        public class ForgetPasswordRequest
        {
            public string Username { get; set; }
            public string Email { get; set; }
        }


        [HttpGet("koordinator/forgot-password/requests")]
        public IActionResult GetForgotPasswordRequests()
        {
            using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
            con.Open();

            var query = @"
                SELECT User_ID, Nama, Username, Email, RequestForgotPasswordAt
                FROM [User]
                WHERE RequestForgotPasswordAt IS NOT NULL
                ORDER BY RequestForgotPasswordAt DESC";

            using var cmd = new SqlCommand(query, con);
            using var reader = cmd.ExecuteReader();

            var list = new List<object>();
            while (reader.Read())
            {
                list.Add(new
                {
                    User_ID = reader["User_ID"],
                    Nama = reader["Nama"],
                    Username = reader["Username"],
                    Email = reader["Email"],
                    RequestedAt = Convert.ToDateTime(reader["RequestForgotPasswordAt"]).ToString("dd MMM yyyy HH:mm")
                });
            }

            return Ok(new
            {
                StatusCode = 200,
                Message = "✅ Data permintaan lupa password berhasil diambil.",
                Total = list.Count,
                Data = list
            });
        }


        [HttpGet("Profile/{username}")]
        public IActionResult GetUserProfile(string username)
        {
            try
            {
                using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
                using var cmd = new SqlCommand(@"
                    SELECT 
                        u.Nama,
                        u.Email
                    FROM [User] u
                    WHERE u.Username = @Username", con);

                cmd.Parameters.AddWithValue("@Username", username);

                con.Open();
                using var reader = cmd.ExecuteReader();

                if (reader.Read())
                {
                    string email = reader["Email"].ToString();
                    string nim = ExtractNIMFromEmail(email);

                    var user = new
                    {
                        Nama = reader["Nama"].ToString(),
                        NIM = nim,
                        Email = email
                    };

                    con.Close();

                    return Ok(new
                    {
                        StatusCode = 200,
                        StatusMessage = "✅ Profil mahasiswa ditemukan",
                        Data = user
                    });
                }
                else
                {
                    return NotFound(new
                    {
                        StatusCode = 404,
                        StatusMessage = "❌ Mahasiswa tidak ditemukan"
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    StatusCode = 500,
                    StatusMessage = "❌ Terjadi kesalahan",
                    Error = ex.Message
                });
            }
        }

        private string ExtractNIMFromEmail(string email)
        {
            if (string.IsNullOrEmpty(email)) return string.Empty;

            try
            {
                // Pisahkan sebelum '@'
                var beforeAt = email.Split('@')[0];

                // Pisahkan berdasarkan titik
                var parts = beforeAt.Split('.');

                // Ambil bagian terakhir sebelum '@' (biasanya NIM)
                return parts.Length > 1 ? parts.Last() : string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }


    }
}
