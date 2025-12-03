using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MerchantComplaint.Domain.Entities
{
    public class ChatMessage
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("Complaint")]
        public int ComplaintId { get; set; }
        public Complaint Complaint { get; set; }

        [Required]
        public int SenderId { get; set; }

        [Required]
        [StringLength(50)]
        public string SenderType { get; set; } // "Merchant", "Admin", "Agent"

        [Required]
        public string Message { get; set; }

        public bool IsRead { get; set; } = false;
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Optional: For file attachments in chat
        public string? AttachmentUrl { get; set; }
        public string? AttachmentName { get; set; }
    }
}