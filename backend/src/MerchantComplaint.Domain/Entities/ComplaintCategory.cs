using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MerchantComplaint.Domain.Entities
{
    public class ComplaintCategory
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(255)]
        public string Name { get; set; }

        public string? Description { get; set; }
        public int? SlaResponseTimeHours { get; set; }
        public int SlaResolutionTimeHours { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        // Navigation properties
        public ICollection<Complaint> Complaints { get; set; } = new List<Complaint>();
    }
}