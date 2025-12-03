namespace MerchantComplaint.Application.DTOs
{
    public class CustomerSignUpDto
    {
        public string Name { get; set; }
        public string ContactNumber { get; set; }
        public string? BusinessName { get; set; }
        public string? BusinessAddress { get; set; }
    }
}