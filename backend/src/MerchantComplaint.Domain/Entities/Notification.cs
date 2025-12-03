using System;

namespace MerchantComplaint.Domain.Entities
{
    public class Notification
    {
        public int Id { get; set; }
        public int? RecipientUserId { get; set; }
        public string RecipientRole { get; set; } // e.g., Admin, Merchant, All
        public string TemplateKey { get; set; }
        public string Payload { get; set; } // JSON
        public string Status { get; set; } // PENDING, READ
        public DateTime CreatedAt { get; set; }
    }
}