using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace AsistenDosen.MAUI.Services
{
    public class UserService
    {
        private readonly HttpClient _client;

        public UserService()
        {
            _client = new HttpClient
            {
                BaseAddress = new Uri("https://localhost:44356/") // sesuaikan dengan base API kamu
            };
        }

        public async Task<string> GetNamaByNimAsync(string nim)
        {
            try
            {
                var response = await _client.GetFromJsonAsync<UserNamaResponse>($"api/Users/nama/nim/{nim}");
                return response?.Name;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error ambil nama: {ex.Message}");
                return null;
            }
        }

        private class UserNamaResponse
        {
            public string Name { get; set; }
        }
    }
}
