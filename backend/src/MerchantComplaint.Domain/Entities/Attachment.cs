using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MerchantComplaint.Domain.Entities
{
    public class Attachment
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("Complaint")]
        public int ComplaintId { get; set; }
        public Complaint Complaint { get; set; }

        [Required]
        [StringLength(1024)]
        public string FilePath { get; set; }

        [Required]
        [StringLength(255)]
        public string FileName { get; set; }

        [StringLength(100)]
        public string? FileType { get; set; }

        [ForeignKey("UploadedByUser")]
        public int? UploadedByUserId { get; set; }
        public User? UploadedByUser { get; set; }

        [ForeignKey("UploadedByMerchant")]
        public int? UploadedByMerchantId { get; set; }
        public Merchant? UploadedByMerchant { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}