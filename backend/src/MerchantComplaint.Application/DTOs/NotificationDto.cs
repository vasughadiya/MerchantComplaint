using System;

namespace MerchantComplaint.Application.DTOs
{
    public class NotificationDto
    {
        public int Id { get; set; }
        public int? RecipientUserId { get; set; }
        public string? RecipientRole { get; set; }
        public string? TemplateKey { get; set; }
        public string? Payload { get; set; }
        public string Status { get; set; } = "PENDING";
        public DateTime CreatedAt { get; set; }
    }
}