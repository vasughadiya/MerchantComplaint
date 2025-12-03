using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;

namespace MerchantComplaint.Domain.Entities
{
    public class Complaint
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string TicketId { get; set; }

        [ForeignKey("Merchant")]
        public int MerchantId { get; set; }
        public Merchant Merchant { get; set; }

        [ForeignKey("DeviceOrder")]
        public int? DeviceOrderId { get; set; }
        public DeviceOrder? DeviceOrder { get; set; }

        [ForeignKey("Category")]
        public int CategoryId { get; set; }
        public ComplaintCategory Category { get; set; }

        [Required]
        public string ShortDescription { get; set; }

        [Required]
        [StringLength(20)]
        public string Priority { get; set; } // "Normal", "Urgent"

        [Required]
        [StringLength(50)]
        public string Status { get; set; } // "Open", "In-Progress", "Resolved", "Closed"

        [ForeignKey("AssignedToUser")]
        public int? AssignedToUserId { get; set; }
        public User? AssignedToUser { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ResolvedAt { get; set; }
        public DateTime? SlaBreachTime { get; set; }

        // Navigation properties
        public ICollection<StatusUpdate> StatusUpdates { get; set; } = new List<StatusUpdate>();
        public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
        public ICollection<ChatMessage> ChatMessages { get; set; } = new List<ChatMessage>();
        public Feedback? Feedback { get; set; }
    }
}