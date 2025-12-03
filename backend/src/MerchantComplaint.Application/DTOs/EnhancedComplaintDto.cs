using System;

namespace MerchantComplaint.Application.DTOs
{
    public class EnhancedComplaintDto
    {
        public int Id { get; set; }
        public string TicketId { get; set; }
        public string MerchantName { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public string ShortDescription { get; set; }
        public string Priority { get; set; }
        public string Status { get; set; }
        public string? DeviceOrderId { get; set; }
        public int? AssignedToUserId { get; set; }
        public string? AssignedToUserName { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public DateTime? SlaBreachTime { get; set; }
        public bool IsSlaBreached { get; set; }
        public string SlaStatus { get; set; } // "N/A", "On Time", "Breached"
    }
}