using System;

namespace MerchantComplaint.Application.DTOs
{
    public class FeedbackDto
    {
        public int Id { get; set; }
        public int ComplaintId { get; set; }
        public string TicketId { get; set; }
        public string MerchantName { get; set; }
        public int Rating { get; set; }
        public string? Comments { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Status { get; set; } // "Pending", "Reviewed", "Acknowledged"
    }
}