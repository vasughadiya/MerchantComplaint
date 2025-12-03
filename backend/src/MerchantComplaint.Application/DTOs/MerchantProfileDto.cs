namespace MerchantComplaint.Application.DTOs
{
    public class MerchantProfileDto
    {
        public int Id { get; set; }
        public string MerchantName { get; set; }
        public string? MerchantCode { get; set; }
        public string ContactNumber { get; set; }
        public string? Email { get; set; }
        public string? BusinessName { get; set; }
        public string? BusinessType { get; set; }
        public string? BusinessAddress { get; set; }
        public bool IsActive { get; set; }
    }
}