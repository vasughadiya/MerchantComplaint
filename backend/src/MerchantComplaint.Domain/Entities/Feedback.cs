using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MerchantComplaint.Domain.Entities
{
    public class Feedback
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("Complaint")]
        public int ComplaintId { get; set; }
        public Complaint Complaint { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; }

        public string? Comments { get; set; }
        
        [StringLength(50)]
        public string Status { get; set; } = "Pending"; // "Pending", "Reviewed", "Acknowledged"
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }
}