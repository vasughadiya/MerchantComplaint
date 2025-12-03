using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MerchantComplaint.Application.Interfaces
{
    public interface ISmsService
    {
        Task SendOtpAsync(string contactNumber, string otp);
    }
}
