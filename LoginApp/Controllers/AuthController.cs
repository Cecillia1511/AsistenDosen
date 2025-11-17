using BCrypt.Net;
using LoginApp.Api.Models;  // Pastikan ini sesuai namespace model kamu
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System.Data.SqlClient;
using System.Text.RegularExpressions;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public AuthController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [HttpPost("RegisterMahasiswa")]
    public IActionResult RegisterMahasiswa([FromBody] RegisterMahasiswaRequest request)
    {
        var result = new RegisterResponse { Success = false, Message = "" };

        using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
        try
        {
            string nama = request.Nama?.Trim() ?? "";
            string username = request.Username?.Trim() ?? "";
            string email = request.Email?.Trim().ToLower() ?? "";
            string password = request.Password ?? "";

            // Validasi
            if (string.IsNullOrWhiteSpace(nama) || string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                result.Message = "Semua field harus diisi!";
                return BadRequest(result);
            }

            if (password.Length <= 4)
            {
                result.Message = "Password minimal 5 karakter!";
                return BadRequest(result);
            }

            if (!email.EndsWith("@stu.untar.ac.id"))
            {
                result.Message = "Email harus berakhiran @stu.untar.ac.id!";
                return BadRequest(result);
            }

            // === Extract NIM dari email ===
            string nim = "";
            try
            {
                // ambil angka terakhir sebelum @
                var localPart = email.Split('@')[0]; // "cecillia.825220069"
                var parts = localPart.Split('.');
                nim = parts.Last(); // "825220069"
            }
            catch
            {
                result.Message = "Format email tidak valid untuk ekstrak NIM.";
                return BadRequest(result);
            }

            con.Open();

            // Cek username sudah ada atau belum
            var checkCmd = new SqlCommand(@"
            SELECT COUNT(*) FROM [User] WHERE Username = @username", con);
            checkCmd.Parameters.AddWithValue("@username", username);

            int existingCount = (int)checkCmd.ExecuteScalar();
            if (existingCount > 0)
            {
                result.Message = "UserName sudah terdaftar!";
                return BadRequest(result);
            }

            string hashedPassword = BCrypt.Net.BCrypt.HashPassword(password);

            // Insert ke tabel User dan ambil User_ID
            var insertUserCmd = new SqlCommand(@"
            INSERT INTO [User] (Nama, Username, Password, Email, Role_ID) 
            VALUES (@nama, @username, @password, @email, @roleId);
            SELECT CAST(SCOPE_IDENTITY() as int);", con);

            insertUserCmd.Parameters.AddWithValue("@nama", nama);
            insertUserCmd.Parameters.AddWithValue("@username", username);
            insertUserCmd.Parameters.AddWithValue("@password", hashedPassword);
            insertUserCmd.Parameters.AddWithValue("@email", email);
            insertUserCmd.Parameters.AddWithValue("@roleId", 5);

            int newUserId = (int)insertUserCmd.ExecuteScalar();

            // Insert ke tabel Mahasiswa pakai NIM dari email
            var insertMhsCmd = new SqlCommand(@"
            INSERT INTO Mahasiswa (NIM, User_ID)
            VALUES (@nim, @userId)", con);

            insertMhsCmd.Parameters.AddWithValue("@nim", nim);
            insertMhsCmd.Parameters.AddWithValue("@userId", newUserId);

            insertMhsCmd.ExecuteNonQuery();

            result.Success = true;
            result.Message = $"Akun mahasiswa {nama} berhasil dibuat! NIM: {nim}.";
            return Ok(result);
        }
        catch (SqlException ex)
        {
            Console.WriteLine($"[REGISTER MAHASISWA] SQL Error: {ex.Message}");
            result.Message = "Error database. Pastikan Username unik.";
            return StatusCode(500, result);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[REGISTER MAHASISWA] Unexpected Error: {ex.Message}");
            result.Message = "Terjadi kesalahan server. Coba lagi nanti.";
            return StatusCode(500, result);
        }
    }



    [HttpPost("LoginMahasiswa")]
    public IActionResult LoginMahasiswa([FromBody] MahasiswaLoginRequest request)
    {
        var result = new RegisterResponse { Success = false, Message = "" };

        using var con = new SqlConnection(_configuration.GetConnectionString("AsistenDosen"));
        try
        {
            string username = request.Username?.Trim() ?? "";
            string password = request.Password ?? "";

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                result.Message = "Username dan password wajib diisi!";
                return BadRequest(result);
            }

            con.Open();

            // Cari user mahasiswa (Role_ID = 5)
            var cmd = new SqlCommand(@"
            SELECT TOP 1 * FROM [User] 
            WHERE Username = @username AND Role_ID = 5", con);
            cmd.Parameters.AddWithValue("@username", username);

            using var reader = cmd.ExecuteReader();

            if (!reader.Read())
            {
                result.Message = "Mahasiswa tidak ditemukan!";
                return Unauthorized(result);
            }

            string storedHashedPassword = reader["Password"].ToString();
            bool isValid = BCrypt.Net.BCrypt.Verify(password, storedHashedPassword);

            if (!isValid)
            {
                result.Message = "Password salah!";
                return Unauthorized(result);
            }

            // Ambil data user
            var mahasiswaData = new
            {
                User_ID = Convert.ToInt32(reader["User_ID"]),
                Nama = reader["Nama"].ToString(),
                Username = reader["Username"].ToString(),
                Email = reader["Email"].ToString(),
                Role = "Mahasiswa"
            };

            return Ok(new
            {
                Success = true,
                Message = "Login berhasil!",
                Data = mahasiswaData
            });
        }
        catch (SqlException ex)
        {
            Console.WriteLine($"[LOGIN MAHASISWA] SQL Error: {ex.Message}");
            result.Message = "Error database.";
            return StatusCode(500, result);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[LOGIN MAHASISWA] Unexpected Error: {ex.Message}");
            result.Message = "Terjadi kesalahan server.";
            return StatusCode(500, result);
        }
    }

}
