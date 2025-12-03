using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MerchantComplaint.Application.DTOs
{
    public class TicketFilterDto
    {
        public string? Status { get; set; }
        public string? Priority { get; set; }
        public string? SearchTerm { get; set; }
    }
}