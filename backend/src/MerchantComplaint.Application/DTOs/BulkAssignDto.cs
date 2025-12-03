using System.Collections.Generic;

using System.Collections.Generic;

namespace MerchantComplaint.Application.DTOs
{
    public class BulkAssignDto
    {
        public List<int> TicketIds { get; set; } = new List<int>();
        public int AssignToUserId { get; set; }
        public string? Notes { get; set; }
    }
}