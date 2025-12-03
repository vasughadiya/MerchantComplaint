using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MerchantComplaint.Domain.Entities
{
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(255)]
        public string Username { get; set; }

        [Required]
        public string PasswordHash { get; set; }

        [Required]
        [StringLength(255)]
        public string Email { get; set; }

        [Required]
        [StringLength(255)]
        public string FullName { get; set; }

        [Required]
        [StringLength(50)]
        public string Role { get; set; } // "Admin", "SupportAgent"

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        public DateTime? LastLoginAt { get; set; }

        // Navigation property
        public ICollection<Complaint> AssignedComplaints { get; set; } = new List<Complaint>();
    }
}