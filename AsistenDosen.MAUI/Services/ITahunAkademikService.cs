using AsistenDosen.Maui.Models;

namespace AsistenDosen.MAUI.Services
{
    public interface ITahunAkademikService
    {
        Task<List<JadwalOption>> GetDropdownAsync();
    }
}
