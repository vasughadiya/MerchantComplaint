using System;

namespace MerchantComplaint.Application.DTOs
{
    public class StatusUpdateDto
    {
        public string Status { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}