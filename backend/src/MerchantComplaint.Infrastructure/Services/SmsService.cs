using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MerchantComplaint.Application.Interfaces;
using System.Threading.Tasks;

namespace MerchantComplaint.Infrastructure.Services
{
    public class SmsService : ISmsService
    {
        public Task SendOtpAsync(string contactNumber, string otp)
        {
            // In a real application, this would use Twilio, etc. to send an SMS.
            // For now, we'll just simulate it. You can check the console output.
            System.Console.WriteLine($"-----> SMS to {contactNumber}: Your OTP is {otp} <-----");
            return Task.CompletedTask;
        }
    }
}