namespace MerchantComplaint.Application.DTOs
{
    public class ProcessStatusRequestDto
    {
        public string Decision { get; set; } // e.g., "Approved" or "Denied"
        public string AdminNotes { get; set; }
    }
}