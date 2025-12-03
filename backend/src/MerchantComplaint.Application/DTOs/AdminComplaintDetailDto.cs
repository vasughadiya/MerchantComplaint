using System;
using System.Collections.Generic;

namespace MerchantComplaint.Application.DTOs
{
    public class AdminComplaintDetailDto
    {
        public int Id { get; set; }
        public string TicketId { get; set; }
        public string Status { get; set; }
        public string Priority { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public string ShortDescription { get; set; }
        
        // Merchant Details
        public int MerchantId { get; set; }
        public string MerchantName { get; set; }
        public string MerchantContactNumber { get; set; }
        
        // Assignment Details
        public int? AssignedToUserId { get; set; }
        public string? AssignedToUserName { get; set; }
        
        // Device/Order Information
        public string? DeviceOrderId { get; set; }
        
        // History
        public ICollection<StatusUpdateDto> History { get; set; } = new List<StatusUpdateDto>();
    }

}