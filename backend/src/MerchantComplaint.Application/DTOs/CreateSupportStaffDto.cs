namespace MerchantComplaint.Application.DTOs
{
    public class CreateSupportStaffDto
    {
        public string Username { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public string Password { get; set; }
        public string Role { get; set; } = "SupportAgent";
        public bool IsActive { get; set; } = true;
    }
}