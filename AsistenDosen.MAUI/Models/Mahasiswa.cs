namespace AsistenDosen.MAUI.Models
{
    public class Mahasiswa
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class MahasiswaLoginResult
    {
        public string Token { get; set; } = string.Empty;
    }

}
