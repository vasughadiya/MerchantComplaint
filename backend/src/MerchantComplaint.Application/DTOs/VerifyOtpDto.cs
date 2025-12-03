using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MerchantComplaint.Application.DTOs
{
    public class VerifyOtpDto
    {
        public string ContactNumber { get; set; }
        public string Otp { get; set; }
    }
}
