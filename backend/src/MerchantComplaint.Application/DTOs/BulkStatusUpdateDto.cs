using System.Collections.Generic;

namespace MerchantComplaint.Application.DTOs
{
    public class BulkStatusUpdateDto
    {
        public List<int> TicketIds { get; set; } = new List<int>();
        public string NewStatus { get; set; }
        public string? Notes { get; set; }
    }
}