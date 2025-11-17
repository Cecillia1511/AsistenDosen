using AsistenDosen.Maui.Models;
using AsistenDosen.MAUI.Models;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using static AsistenDosen.MAUI.ViewModels.AkunAsistenDosenViewModel;

namespace AsistenDosen.MAUI.Services;

public class JadwalService : IJadwalService
{
    private readonly HttpClient _client;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly HttpClient _httpClient;

    public HttpClient HttpClient => _client;

    public JadwalService(IConfiguration configuration)
    {
        var baseUrl = configuration["ApiUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl) || !Uri.IsWellFormedUriString(baseUrl, UriKind.Absolute))
            throw new InvalidOperationException("ApiUrl is missing or invalid");

        var handler = new HttpClientHandler
        {
            // ⚠️ Development only, bypass SSL cert validation
            ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
        };

        _client = new HttpClient(handler)
        {
            BaseAddress = new Uri(baseUrl.EndsWith("/") ? baseUrl : baseUrl + "/")
        };

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
    }

    public async Task<bool> UpdateJadwalAsync(JadwalTampil jadwal)
    {
        var response = await _client.PutAsJsonAsync("api/Jadwal/jadwal-update", new
        {
            JadwalID = jadwal.JadwalID,
            KodeMK = jadwal.KodeMK,
            NamaMK = jadwal.NamaMK,
            SKS = jadwal.SKS,
            Kelas = jadwal.Kelas,
            NIP = jadwal.NIP,
            NamaDosen = jadwal.NamaDosen,
            Hari = jadwal.Hari,
            WaktuMulai = jadwal.WaktuMulai,
            WaktuSelesai = jadwal.WaktuSelesai,
            Ruangan = jadwal.Ruangan,
            Prodi = jadwal.Prodi,
            Asisten1 = jadwal.Asisten1,
            Asisten2 = jadwal.Asisten2
        });

        return response.IsSuccessStatusCode;
    }

    // 🔹 Generic method untuk dropdown options
    private async Task<List<JadwalOption>> GetOptionsAsync(string endpoint)
    {
        var response = await _client.GetAsync(endpoint);
        var raw = await response.Content.ReadAsStringAsync();

        Debug.WriteLine($"[GET {endpoint}] Status: {response.StatusCode}");
        Debug.WriteLine($"[GET {endpoint}] Body: {raw}");

        if (!response.IsSuccessStatusCode) throw new Exception($"Request gagal: {response.StatusCode}, body: {raw}");
        if (string.IsNullOrWhiteSpace(raw)) return new List<JadwalOption>();

        return JsonSerializer.Deserialize<List<JadwalOption>>(raw, _jsonOptions) ?? new List<JadwalOption>();
    }

    public Task<List<JadwalOption>> GetMataKuliahAsync() => GetOptionsAsync("MataKuliah/dropdown");
    public Task<List<JadwalOption>> GetTahunAkademikAsync() => GetOptionsAsync("TahunAkademik/dropdown");
    public Task<List<JadwalOption>> GetDosenAsync() => GetOptionsAsync("Dosen/dropdown");
    public Task<List<JadwalOption>> GetHariAsync() => GetOptionsAsync("Hari/dropdown");
    public Task<List<JadwalOption>> GetWaktuAsync() => GetOptionsAsync("Waktu/dropdown");
    public Task<List<JadwalOption>> GetRuanganAsync() => GetOptionsAsync("Ruangan/dropdown");
    public Task<List<JadwalOption>> GetKelasAsync() => GetOptionsAsync("Kelas/dropdown");

    public async Task<List<JadwalTampil>> GetJadwalByTahunAsync(string tahunId)
    {
        return await GetJadwalGenericAsync($"Jadwal/tahun/{tahunId}");
    }

    public async Task<List<JadwalTampil>> GetJadwalAkademikByTahunAsync(string tahunId)
    {
        return await GetJadwalGenericAsync($"Jadwal/tahun/{tahunId}/withAsisten");
    }

    // 🔹 Ambil jadwal untuk koordinator (dengan asisten)
    public async Task<List<JadwalTampil>> GetJadwalWithAsistenByTahunAsync(string tahunId)
    {
        return await GetJadwalGenericAsync($"Jadwal/tahun/{tahunId}/withAsisten");
    }

    // 🔹 Method internal parsing JSON menjadi JadwalTampil
    private async Task<List<JadwalTampil>> GetJadwalGenericAsync(string endpoint)
    {
        var response = await _client.GetAsync(endpoint);
        var raw = await response.Content.ReadAsStringAsync();

        Debug.WriteLine($"[DEBUG] Full JSON Response for {endpoint}: {raw}");
        if (!response.IsSuccessStatusCode) throw new Exception($"Request gagal: {response.StatusCode}, body: {raw}");
        if (string.IsNullOrWhiteSpace(raw) || raw == "[]") return new List<JadwalTampil>();

        var result = new List<JadwalTampil>();

        try
        {
            using var document = JsonDocument.Parse(raw);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Array) return result;

            foreach (var jadwalElement in root.EnumerateArray())
            {
                var jadwal = new JadwalTampil
                {
                    JadwalID = jadwalElement.GetProperty("jadwal_ID").GetInt32(),
                    KodeMK = GetJsonString(jadwalElement, new[] { "kodeMK" }),
                    NamaMK = GetJsonString(jadwalElement, new[] { "mataKuliah" }),
                    SKS = int.TryParse(GetJsonString(jadwalElement, new[] { "sks" }), out int sks) ? sks : 0,
                    Kelas = GetJsonString(jadwalElement, new[] { "kelas" }),
                    NIP = GetJsonString(jadwalElement, new[] { "nip" }),
                    NamaDosen = GetJsonString(jadwalElement, new[] { "dosen" }),
                    Hari = GetJsonString(jadwalElement, new[] { "hari" }),
                    WaktuMulai = FormatTime(GetJsonString(jadwalElement, new[] { "jamMulai" })),
                    WaktuSelesai = FormatTime(GetJsonString(jadwalElement, new[] { "jamSelesai" })),
                    Ruangan = GetJsonString(jadwalElement, new[] { "ruangan" }),
                    Asisten1 = string.IsNullOrWhiteSpace(GetJsonString(jadwalElement, new[] { "asisten1" }))
                    ? "-"
                    : GetJsonString(jadwalElement, new[] { "asisten1" }),

                    Asisten2 = string.IsNullOrWhiteSpace(GetJsonString(jadwalElement, new[] { "asisten2" }))
                    ? "-"
                    : GetJsonString(jadwalElement, new[] { "asisten2" })

                };

                Debug.WriteLine($"✅ Asisten1: {jadwal.Asisten1}, Asisten2: {jadwal.Asisten2}");

                result.Add(jadwal);
            }


        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SERVICE] Error parsing JSON: {ex.Message}");
        }

        return result;
    }

    // 🔹 Helper
    private string FormatTime(string timeStr)
    {
        if (string.IsNullOrWhiteSpace(timeStr)) return "";
        if (timeStr.Length >= 5) return timeStr.Substring(0, 5);
        return timeStr;
    }

    private string GetJsonString(JsonElement element, string[] possibleNames)
    {
        foreach (var name in possibleNames)
        {
            // Cari tanpa case-sensitive
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return property.Value.ToString();
                }
            }
        }
        return "-";
    }


    // 🔹 Simpan jadwal
    public async Task<(bool Success, string Message)> SimpanJadwalAsync(JadwalInputModel jadwal)
    {
        var endpoint = "Jadwal/Input";
        var response = await _client.PostAsJsonAsync(endpoint, jadwal);
        var content = await response.Content.ReadAsStringAsync();
        return (response.IsSuccessStatusCode, content);
    }

    // 🔹 Ambil daftar asisten yang sudah approved (pakai endpoint withAsisten)
    public async Task<List<Asisten>> GetAsistenApproved(int jadwalID)
    {
        try
        {
            var result = await _client.GetFromJsonAsync<List<Asisten>>($"Jadwal/tahun/{jadwalID}/withAsisten");
            return result ?? new List<Asisten>();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SERVICE] GetAsistenApproved error: {ex.Message}");
            return new List<Asisten>();
        }
    }

    public async Task<List<MatkulItem>> GetJadwalMengajarAsync(string nim)
    {
        try
        {
            var url = $"https://localhost:44356/api/asistendosen/approved-jadwal/{nim}";
            Debug.WriteLine($"[DEBUG] Memuat jadwal dari: {url}");

            var response = await _client.GetFromJsonAsync<ApiResponse<List<MatkulItem>>>(url);

            if (response?.StatusCode == 200 && response.Data != null)
                return response.Data;

            return new List<MatkulItem>();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"❌ Error GetJadwalMengajarAsync: {ex.Message}");
            return new List<MatkulItem>();
        }
    }
}
