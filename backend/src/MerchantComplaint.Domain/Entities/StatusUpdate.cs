using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MerchantComplaint.Domain.Entities
{
    public class StatusUpdate
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("Complaint")]
        public int ComplaintId { get; set; }
        public Complaint Complaint { get; set; }

        [Required]
        [StringLength(50)]
        public string Status { get; set; }

        public string? Notes { get; set; }

        [ForeignKey("UpdatedByUser")]
        public int? UpdatedByUserId { get; set; }
        public User? UpdatedByUser { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}