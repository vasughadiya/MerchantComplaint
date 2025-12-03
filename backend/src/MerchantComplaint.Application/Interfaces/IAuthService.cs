using MerchantComplaint.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MerchantComplaint.Application.Interfaces
{
    public interface IAuthService
    {
        Task<bool> RequestOtpAsync(string contactNumber);
        Task<string?> VerifyOtpAndLoginAsync(string contactNumber, string otp);
        Task<string?> AdminLoginAsync(AdminLoginDto loginDto);
        Task<string?> StaffLoginAsync(AdminLoginDto loginDto);
        Task<bool> StaffSignupAsync(CreateSupportStaffDto staffDto);
    }
}
