using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MerchantComplaint.Application.DTOs
{
    public class UpdateTicketStatusDto
    {
        public string NewStatus { get; set; }
        public string? InternalNotes { get; set; }
    }
}
