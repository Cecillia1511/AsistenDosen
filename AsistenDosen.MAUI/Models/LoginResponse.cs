using AsistenDosen.MAUI.Models;

namespace AsistenDosen.Maui.Models
{
    public class LoginResponse
    {
        public int StatusCode { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
        public User Data { get; set; }
    }

    public class LoginResponseMHS
    {
        public int StatusCode { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
        public Mahasiswa? Data { get; set; }

    }

    public class LoginResult
    {
        public bool IsSuccess { get; set; }
        public string Token { get; set; } = string.Empty;
        public string Gmail { get; set; } = string.Empty;
    }
}
