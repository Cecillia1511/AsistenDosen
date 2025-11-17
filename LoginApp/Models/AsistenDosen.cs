namespace LoginApp.Api.Models
{
    public class AsistenDosen
    {
    }

    public class CheckInRequest
    {
        public string NIM { get; set; }
        public int Jadwal_ID { get; set; }
        public string? Partner { get; set; }
    }

    public class CheckOutRequest
    {
        public string NIM { get; set; }
        public int Jadwal_ID { get; set; }
        public string? Materi { get; set; }
        public string? Partner { get; set; }
        public string? StatusHadir { get; set; }
        public string? KeteranganKP { get; set; }
    }

    public class ApproveRequest
    {
        public string Status { get; set; } = string.Empty;
        public string ApprovedBy { get; set; } = string.Empty;
    }

}
