using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MerchantComplaint.Application.DTOs
{
    public class ComplaintCreateDto
    {
        public int CategoryId { get; set; }
        public string ShortDescription { get; set; }
        public string Priority { get; set; } // "Normal" or "Urgent"
        public string? DeviceOrOrderId { get; set; }
    }
}