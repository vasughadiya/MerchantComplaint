using MerchantComplaint.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MerchantComplaint.Application.DTOs
{
    public class ComplaintDetailDto
    {
        public int Id { get; set; }
        public string TicketId { get; set; }
        public string CategoryName { get; set; }
        public string ShortDescription { get; set; }
        public string Priority { get; set; }
        public string Status { get; set; }
        public string? DeviceOrderId { get; set; }
        public string? AssignedToUserName { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public ICollection<StatusUpdateDto> History { get; set; } = new List<StatusUpdateDto>();
    }
}