using System.ComponentModel.DataAnnotations;

namespace MerchantComplaint.Application.DTOs
{
    public class UpdateMerchantProfileDto
    {
        [Required]
        [StringLength(255, ErrorMessage = "Merchant name cannot exceed 255 characters")]
        public string MerchantName { get; set; }

        [StringLength(255, ErrorMessage = "Email cannot exceed 255 characters")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address")]
        public string? Email { get; set; }

        [StringLength(255, ErrorMessage = "Business name cannot exceed 255 characters")]
        public string? BusinessName { get; set; }

        [StringLength(255, ErrorMessage = "Business type cannot exceed 255 characters")]
        public string? BusinessType { get; set; }

        [StringLength(1000, ErrorMessage = "Business address cannot exceed 1000 characters")]
        public string? BusinessAddress { get; set; }
    }
}