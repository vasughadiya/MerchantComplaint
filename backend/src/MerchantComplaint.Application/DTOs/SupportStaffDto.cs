using System;

namespace MerchantComplaint.Application.DTOs
{
    public class SupportStaffDto
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }
        public bool IsActive { get; set; }
        public int AssignedTickets { get; set; }
        public int ResolvedTickets { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLoginAt { get; set; }
    }
}