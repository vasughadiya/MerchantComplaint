using System.ComponentModel.DataAnnotations;
using System;
using System.Collections.Generic;

namespace MerchantComplaint.Domain.Entities
{
    public class Merchant
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(255)]
        public string MerchantName { get; set; }

        [StringLength(255)]
        public string? MerchantId { get; set; }

        [Required]
        [StringLength(20)]
        public string ContactNumber { get; set; }

        [StringLength(255)]
        public string? Email { get; set; }

        [StringLength(255)]
        public string? BusinessName { get; set; }

        [StringLength(255)]
        public string? BusinessType { get; set; }

        public string? BusinessAddress { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastLogin { get; set; }
        public bool IsActive { get; set; } = true;

        [StringLength(10)]
        public string? Otp { get; set; }
        public DateTime? OtpExpiry { get; set; }

        // Navigation properties
        public ICollection<DeviceOrder> DeviceOrders { get; set; } = new List<DeviceOrder>();
        public ICollection<Complaint> Complaints { get; set; } = new List<Complaint>();
    }
}
