// FileName: src/MerchantComplaintAPI/Controllers/AuthController.cs
using MerchantComplaint.Application.DTOs;
using MerchantComplaint.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("request-otp")]
    public async Task<IActionResult> RequestOtp([FromBody] RequestOtpDto request)
    {
        var success = await _authService.RequestOtpAsync(request.ContactNumber);
        if (success)
        {
            return Ok(new { message = "OTP sent successfully." }); // lowercase 'message'
        }
        return BadRequest(new { message = "Failed to send OTP." }); // consistent error format
    }

    [HttpPost("verify-otp")]
    public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpDto request)
    {
        var token = await _authService.VerifyOtpAndLoginAsync(request.ContactNumber, request.Otp);

        if (token != null)
        {
            return Ok(new { token = token }); // lowercase 'token' for consistency
        }

        return Unauthorized(new { message = "Invalid OTP or contact number." }); // consistent error format
    }
}