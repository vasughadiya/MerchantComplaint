using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Threading.Tasks;
using System.Security.Claims;
using MerchantComplaint.Application.Repositories;
using MerchantComplaint.Application.DTOs;
using System;
using System.Linq;

namespace MerchantComplaintAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MerchantsController : ControllerBase
    {
        private readonly IMerchantRepository _merchantRepository;

        public MerchantsController(IMerchantRepository merchantRepository)
        {
            _merchantRepository = merchantRepository ?? throw new ArgumentNullException(nameof(merchantRepository));
        }

        [HttpGet("test")]
        [Authorize]
        public async Task<IActionResult> TestAuth()
        {
            try
            {
                Console.WriteLine("=== MerchantsController.TestAuth called ===");
                
                // Check if User is available
                if (User == null)
                {
                    Console.WriteLine("User is null");
                    return Ok(new { message = "User is null" });
                }

                // Log all claims
                Console.WriteLine("Claims:");
                var claims = User.Claims?.ToList() ?? new List<Claim>();
                foreach (var claim in claims)
                {
                    Console.WriteLine($"  {claim.Type}: {claim.Value}");
                }

                var merchantIdClaim = User.FindFirstValue("id");
                Console.WriteLine($"Merchant ID claim: {merchantIdClaim}");
                
                if (string.IsNullOrEmpty(merchantIdClaim))
                {
                    return Ok(new { 
                        message = "No merchant ID in token", 
                        claimsCount = claims.Count,
                        claims = claims.Select(c => $"{c.Type}: {c.Value}").ToList() 
                    });
                }

                if (!int.TryParse(merchantIdClaim, out int merchantId))
                {
                    return Ok(new { message = "Invalid merchant ID format", merchantIdClaim });
                }

                Console.WriteLine($"Looking up merchant ID: {merchantId}");
                
                // Try to find the merchant
                var merchant = await _merchantRepository.GetByIdAsync(merchantId);
                Console.WriteLine($"Merchant found: {merchant != null}");
                
                return Ok(new { 
                    success = true,
                    message = "Test successful", 
                    merchantId, 
                    merchantFound = merchant != null,
                    merchantName = merchant?.MerchantName,
                    claimsCount = claims.Count
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in TestAuth: {ex}");
                return StatusCode(500, new { 
                    success = false,
                    message = ex.Message, 
                    stackTrace = ex.StackTrace?.Split('\n').Take(5).ToArray()
                });
            }
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> GetMyProfile()
        {
            try
            {
                Console.WriteLine("=== MerchantsController.GetMyProfile called ===");
                
                var merchantIdClaim = User.FindFirstValue("id");
                Console.WriteLine($"Found merchant ID claim: {merchantIdClaim}");
                
                if (string.IsNullOrEmpty(merchantIdClaim) || !int.TryParse(merchantIdClaim, out int merchantId))
                {
                    Console.WriteLine("Failed to parse merchant ID from claims");
                    return Unauthorized(new { message = "Invalid or missing merchant ID in token" });
                }

                Console.WriteLine($"Getting merchant profile for ID: {merchantId}");
                var merchant = await _merchantRepository.GetByIdAsync(merchantId);
                
                if (merchant == null)
                {
                    Console.WriteLine($"Merchant with ID {merchantId} not found in database");
                    return NotFound(new { message = "Merchant profile not found. Please contact support." });
                }

                Console.WriteLine($"Found merchant: {merchant.MerchantName}, IsActive: {merchant.IsActive}");
                
                // Check if merchant is deactivated
                if (!merchant.IsActive)
                {
                    Console.WriteLine($"Merchant {merchantId} is deactivated");
                    return Ok(new { 
                        isActive = false,
                        message = "Your merchant account has been deactivated by the administrator. Please contact support for assistance.",
                        merchantName = merchant.MerchantName,
                        contactNumber = merchant.ContactNumber
                    });
                }

                var merchantProfile = new MerchantProfileDto
                {
                    Id = merchant.Id,
                    MerchantName = merchant.MerchantName,
                    MerchantCode = merchant.MerchantId,
                    ContactNumber = merchant.ContactNumber,
                    Email = merchant.Email,
                    BusinessName = merchant.BusinessName,
                    BusinessType = merchant.BusinessType,
                    BusinessAddress = merchant.BusinessAddress,
                    IsActive = merchant.IsActive
                };

                return Ok(merchantProfile);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetMyProfile: {ex}");
                return StatusCode(500, new { message = $"Error retrieving merchant profile: {ex.Message}" });
            }
        }

        [HttpPut("me")]
        [Authorize]
        public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateMerchantProfileDto updateDto)
        {
            try
            {
                Console.WriteLine("=== MerchantsController.UpdateMyProfile called ===");
                
                if (updateDto == null)
                {
                    return BadRequest(new { message = "Profile data is required" });
                }
                
                var merchantIdClaim = User.FindFirstValue("id");
                if (string.IsNullOrEmpty(merchantIdClaim) || !int.TryParse(merchantIdClaim, out int merchantId))
                {
                    return Unauthorized(new { message = "Invalid or missing merchant ID in token" });
                }

                Console.WriteLine($"Updating profile for merchant ID: {merchantId}");
                var merchant = await _merchantRepository.GetByIdAsync(merchantId);
                
                if (merchant == null)
                {
                    Console.WriteLine($"Merchant with ID {merchantId} not found for update");
                    return NotFound(new { message = "Merchant not found" });
                }

                // Update merchant profile fields
                Console.WriteLine($"Updating merchant name from '{merchant.MerchantName}' to '{updateDto.MerchantName}'");
                
                if (!string.IsNullOrWhiteSpace(updateDto.MerchantName))
                    merchant.MerchantName = updateDto.MerchantName.Trim();
                    
                if (updateDto.Email != null)
                    merchant.Email = string.IsNullOrWhiteSpace(updateDto.Email) ? null : updateDto.Email.Trim();
                    
                if (updateDto.BusinessName != null)
                    merchant.BusinessName = string.IsNullOrWhiteSpace(updateDto.BusinessName) ? null : updateDto.BusinessName.Trim();
                    
                if (updateDto.BusinessType != null)
                    merchant.BusinessType = string.IsNullOrWhiteSpace(updateDto.BusinessType) ? null : updateDto.BusinessType.Trim();
                    
                if (updateDto.BusinessAddress != null)
                    merchant.BusinessAddress = string.IsNullOrWhiteSpace(updateDto.BusinessAddress) ? null : updateDto.BusinessAddress.Trim();
                
                merchant.UpdatedAt = DateTime.UtcNow;

                await _merchantRepository.UpdateProfileAsync(merchant);
                Console.WriteLine("Profile updated successfully");

                var updatedProfile = new MerchantProfileDto
                {
                    Id = merchant.Id,
                    MerchantName = merchant.MerchantName,
                    MerchantCode = merchant.MerchantId,
                    ContactNumber = merchant.ContactNumber,
                    Email = merchant.Email,
                    BusinessName = merchant.BusinessName,
                    BusinessType = merchant.BusinessType,
                    BusinessAddress = merchant.BusinessAddress
                };

                return Ok(updatedProfile);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in UpdateMyProfile: {ex}");
                return StatusCode(500, new { message = $"Error updating merchant profile: {ex.Message}" });
            }
        }

        [HttpGet("debug")]
        [Authorize]
        public async Task<IActionResult> DebugMerchant()
        {
            try
            {
                Console.WriteLine("=== Debug endpoint called ===");
                
                var merchantIdClaim = User.FindFirstValue("id");
                Console.WriteLine($"Merchant ID from token: {merchantIdClaim}");
                
                if (string.IsNullOrEmpty(merchantIdClaim))
                {
                    return Ok(new { message = "No merchant ID in token", user = User.Identity?.Name });
                }

                if (!int.TryParse(merchantIdClaim, out int merchantId))
                {
                    return Ok(new { message = "Invalid merchant ID format", merchantIdClaim });
                }

                // Try to get merchant by ID
                var merchant = await _merchantRepository.GetByIdAsync(merchantId);
                
                if (merchant == null)
                {
                    // If not found by ID, let's see if we can find by contact number from claims
                    var contactClaim = User.FindFirstValue("contactNumber");
                    Console.WriteLine($"Contact number from token: {contactClaim}");
                    
                    if (!string.IsNullOrEmpty(contactClaim))
                    {
                        var merchantByContact = await _merchantRepository.GetByContactNumberAsync(contactClaim);
                        return Ok(new { 
                            message = "Merchant lookup results",
                            tokenMerchantId = merchantId,
                            merchantFoundById = false,
                            contactNumber = contactClaim,
                            merchantFoundByContact = merchantByContact != null,
                            merchantByContactId = merchantByContact?.Id,
                            merchantByContactName = merchantByContact?.MerchantName
                        });
                    }
                    
                    return Ok(new { 
                        message = "Merchant not found",
                        tokenMerchantId = merchantId,
                        merchantFoundById = false
                    });
                }

                return Ok(new { 
                    message = "Merchant found",
                    merchant = new {
                        Id = merchant.Id,
                        MerchantName = merchant.MerchantName,
                        ContactNumber = merchant.ContactNumber,
                        Email = merchant.Email,
                        CreatedAt = merchant.CreatedAt,
                        UpdatedAt = merchant.UpdatedAt
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Debug endpoint error: {ex}");
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpGet("status")]
        [Authorize]
        public async Task<IActionResult> GetMerchantStatus()
        {
            try
            {
                Console.WriteLine("=== MerchantsController.GetMerchantStatus called ===");
                
                var merchantIdClaim = User.FindFirstValue("id");
                if (string.IsNullOrEmpty(merchantIdClaim) || !int.TryParse(merchantIdClaim, out int merchantId))
                {
                    return Unauthorized(new { message = "Invalid or missing merchant ID in token" });
                }

                var merchant = await _merchantRepository.GetByIdAsync(merchantId);
                if (merchant == null)
                {
                    return NotFound(new { message = "Merchant not found" });
                }

                return Ok(new { 
                    isActive = merchant.IsActive,
                    merchantName = merchant.MerchantName,
                    message = merchant.IsActive ? "Account is active" : "Account has been deactivated by administrator"
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetMerchantStatus: {ex}");
                return StatusCode(500, new { message = $"Error checking merchant status: {ex.Message}" });
            }
        }
    }
}