using AsistenDosen.Maui.Models;
using AsistenDosen.MAUI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AsistenDosen.MAUI.Services
{
    public interface IJadwalService
    {
        Task<List<JadwalOption>> GetMataKuliahAsync();
        Task<List<JadwalTampil>> GetJadwalByTahunAsync(string tahunId);
        Task<List<JadwalOption>> GetDosenAsync();
        Task<List<JadwalOption>> GetHariAsync();
        Task<List<JadwalOption>> GetWaktuAsync();
        Task<List<JadwalOption>> GetRuanganAsync();
        Task<List<JadwalOption>> GetKelasAsync();
        Task<(bool Success, string Message)> SimpanJadwalAsync(JadwalInputModel jadwal);
        Task<List<Asisten>> GetAsistenApproved(int jadwalID);
        Task<List<JadwalTampil>> GetJadwalWithAsistenByTahunAsync(string tahunId);
        Task<List<JadwalTampil>> GetJadwalAkademikByTahunAsync(string tahunId);
        Task<List<MatkulItem>> GetJadwalMengajarAsync(string nim);
    }

    public class Asisten
    {
        public string NIM { get; set; }
        public string Nama { get; set; }
    }

}
