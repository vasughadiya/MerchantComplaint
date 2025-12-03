using System;

namespace MerchantComplaint.Application.DTOs
{
    public class StatusRequestDto
    {
        public int Id { get; set; }
        public int ComplaintId { get; set; }
        public string RequestedStatus { get; set; }
        public string Notes { get; set; }
        public int RequestedByUserId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ProcessedAt { get; set; }
        public int? ProcessedByUserId { get; set; }
        public string Decision { get; set; }
        public string AdminNotes { get; set; }
    }
}