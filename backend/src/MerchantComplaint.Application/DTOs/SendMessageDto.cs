using System.ComponentModel.DataAnnotations;

namespace MerchantComplaint.Application.DTOs
{
    public class SendMessageDto
    {
        [Required]
        public int ComplaintId { get; set; }
        
        [Required]
        [StringLength(2000)]
        public string Message { get; set; } = string.Empty;
    }
}