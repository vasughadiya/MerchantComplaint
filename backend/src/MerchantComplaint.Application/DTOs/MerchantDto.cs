using System;

namespace MerchantComplaint.Application.DTOs
{
    public class MerchantDto
    {
        public int Id { get; set; }
        public string MerchantName { get; set; }
        public string ContactNumber { get; set; }
        public string Email { get; set; }
        public string BusinessType { get; set; }
        public bool IsActive { get; set; }
        public int TotalTickets { get; set; }
        public int OpenTickets { get; set; }
        public int ResolvedTickets { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastTicketDate { get; set; }
    }
}