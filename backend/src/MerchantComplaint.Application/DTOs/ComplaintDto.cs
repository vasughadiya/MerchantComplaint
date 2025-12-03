using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MerchantComplaint.Application.DTOs
{
    public class ComplaintDto
    {
        public int Id { get; set; }
        public string TicketId { get; set; }
        public string MerchantName { get; set; }
        public int CategoryId { get; set; }
        public string ShortDescription { get; set; }
        public string Priority { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ResolvedAt { get; set; }
    }
}