// FileName: src/MerchantComplaintAPI/Controllers/AdminController.cs
using MerchantComplaint.Application.DTOs;
using MerchantComplaint.Application.Interfaces;
using MerchantComplaint.Application.Repositories;
using MerchantComplaint.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Data;
using Dapper;
using System;
using System.Linq;

namespace MerchantComplaintAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AdminController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IAdminService _adminService;
        private readonly IUserRepository _userRepository;
        private readonly INotificationRepository _notificationRepository;
        private readonly IStatusRequestRepository _statusRequestRepository;
        private readonly IMerchantRepository _merchantRepository;
        private readonly IDbConnection _dbConnection;

        public AdminController(IAuthService authService, IAdminService adminService, IUserRepository userRepository, INotificationRepository notificationRepository, IStatusRequestRepository statusRequestRepository, IMerchantRepository merchantRepository, IDbConnection dbConnection)
        {
            _authService = authService;
            _adminService = adminService;
            _userRepository = userRepository;
            _notificationRepository = notificationRepository;
            _statusRequestRepository = statusRequestRepository;
            _merchantRepository = merchantRepository;
            _dbConnection = dbConnection;
        }

        #region Authentication
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] AdminLoginDto loginDto)
        {
            var token = await _authService.AdminLoginAsync(loginDto);
            if (token == null) return Unauthorized("Invalid username or password.");
            return Ok(new { Token = token });
        }
        #endregion

        #region Dashboard
        [HttpGet("dashboard/metrics")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> GetDashboardMetrics()
        {
            var metrics = await _adminService.GetDashboardMetricsAsync();
            return Ok(metrics);
        }
        #endregion

        #region Ticket Management
        [HttpGet("tickets")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> GetAllTickets([FromQuery] EnhancedTicketFilterDto filter)
        {
            try
            {
                // Add debugging for merchant filtering
                Console.WriteLine($"=== AdminController.GetAllTickets called ===");
                Console.WriteLine($"Filter details:");
                Console.WriteLine($"  Status: {filter.Status}");
                Console.WriteLine($"  Priority: {filter.Priority}");
                Console.WriteLine($"  SearchTerm: {filter.SearchTerm}");
                Console.WriteLine($"  MerchantId: {filter.MerchantId}");
                Console.WriteLine($"  Page: {filter.Page}");
                Console.WriteLine($"  PageSize: {filter.PageSize}");

                var tickets = await _adminService.GetAllComplaintsWithPaginationAsync(filter);
                
                Console.WriteLine($"Retrieved {tickets.Data?.Count() ?? 0} tickets out of {tickets.TotalRecords} total");
                if (filter.MerchantId.HasValue)
                {
                    Console.WriteLine($"Merchant filter applied: {filter.MerchantId}");
                    // Log the first few ticket merchant IDs to verify filtering
                    var sampleTickets = tickets.Data?.Take(3).ToList();
                    if (sampleTickets?.Any() == true)
                    {
                        Console.WriteLine("Sample tickets:");
                        foreach (var ticket in sampleTickets)
                        {
                            Console.WriteLine($"  Ticket ID: {ticket.Id}, Merchant: {ticket.MerchantName}");
                        }
                    }
                }

                return Ok(tickets);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetAllTickets: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                return StatusCode(500, new { Message = $"Error retrieving tickets: {ex.Message}" });
            }
        }

        [HttpGet("tickets/legacy")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> GetAllTicketsLegacy([FromQuery] TicketFilterDto filter)
        {
            var tickets = await _adminService.GetAllComplaintsAsync(filter);
            return Ok(tickets);
        }

        [HttpGet("tickets/{id}")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> GetTicketById(int id)
        {
            var ticketDetails = await _adminService.GetComplaintDetailsForAdminAsync(id);

            if (ticketDetails == null)
            {
                return NotFound(new { Message = $"Ticket with ID {id} not found." });
            }

            return Ok(ticketDetails);
        }

        [HttpPut("tickets/{id}/status")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> UpdateTicketStatus(int id, [FromBody] UpdateTicketStatusDto statusUpdateDto)
        {
            var adminUserId = GetCurrentUserId();
            if (adminUserId == null) return Unauthorized();

            var success = await _adminService.UpdateTicketStatusAsync(id, statusUpdateDto, adminUserId.Value);

            if (!success)
            {
                return NotFound(new { Message = $"Ticket with ID {id} not found." });
            }

            return Ok(new { Message = $"Ticket {id} status updated to {statusUpdateDto.NewStatus}." });
        }

        [HttpPut("tickets/{id}/assign")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AssignTicket(int id, [FromBody] AssignTicketDto assignDto)
        {
            var adminUserId = GetCurrentUserId();
            if (adminUserId == null) return Unauthorized();

            var success = await _adminService.AssignTicketAsync(id, assignDto.AssignToUserId, adminUserId.Value);

            if (!success)
            {
                return NotFound(new { Message = $"Ticket with ID {id} or User with ID {assignDto.AssignToUserId} not found." });
            }

            return Ok(new { Message = $"Ticket {id} assigned successfully to user {assignDto.AssignToUserId}." });
        }

        [HttpPut("tickets/bulk-assign")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> BulkAssignTickets([FromBody] BulkAssignDto bulkAssignDto)
        {
            var adminUserId = GetCurrentUserId();
            if (adminUserId == null) return Unauthorized();

            var success = await _adminService.BulkAssignTicketsAsync(bulkAssignDto.TicketIds, bulkAssignDto.AssignToUserId, adminUserId.Value);
            
            if (!success)
            {
                return BadRequest(new { Message = "Failed to assign tickets. Please check if all ticket IDs and user ID are valid." });
            }

            return Ok(new { Message = $"{bulkAssignDto.TicketIds.Count} tickets assigned successfully." });
        }

        [HttpPut("tickets/bulk-status")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> BulkUpdateTicketStatus([FromBody] BulkStatusUpdateDto bulkStatusDto)
        {
            var adminUserId = GetCurrentUserId();
            if (adminUserId == null) return Unauthorized();

            var success = await _adminService.BulkUpdateTicketStatusAsync(bulkStatusDto.TicketIds, bulkStatusDto.NewStatus, adminUserId.Value);
            
            if (!success)
            {
                return BadRequest(new { Message = "Failed to update ticket statuses. Please check if all ticket IDs are valid." });
            }

            return Ok(new { Message = $"{bulkStatusDto.TicketIds.Count} tickets updated to {bulkStatusDto.NewStatus}." });
        }
        #endregion

        #region Category Management
        [HttpGet("categories")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> GetCategories()
        {
            var categories = await _adminService.GetCategoriesAsync();
            return Ok(categories);
        }

        [HttpPost("categories")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateCategory([FromBody] CreateCategoryDto categoryDto)
        {
            var success = await _adminService.CreateCategoryAsync(categoryDto);
            
            if (!success)
            {
                return BadRequest(new { Message = "Failed to create category." });
            }

            return Ok(new { Message = "Category created successfully." });
        }

        [HttpPut("categories/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateCategory(int id, [FromBody] CreateCategoryDto categoryDto)
        {
            var success = await _adminService.UpdateCategoryAsync(id, categoryDto);
            
            if (!success)
            {
                return NotFound(new { Message = $"Category with ID {id} not found." });
            }

            return Ok(new { Message = "Category updated successfully." });
        }

        [HttpDelete("categories/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var success = await _adminService.DeleteCategoryAsync(id);
            
            if (!success)
            {
                return NotFound(new { Message = $"Category with ID {id} not found." });
            }

            return Ok(new { Message = "Category deleted successfully." });
        }
        #endregion

        #region Merchant Management
        [HttpGet("merchants")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> GetMerchants([FromQuery] MerchantFilterDto filter)
        {
            var merchants = await _adminService.GetMerchantsAsync(filter);
            return Ok(merchants);
        }

        [HttpGet("merchants/{id}")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> GetMerchantById(int id)
        {
            var merchant = await _adminService.GetMerchantByIdAsync(id);
            
            if (merchant == null)
            {
                return NotFound(new { Message = $"Merchant with ID {id} not found." });
            }

            return Ok(merchant);
        }

        [HttpPut("merchants/{id}/status")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateMerchantStatus(int id, [FromBody] UpdateMerchantStatusDto statusDto)
        {
            try
            {
                Console.WriteLine($"AdminController.UpdateMerchantStatus called for merchant ID: {id}, IsActive: {statusDto.IsActive}");
                
                var merchant = await _merchantRepository.GetByIdAsync(id);
                if (merchant == null)
                {
                    Console.WriteLine($"Merchant with ID {id} not found");
                    return NotFound(new { Message = $"Merchant with ID {id} not found." });
                }

                Console.WriteLine($"Found merchant: {merchant.MerchantName}, current IsActive: {merchant.IsActive}");

                merchant.IsActive = statusDto.IsActive;
                merchant.UpdatedAt = DateTime.UtcNow;

                await _merchantRepository.UpdateStatusAsync(merchant);
                
                Console.WriteLine($"Merchant status updated successfully to: {statusDto.IsActive}");

                return Ok(new { Message = $"Merchant status updated successfully. Merchant is now {(statusDto.IsActive ? "active" : "inactive")}." });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating merchant status: {ex}");
                return StatusCode(500, new { Message = $"Error updating merchant status: {ex.Message}" });
            }
        }
        #endregion

        #region Support Staff Management
        [HttpGet("support-staff")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetSupportStaff()
        {
            var supportStaff = await _adminService.GetSupportStaffAsync();
            return Ok(supportStaff);
        }

        [HttpGet("users/support-agents")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetSupportAgents()
        {
            var agents = await _userRepository.GetSupportAgentsAsync();
            return Ok(agents);
        }

        [HttpPost("support-staff")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateSupportStaff([FromBody] CreateSupportStaffDto staffDto)
        {
            var success = await _adminService.CreateSupportStaffAsync(staffDto);
            
            if (!success)
            {
                return BadRequest(new { Message = "Failed to create support staff. Username or email may already exist." });
            }

            return Ok(new { Message = "Support staff created successfully." });
        }

        [HttpPut("support-staff/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateSupportStaff(int id, [FromBody] CreateSupportStaffDto staffDto)
        {
            var success = await _adminService.UpdateSupportStaffAsync(id, staffDto);
            
            if (!success)
            {
                return NotFound(new { Message = $"Support staff with ID {id} not found." });
            }

            return Ok(new { Message = "Support staff updated successfully." });
        }

        [HttpPut("support-staff/{id}/activate")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ActivateSupportStaff(int id)
        {
            try
            {
                var user = await _userRepository.GetByIdAsync(id);
                if (user == null || (user.Role != "Admin" && user.Role != "SupportAgent"))
                {
                    return NotFound(new { Message = $"Support staff with ID {id} not found." });
                }

                // Update user status
                user.IsActive = true;
                user.UpdatedAt = DateTime.UtcNow;
                
                var success = await _userRepository.UpdateAsync(user);
                if (!success)
                {
                    return BadRequest(new { Message = "Failed to activate support staff." });
                }

                return Ok(new { Message = "Support staff activated successfully." });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error activating support staff: {ex.Message}");
                return StatusCode(500, new { Message = $"Error activating support staff: {ex.Message}" });
            }
        }

        [HttpDelete("support-staff/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeactivateSupportStaff(int id)
        {
            var success = await _adminService.DeactivateSupportStaffAsync(id);
            
            if (!success)
            {
                return NotFound(new { Message = $"Support staff with ID {id} not found." });
            }

            return Ok(new { Message = "Support staff deactivated successfully." });
        }
        #endregion

        #region Feedback Management
        [HttpGet("feedback")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> GetFeedback([FromQuery] FeedbackFilterDto filter)
        {
            var feedback = await _adminService.GetFeedbackAsync(filter);
            return Ok(feedback);
        }

        [HttpPut("feedback/{id}/status")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> UpdateFeedbackStatus(int id, [FromBody] UpdateFeedbackStatusDto statusDto)
        {
            var success = await _adminService.UpdateFeedbackStatusAsync(id, statusDto.Status);
            
            if (!success)
            {
                return NotFound(new { Message = $"Feedback with ID {id} not found." });
            }

            return Ok(new { Message = "Feedback status updated successfully." });
        }
        #endregion

        #region Status Requests
        [HttpGet("status-requests")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> GetStatusRequests()
        {
            var requests = await _adminService.GetStatusRequestsAsync();
            return Ok(requests);
        }

        [HttpGet("status-requests/{id}")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> GetStatusRequestById(int id)
        {
            var req = await _adminService.GetStatusRequestByIdAsync(id);
            if (req == null) return NotFound(new { Message = "Status request not found." });
            return Ok(req);
        }

        [HttpPost("status-requests/{id}/process")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> ProcessStatusRequest(int id, [FromBody] ProcessStatusRequestDto dto)
        {
            var adminId = GetCurrentUserId();
            if (adminId == null) return Unauthorized();

            var success = await _adminService.ProcessStatusRequestAsync(id, adminId.Value, dto.Decision, dto.AdminNotes);
            if (!success) return BadRequest(new { Message = "Failed to process status request." });
            return Ok(new { Message = "Request processed." });
        }
        #endregion

        #region Debug (Admin only)
        [HttpGet("debug/notifications")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DebugNotifications()
        {
            var items = await _notificationRepository.GetByRecipientAsync(null, null);
            return Ok(items);
        }

        [HttpGet("debug/status-requests")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DebugStatusRequests()
        {
            var items = await _statusRequestRepository.GetAllAsync();
            return Ok(items);
        }

        [HttpPost("debug/fix-password-hashes")]
        public async Task<IActionResult> FixPasswordHashes()
        {
            try
            {
                Console.WriteLine("=== Fixing Password Hashes ===");
                
                var results = new List<object>();

                // Fix admin user
                var adminUser = await _userRepository.GetByUsernameAsync("admin");
                if (adminUser != null)
                {
                    var newAdminHash = BCrypt.Net.BCrypt.HashPassword("admin123");
                    adminUser.PasswordHash = newAdminHash;
                    adminUser.UpdatedAt = DateTime.UtcNow;
                    await _userRepository.UpdateAsync(adminUser);
                    
                    results.Add(new { 
                        Username = "admin", 
                        Status = "Updated", 
                        Password = "admin123",
                        NewHashPreview = newAdminHash.Substring(0, 20) + "..." 
                    });
                    Console.WriteLine("Admin password hash updated successfully");
                }
                else
                {
                    results.Add(new { Username = "admin", Status = "Not Found" });
                }

                // Fix agent1 user
                var agentUser = await _userRepository.GetByUsernameAsync("agent1");
                if (agentUser != null)
                {
                    var newAgentHash = BCrypt.Net.BCrypt.HashPassword("password123");
                    agentUser.PasswordHash = newAgentHash;
                    agentUser.UpdatedAt = DateTime.UtcNow;
                    await _userRepository.UpdateAsync(agentUser);
                    
                    results.Add(new { 
                        Username = "agent1", 
                        Status = "Updated", 
                        Password = "password123",
                        NewHashPreview = newAgentHash.Substring(0, 20) + "..." 
                    });
                    Console.WriteLine("Agent1 password hash updated successfully");
                }
                else
                {
                    results.Add(new { Username = "agent1", Status = "Not Found" });
                }

                return Ok(new 
                { 
                    Message = "Password hashes fixed successfully",
                    Results = results,
                    Instructions = "You can now login with the default credentials: admin/admin123 and agent1/password123"
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fixing password hashes: {ex.Message}");
                return StatusCode(500, new { 
                    Message = "Error fixing password hashes", 
                    Error = ex.Message 
                });
            }
        }

        [HttpGet("debug/test-merchant-filter/{merchantId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> TestMerchantFilter(int merchantId)
        {
            try
            {
                Console.WriteLine($"=== Testing merchant filter for merchantId: {merchantId} ===");

                // First, check if the merchant exists
                var merchant = await _adminService.GetMerchantByIdAsync(merchantId);
                if (merchant == null)
                {
                    return Ok(new { 
                        success = false, 
                        message = $"Merchant with ID {merchantId} not found" 
                    });
                }

                Console.WriteLine($"Merchant found: {merchant.MerchantName}");

                // Get all tickets for this merchant using direct SQL query
                const string directSql = @"
                    SELECT 
                        c.Id, c.TicketId, c.ShortDescription, c.MerchantId,
                        m.MerchantName
                    FROM Complaints c
                    JOIN Merchants m ON c.MerchantId = m.Id
                    WHERE c.MerchantId = @merchantId";

                var directTickets = await _dbConnection.QueryAsync(directSql, new { merchantId });
                Console.WriteLine($"Direct SQL found {directTickets.Count()} tickets");

                // Test the filter using the service
                var filter = new EnhancedTicketFilterDto
                {
                    MerchantId = merchantId,
                    Page = 1,
                    PageSize = 10
                };

                var serviceResult = await _adminService.GetAllComplaintsWithPaginationAsync(filter);
                Console.WriteLine($"Service result found {serviceResult.Data?.Count()} tickets");

                return Ok(new
                {
                    success = true,
                    merchant = new { 
                        Id = merchant.Id, 
                        Name = merchant.MerchantName 
                    },
                    directSqlCount = directTickets.Count(),
                    serviceResultCount = serviceResult.Data?.Count() ?? 0,
                    totalRecords = serviceResult.TotalRecords,
                    directTickets = directTickets.Select(t => new { 
                        Id = t.Id, 
                        TicketId = t.TicketId, 
                        MerchantId = t.MerchantId, 
                        MerchantName = t.MerchantName 
                    }).ToList(),
                    serviceTickets = serviceResult.Data?.Select(t => new { 
                        Id = t.Id, 
                        TicketId = t.TicketId, 
                        MerchantName = t.MerchantName 
                    }).ToList()
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in TestMerchantFilter: {ex}");
                return StatusCode(500, new { 
                    success = false, 
                    message = ex.Message 
                });
            }
        }

        [HttpGet("debug/merchants-and-tickets")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetMerchantsAndTickets()
        {
            try
            {
                // Get all merchants
                const string merchantsSql = "SELECT Id, MerchantName FROM Merchants LIMIT 10";
                var merchants = await _dbConnection.QueryAsync(merchantsSql);

                // Get all tickets with merchant info
                const string ticketsSql = @"
                    SELECT c.Id, c.TicketId, c.MerchantId, m.MerchantName 
                    FROM Complaints c 
                    JOIN Merchants m ON c.MerchantId = m.Id 
                    LIMIT 10";
                var tickets = await _dbConnection.QueryAsync(ticketsSql);

                return Ok(new
                {
                    merchants = merchants.ToList(),
                    tickets = tickets.ToList(),
                    totalMerchants = merchants.Count(),
                    totalTickets = tickets.Count()
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetMerchantsAndTickets: {ex}");
                return StatusCode(500, new { message = ex.Message });
            }
        }
        #endregion

        #region Helper Methods
        private int? GetCurrentUserId()
        {
            var adminUserIdClaim = User.FindFirstValue("id");
            if (string.IsNullOrEmpty(adminUserIdClaim) || !int.TryParse(adminUserIdClaim, out int adminUserId))
            {
                return null;
            }
            return adminUserId;
        }
        #endregion
    }
}