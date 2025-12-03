using System;

namespace MerchantComplaint.Application.DTOs
{
    public class ChatMessageDto
    {
        public int Id { get; set; }
        public int ComplaintId { get; set; }
        public int SenderId { get; set; }
        public string SenderType { get; set; } = string.Empty;
        public string SenderName { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? AttachmentUrl { get; set; }
        public string? AttachmentName { get; set; }
    }
}