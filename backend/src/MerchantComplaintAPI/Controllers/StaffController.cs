using MerchantComplaint.Application.DTOs;
using MerchantComplaint.Application.Interfaces;
using MerchantComplaint.Application.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Data;
using Dapper;
using System;
using System.Linq;

namespace MerchantComplaintAPI.Controllers
{
  [ApiController]
  [Route("api/[controller]")]
    public class StaffController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IAdminService _adminService;
        private readonly IUserRepository _userRepository;
        private readonly IDbConnection _dbConnection;
        private readonly INotificationService _notificationService;

        public StaffController(IAuthService authService, IAdminService adminService, IUserRepository userRepository, IDbConnection dbConnection, INotificationService notificationService)
        {
            _authService = authService;
            _adminService = adminService;
            _userRepository = userRepository;
            _dbConnection = dbConnection;
            _notificationService = notificationService;
        }

        #region Authentication
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] AdminLoginDto loginDto)
        {
            var token = await _authService.StaffLoginAsync(loginDto);
            if (token == null)
            {
                return Unauthorized(new { message = "Invalid username/password or account not active." });
            }
            return Ok(new { token = token });
        }

        [HttpPost("signup")]
        public async Task<IActionResult> Signup([FromBody] CreateSupportStaffDto signupDto)
        {
            var success = await _authService.StaffSignupAsync(signupDto);
            if (!success)
            {
                return BadRequest(new { message = "Username or email already exists." });
            }
            return Ok(new { message = "Account created successfully. Please wait for admin approval." });
        }

        /// <summary>
        /// Logout endpoint - Invalidates token on client side
        /// </summary>
        [HttpPost("logout")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public IActionResult Logout()
        {
            // In JWT-based auth, logout is primarily client-side (remove token)
            // But we can log the event for audit purposes
            var userId = GetCurrentUserId();
            Console.WriteLine($"User {userId} logged out at {DateTime.UtcNow}");

            return Ok(new { message = "Logged out successfully" });
        }
        #endregion

        #region Profile
        [HttpGet("profile")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> GetProfile()
        {
            try
            {
                Console.WriteLine("=== StaffController.GetProfile called ===");

                var userId = GetCurrentUserId();
                Console.WriteLine($"Current User ID from token: {userId}");

                if (userId == null)
                {
                    Console.WriteLine("GetProfile: No user ID found in token");
                    return Unauthorized(new { message = "No user ID found in token" });
                }

                Console.WriteLine($"Looking up user with ID: {userId.Value}");
                var user = await _userRepository.GetByIdAsync(userId.Value);
                Console.WriteLine($"User lookup result: {(user != null ? $"Found user {user.Username}" : "User not found")}");

                if (user == null)
                {
                    Console.WriteLine($"User with ID {userId.Value} not found in database");
                    return NotFound(new { message = $"User with ID {userId.Value} not found" });
                }

                Console.WriteLine($"Returning profile for user: ID={user.Id}, Username={user.Username}, FullName={user.FullName}, IsActive={user.IsActive}");

                var profileData = new
                {
                    Id = user.Id,
                    Username = user.Username ?? "N/A",
                    Email = user.Email ?? "N/A",
                    FullName = user.FullName ?? "N/A",
                    Role = user.Role ?? "N/A",
                    IsActive = user.IsActive,
                    CreatedAt = user.CreatedAt,
                    LastLoginAt = user.LastLoginAt
                };

                Console.WriteLine($"Profile data being returned: {System.Text.Json.JsonSerializer.Serialize(profileData)}");

                return Ok(profileData);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetProfile: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                return StatusCode(500, new { message = $"Error getting profile: {ex.Message}", details = ex.ToString() });
            }
        }

        [HttpPut("profile")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateStaffProfileDto profileDto)
        {
            var userId = GetCurrentUserId();
            if (userId == null) return Unauthorized();

            try
            {
                var user = await _userRepository.GetByIdAsync(userId.Value);
                if (user == null) return NotFound();

                // Check if username or email is already taken by another user
                var existingUsername = await _userRepository.GetByUsernameAsync(profileDto.Username);
                if (existingUsername != null && existingUsername.Id != userId)
                {
                    return BadRequest(new { message = "Username is already taken" });
                }

                var existingEmail = await _userRepository.GetByEmailAsync(profileDto.Email);
                if (existingEmail != null && existingEmail.Id != userId)
                {
                    return BadRequest(new { message = "Email is already taken" });
                }

                // Update user profile
                user.Username = profileDto.Username;
                user.Email = profileDto.Email;
                user.FullName = profileDto.FullName;
                user.UpdatedAt = DateTime.UtcNow;

                var success = await _userRepository.UpdateAsync(user);
                if (!success)
                {
                    return BadRequest(new { message = "Failed to update profile" });
                }

                return Ok(new { message = "Profile updated successfully" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating profile: {ex.Message}");
                return StatusCode(500, new { message = $"Error updating profile: {ex.Message}" });
            }
        }
        #endregion

        #region Dashboard & Tickets
        [HttpGet("dashboard/metrics")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> GetDashboardMetrics()
        {
            var userId = GetCurrentUserId();
            if (userId == null) return Unauthorized();

            // For support agents, show only their assigned tickets
            var userRole = User.FindFirstValue(ClaimTypes.Role);
            if (userRole == "SupportAgent")
            {
                var metrics = await GetStaffSpecificMetrics(userId.Value);
                return Ok(metrics);
            }

            // For admins, show all metrics
            var allMetrics = await _adminService.GetDashboardMetricsAsync();
            return Ok(allMetrics);
        }

        [HttpGet("dashboard/stats")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> GetDashboardStats()
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == null) return Unauthorized();

                Console.WriteLine($"=== StaffController.GetDashboardStats called for userId: {userId} ===");

                var userRole = User.FindFirstValue(ClaimTypes.Role);
                Console.WriteLine($"User role: {userRole}");

                // For support agents, show only their assigned tickets
                if (userRole == "SupportAgent")
                {
                    var staffMetrics = await GetStaffSpecificMetrics(userId.Value);

                    // Convert to the format expected by the frontend
                    return Ok(new
                    {
                        totalTickets = ((dynamic)staffMetrics).TotalTickets,
                        pendingTickets = ((dynamic)staffMetrics).OpenTickets,
                        inProgressTickets = ((dynamic)staffMetrics).InProgressTickets,
                        resolvedToday = ((dynamic)staffMetrics).TodayResolved,
                        weeklyResolved = ((dynamic)staffMetrics).ResolvedTickets, // Use total resolved as weekly for now
                        responseRate = 95, // Mock value for now
                        customerRating = 4.2 // Mock value for now
                    });
                }

                // For admins, show all system metrics but still in staff dashboard format
                var allMetrics = await _adminService.GetDashboardMetricsAsync();
                return Ok(new
                {
                    totalTickets = allMetrics.TotalTickets,
                    pendingTickets = allMetrics.OpenTickets,
                    inProgressTickets = allMetrics.InProgressTickets,
                    resolvedToday = allMetrics.ResolvedTickets,
                    weeklyResolved = allMetrics.ResolvedTickets,
                    responseRate = 98,
                    customerRating = 4.5
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetDashboardStats: {ex.Message}");
                return StatusCode(500, new { message = $"Error getting dashboard stats: {ex.Message}" });
            }
        }

        [HttpGet("tickets")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> GetAssignedTickets([FromQuery] EnhancedTicketFilterDto filter)
        {
            try
            {
                Console.WriteLine("=== StaffController.GetAssignedTickets called ===");

                var userId = GetCurrentUserId();
                Console.WriteLine($"Current User ID from token: {userId}");

                if (userId == null)
                {
                    Console.WriteLine("GetAssignedTickets: No user ID found in token");
                    return Unauthorized();
                }

                var userRole = User.FindFirstValue(ClaimTypes.Role);
                Console.WriteLine($"User role from token: {userRole}");

                // For support agents, only show their assigned tickets
                if (userRole == "SupportAgent")
                {
                    Console.WriteLine($"Setting filter.AssignedToUserId = {userId.Value}");
                    filter.AssignedToUserId = userId.Value;
                }

                Console.WriteLine($"Filter details:");
                Console.WriteLine($"  AssignedToUserId: {filter.AssignedToUserId}");
                Console.WriteLine($"  Status: {filter.Status}");
                Console.WriteLine($"  Page: {filter.Page}");
                Console.WriteLine($"  PageSize: {filter.PageSize}");

                var tickets = await _adminService.GetAllComplaintsWithPaginationAsync(filter);

                Console.WriteLine($"Retrieved tickets: Count={tickets.Data?.Count() ?? 0}, TotalRecords={tickets.TotalRecords}");

                return Ok(tickets);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetAssignedTickets: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                return StatusCode(500, new { message = $"Error getting tickets: {ex.Message}" });
            }
        }

        [HttpGet("tickets/{id}")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> GetTicketById(int id)
        {
            var userId = GetCurrentUserId();
            if (userId == null) return Unauthorized();

            var ticketDetails = await _adminService.GetComplaintDetailsForAdminAsync(id);
            if (ticketDetails == null)
            {
                return NotFound(new { message = $"Ticket with ID {id} not found." });
            }

            var userRole = User.FindFirstValue(ClaimTypes.Role);

            // For support agents, verify they are assigned to this ticket
            if (userRole == "SupportAgent" && ticketDetails.AssignedToUserId != userId.Value)
            {
                return Forbid("You can only view tickets assigned to you.");
            }

            return Ok(ticketDetails);
        }

        [HttpPut("tickets/{id}/status")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> UpdateTicketStatus(int id, [FromBody] UpdateTicketStatusDto statusUpdateDto)
        {
            var userId = GetCurrentUserId();
            if (userId == null) return Unauthorized();

            // Get ticket details first for support agents
            var userRole = User.FindFirstValue(ClaimTypes.Role);
            if (userRole == "SupportAgent")
            {
                var ticketDetails = await _adminService.GetComplaintDetailsForAdminAsync(id);
                if (ticketDetails == null || ticketDetails.AssignedToUserId != userId.Value)
                {
                    return Forbid("You can only update tickets assigned to you.");
                }
            }

            var success = await _adminService.UpdateTicketStatusAsync(id, statusUpdateDto, userId.Value);
            if (!success)
            {
                return NotFound(new { message = $"Ticket with ID {id} not found." });
            }

            return Ok(new { message = $"Ticket {id} status updated to {statusUpdateDto.NewStatus}." });
        }

        /// <summary>
        /// Get ticket history/timeline
        /// </summary>
        [HttpGet("tickets/{id}/history")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> GetTicketHistory(int id)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == null) return Unauthorized();

                var userRole = User.FindFirstValue(ClaimTypes.Role);

                // For support agents, verify they are assigned to this ticket
                if (userRole == "SupportAgent")
                {
                    var ticketDetails = await _adminService.GetComplaintDetailsForAdminAsync(id);
                    if (ticketDetails == null || ticketDetails.AssignedToUserId != userId.Value)
                    {
                        return Forbid("You can only view tickets assigned to you.");
                    }
                }

                const string sql = @"
            SELECT 
              su.Id,
              su.Status,
              su.Notes,
              su.UpdatedBy,
              su.UpdatedAt,
              u.Username as UpdatedByUsername,
              u.FullName as UpdatedByFullName
            FROM StatusUpdates su
            LEFT JOIN Users u ON su.UpdatedBy = u.Id
            WHERE su.ComplaintId = @id
            ORDER BY su.UpdatedAt DESC";

                var history = await _dbConnection.QueryAsync(sql, new { id });

                return Ok(history);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting ticket history: {ex.Message}");
                return StatusCode(500, new { message = $"Error getting ticket history: {ex.Message}" });
            }
        }

        /// <summary>
        /// Add internal note to ticket
        /// </summary>
        [HttpPost("tickets/{id}/notes")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> AddTicketNote(int id, [FromBody] AddTicketNoteDto noteDto)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == null) return Unauthorized();

                var userRole = User.FindFirstValue(ClaimTypes.Role);

                // For support agents, verify they are assigned to this ticket
                if (userRole == "SupportAgent")
                {
                    var ticketDetails = await _adminService.GetComplaintDetailsForAdminAsync(id);
                    if (ticketDetails == null || ticketDetails.AssignedToUserId != userId.Value)
                    {
                        return Forbid("You can only add notes to tickets assigned to you.");
                    }
                }

                const string sql = @"
            INSERT INTO StatusUpdates (ComplaintId, Status, Notes, UpdatedBy, UpdatedAt)
            SELECT 
              @complaintId,
              Status,
              @notes,
              @userId,
              @updatedAt
            FROM Complaints
            WHERE Id = @complaintId";

                var result = await _dbConnection.ExecuteAsync(sql, new
                {
                    complaintId = id,
                    notes = noteDto.Note,
                    userId = userId.Value,
                    updatedAt = DateTime.UtcNow
                });

                if (result > 0)
                {
                    return Ok(new { message = "Note added successfully" });
                }

                return NotFound(new { message = "Ticket not found" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error adding ticket note: {ex.Message}");
                return StatusCode(500, new { message = $"Error adding ticket note: {ex.Message}" });
            }
        }
        #endregion

        #region Notifications
        /// <summary>
        /// Get staff notifications - NEW
        /// </summary>
        [HttpGet("notifications")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> GetNotifications()
        {
            try
            {
                Console.WriteLine("=== StaffController.GetNotifications called ===");

                var userId = GetCurrentUserId();
                var role = User.FindFirstValue(ClaimTypes.Role);

                Console.WriteLine($"Getting notifications for userId={userId}, role={role}");

                if (userId == null)
                {
                    return Unauthorized(new { message = "No user ID found in token" });
                }

                var notifications = await _notificationService.GetNotificationsAsync(userId, role);
                var notificationsList = notifications?.ToList() ?? new List<NotificationDto>();

                Console.WriteLine($"Found {notificationsList.Count} notifications for staff user");

                return Ok(notificationsList);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetNotifications: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                return StatusCode(500, new { message = $"Error getting notifications: {ex.Message}" });
            }
        }

        /// <summary>
        /// Get unread notification count - NEW
        /// </summary>
        [HttpGet("notifications/unread-count")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> GetUnreadNotificationCount()
        {
            try
            {
                var userId = GetCurrentUserId();
                var role = User.FindFirstValue(ClaimTypes.Role);

                if (userId == null)
                {
                    return Unauthorized();
                }

                var notifications = await _notificationService.GetNotificationsAsync(userId, role);
                var unreadCount = notifications?.Count(n => (n.Status ?? "").ToUpper() == "PENDING") ?? 0;

                Console.WriteLine($"Unread notification count for staff userId={userId}: {unreadCount}");

                return Ok(new { unread = unreadCount });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting unread count: {ex.Message}");
                return StatusCode(500, new { unread = 0 });
            }
        }

        /// <summary>
        /// Mark notification as read - NEW
        /// </summary>
        [HttpPut("notifications/{id}/mark-read")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> MarkNotificationRead(int id)
        {
            try
            {
                Console.WriteLine($"Marking notification {id} as read");

                var success = await _notificationService.MarkReadAsync(id);

                if (!success)
                {
                    return NotFound(new { message = "Notification not found" });
                }

                return Ok(new { message = "Notification marked as read" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error marking notification as read: {ex.Message}");
                return StatusCode(500, new { message = $"Error marking notification as read: {ex.Message}" });
            }
        }

        /// <summary>
        /// Mark all notifications as read - NEW
        /// </summary>
        [HttpPut("notifications/mark-all-read")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> MarkAllNotificationsRead()
        {
            try
            {
                var userId = GetCurrentUserId();
                var role = User.FindFirstValue(ClaimTypes.Role);

                if (userId == null)
                {
                    return Unauthorized();
                }

                Console.WriteLine($"Marking all notifications as read for staff userId={userId}");

                var success = await _notificationService.MarkAllReadAsync(userId, role);

                return Ok(new { message = "All notifications marked as read" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error marking all notifications as read: {ex.Message}");
                return StatusCode(500, new { message = $"Error marking all notifications as read: {ex.Message}" });
            }
        }
        #endregion

        #region Helper Methods
        private int? GetCurrentUserId()
        {
            try
            {
                Console.WriteLine("=== GetCurrentUserId called ===");

                // Try multiple possible claim types for user ID
                var userIdClaim = User.FindFirstValue("id")
                  ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? User.FindFirstValue("sub")
                  ?? User.FindFirstValue("nameid");

                Console.WriteLine($"User ID claim from token: {userIdClaim}");

                // Log all available claims for debugging
                var allClaims = User.Claims.Select(c => $"{c.Type}={c.Value}").ToList();
                Console.WriteLine($"All claims in token: [{string.Join(", ", allClaims)}]");

                if (string.IsNullOrEmpty(userIdClaim))
                {
                    Console.WriteLine("No user ID claim found in token");
                    return null;
                }

                if (!int.TryParse(userIdClaim, out int userId))
                {
                    Console.WriteLine($"Failed to parse user ID: {userIdClaim}");
                    return null;
                }

                Console.WriteLine($"Successfully parsed user ID: {userId}");
                return userId;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetCurrentUserId: {ex.Message}");
                return null;
            }
        }

        private async Task<object> GetStaffSpecificMetrics(int staffId)
        {
            try
            {
                Console.WriteLine($"=== GetStaffSpecificMetrics called for staffId: {staffId} ===");

                const string sql = @"
            SELECT 
              COUNT(*) as TotalTickets,
              SUM(CASE WHEN Status = 'Open' THEN 1 ELSE 0 END) as OpenTickets,
              SUM(CASE WHEN Status = 'Resolved' THEN 1 ELSE 0 END) as ResolvedTickets,
              SUM(CASE WHEN Status = 'In-Progress' THEN 1 ELSE 0 END) as InProgressTickets,
              SUM(CASE WHEN Status = 'Closed' THEN 1 ELSE 0 END) as ClosedTickets,
              SUM(CASE WHEN DATE(CreatedAt) = CURDATE() THEN 1 ELSE 0 END) as TodayAssigned,
              SUM(CASE WHEN Status IN ('Resolved', 'Closed') AND DATE(UpdatedAt) = CURDATE() THEN 1 ELSE 0 END) as TodayResolved
            FROM Complaints 
            WHERE AssignedToUserId = @staffId";

                Console.WriteLine($"Executing SQL: {sql}");
                Console.WriteLine($"Parameters: staffId = {staffId}");

                var metrics = await _dbConnection.QuerySingleOrDefaultAsync(sql, new { staffId });

                Console.WriteLine($"Raw metrics result: {metrics}");

                var result = new
                {
                    TotalTickets = metrics?.TotalTickets ?? 0,
                    OpenTickets = metrics?.OpenTickets ?? 0,
                    InProgressTickets = metrics?.InProgressTickets ?? 0,
                    ResolvedTickets = metrics?.ResolvedTickets ?? 0,
                    ClosedTickets = metrics?.ClosedTickets ?? 0,
                    TodayAssigned = metrics?.TodayAssigned ?? 0,
                    TodayResolved = metrics?.TodayResolved ?? 0
                };

                Console.WriteLine($"Formatted metrics result: TotalTickets={result.TotalTickets}, OpenTickets={result.OpenTickets}, InProgressTickets={result.InProgressTickets}, ResolvedTickets={result.ResolvedTickets}");

                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting staff metrics: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");

                // Return default values in case of error
                return new
                {
                    TotalTickets = 0,
                    OpenTickets = 0,
                    InProgressTickets = 0,
                    ResolvedTickets = 0,
                    ClosedTickets = 0,
                    TodayAssigned = 0,
                    TodayResolved = 0
                };
            }
        }
        #endregion

        #region Password
        [HttpPut("change-password")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto changePasswordDto)
        {
            var userId = GetCurrentUserId();
            if (userId == null) return Unauthorized();

            try
            {
                var user = await _userRepository.GetByIdAsync(userId.Value);
                if (user == null) return NotFound();

                // Verify current password
                if (!BCrypt.Net.BCrypt.Verify(changePasswordDto.CurrentPassword, user.PasswordHash))
                {
                    return BadRequest(new { message = "Current password is incorrect" });
                }

                // Update password
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(changePasswordDto.NewPassword);
                user.UpdatedAt = DateTime.UtcNow;

                var success = await _userRepository.UpdateAsync(user);
                if (!success)
                {
                    return BadRequest(new { message = "Failed to update password" });
                }

                return Ok(new { message = "Password updated successfully" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error changing password: {ex.Message}");
                return StatusCode(500, new { message = $"Error changing password: {ex.Message}" });
            }
        }
        #endregion

        #region Debug
        [HttpGet("debug/token")]
        [Authorize]
        public IActionResult DebugToken()
        {
            try
            {
                Console.WriteLine("=== StaffController.DebugToken called ===");

                var allClaims = User.Claims.Select(c => new { Type = c.Type, Value = c.Value }).ToList();
                Console.WriteLine($"All claims: {string.Join(", ", allClaims.Select(c => $"{c.Type}={c.Value}"))}");

                var userIdClaim = User.FindFirstValue("id");
                var usernameClaim = User.FindFirstValue("unique_name") ?? User.FindFirstValue("name");
                var roleClaim = User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role");

                return Ok(new
                {
                    success = true,
                    userIdClaim = userIdClaim,
                    usernameClaim = usernameClaim,
                    roleClaim = roleClaim,
                    allClaims = allClaims,
                    canParseUserId = int.TryParse(userIdClaim ?? "", out int _)
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in DebugToken: {ex}");
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message,
                    stackTrace = ex.StackTrace
                });
            }
        }

        [HttpGet("debug/profile/{userId}")]
        public async Task<IActionResult> DebugUserProfile(int userId)
        {
            try
            {
                Console.WriteLine($"=== Debug User Profile for userId: {userId} ===");

                var user = await _userRepository.GetByIdAsync(userId);

                return Ok(new
                {
                    success = true,
                    userFound = user != null,
                    user = user != null ? new
                    {
                        Id = user.Id,
                        Username = user.Username,
                        Email = user.Email,
                        FullName = user.FullName,
                        Role = user.Role,
                        IsActive = user.IsActive,
                        CreatedAt = user.CreatedAt,
                        LastLoginAt = user.LastLoginAt
                    } : null
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in DebugUserProfile: {ex}");
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message,
                    stackTrace = ex.StackTrace
                });
            }
        }

        [HttpGet("debug/staff-metrics/{staffId}")]
        public async Task<IActionResult> DebugStaffMetrics(int staffId)
        {
            try
            {
                Console.WriteLine($"=== Debug Staff Metrics for staffId: {staffId} ===");

                // First, check if the staff user exists
                var user = await _userRepository.GetByIdAsync(staffId);
                if (user == null)
                {
                    return Ok(new
                    {
                        success = false,
                        message = $"Staff user with ID {staffId} not found"
                    });
                }

                Console.WriteLine($"Staff user found: {user.Username} (Role: {user.Role})");

                // Check if there are any complaints assigned to this staff member
                const string checkSql = @"
            SELECT 
              c.Id, c.TicketId, c.Status, c.Priority, c.CreatedAt, c.UpdatedAt,
              m.MerchantName
            FROM Complaints c 
            JOIN Merchants m ON c.MerchantId = m.Id 
            WHERE c.AssignedToUserId = @staffId 
            ORDER BY c.CreatedAt DESC
            LIMIT 10";

                var tickets = await _dbConnection.QueryAsync(checkSql, new { staffId });
                Console.WriteLine($"Found {tickets.Count()} tickets assigned to staff member");

                // Get detailed metrics
                const string metricsSql = @"
            SELECT 
              COUNT(*) as TotalTickets,
              SUM(CASE WHEN Status = 'Open' THEN 1 ELSE 0 END) as OpenTickets,
              SUM(CASE WHEN Status = 'Resolved' THEN 1 ELSE 0 END) as ResolvedTickets,
              SUM(CASE WHEN Status = 'In-Progress' THEN 1 ELSE 0 END) as InProgressTickets,
              SUM(CASE WHEN Status = 'Closed' THEN 1 ELSE 0 END) as ClosedTickets,
              SUM(CASE WHEN DATE(CreatedAt) = CURDATE() THEN 1 ELSE 0 END) as TodayAssigned,
              SUM(CASE WHEN Status IN ('Resolved', 'Closed') AND DATE(UpdatedAt) = CURDATE() THEN 1 ELSE 0 END) as TodayResolved
            FROM Complaints 
            WHERE AssignedToUserId = @staffId";

                var metrics = await _dbConnection.QuerySingleOrDefaultAsync(metricsSql, new { staffId });

                return Ok(new
                {
                    success = true,
                    staffUser = new
                    {
                        Id = user.Id,
                        Username = user.Username,
                        Role = user.Role,
                        IsActive = user.IsActive
                    },
                    assignedTickets = tickets.Select(t => new
                    {
                        Id = t.Id,
                        TicketId = t.TicketId,
                        Status = t.Status,
                        Priority = t.Priority,
                        MerchantName = t.MerchantName,
                        CreatedAt = t.CreatedAt,
                        UpdatedAt = t.UpdatedAt
                    }).ToList(),
                    metrics = new
                    {
                        TotalTickets = metrics?.TotalTickets ?? 0,
                        OpenTickets = metrics?.OpenTickets ?? 0,
                        InProgressTickets = metrics?.InProgressTickets ?? 0,
                        ResolvedTickets = metrics?.ResolvedTickets ?? 0,
                        ClosedTickets = metrics?.ClosedTickets ?? 0,
                        TodayAssigned = metrics?.TodayAssigned ?? 0,
                        TodayResolved = metrics?.TodayResolved ?? 0
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in DebugStaffMetrics: {ex}");
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message,
                    stackTrace = ex.StackTrace
                });
            }
        }
        #endregion

        #region Test
        [HttpGet("test-profile")]
        public async Task<IActionResult> TestProfile()
        {
            try
            {
                Console.WriteLine("=== TestProfile endpoint called ===");

                // Test database connectivity
                var connectionTest = await _dbConnection.QuerySingleAsync<int>("SELECT 1");
                Console.WriteLine($"Database connection test: {connectionTest}");

                // List all users in the Users table
                var allUsers = await _dbConnection.QueryAsync<dynamic>("SELECT Id, Username, FullName, Email, Role, IsActive FROM Users LIMIT 5");
                Console.WriteLine($"Found {allUsers.Count()} users in database");

                foreach (var user in allUsers)
                {
                    Console.WriteLine($"User: ID={user.Id}, Username={user.Username}, FullName={user.FullName}, Role={user.Role}, IsActive={user.IsActive}");
                }

                // Test with a specific user ID (try user ID 1)
                var testUser = await _userRepository.GetByIdAsync(1);
                Console.WriteLine($"Test user lookup for ID=1: {(testUser != null ? $"Found {testUser.Username}" : "Not found")}");

                return Ok(new
                {
                    success = true,
                    databaseConnection = connectionTest,
                    totalUsers = allUsers.Count(),
                    users = allUsers.Select(u => new
                    {
                        Id = u.Id,
                        Username = u.Username,
                        FullName = u.FullName,
                        Email = u.Email,
                        Role = u.Role,
                        IsActive = u.IsActive
                    }).ToList(),
                    testUserLookup = testUser != null ? new
                    {
                        Id = testUser.Id,
                        Username = testUser.Username,
                        FullName = testUser.FullName,
                        Email = testUser.Email,
                        Role = testUser.Role,
                        IsActive = testUser.IsActive
                    } : null
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in TestProfile: {ex}");
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message,
                    stackTrace = ex.StackTrace
                });
            }
        }
        #endregion

        #region Admin Functions

        [HttpPost("fix-user-data/{userId}")]
        public async Task<IActionResult> FixUserData(int userId)
        {
            try
            {
                Console.WriteLine($"=== Fixing user data for userId: {userId} ===");

                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null)
                {
                    return NotFound(new { message = "User not found" });
                }

                Console.WriteLine($"Current user data: Username={user.Username}, FullName={user.FullName}, Email={user.Email}, Role={user.Role}, IsActive={user.IsActive}");

                // Fix any null or empty values
                bool needsUpdate = false;

                if (string.IsNullOrEmpty(user.FullName))
                {
                    user.FullName = user.Username + " (Staff)";
                    needsUpdate = true;
                    Console.WriteLine($"Fixed FullName to: {user.FullName}");
                }

                if (string.IsNullOrEmpty(user.Email))
                {
                    user.Email = user.Username + "@staff.local";
                    needsUpdate = true;
                    Console.WriteLine($"Fixed Email to: {user.Email}");
                }

                if (string.IsNullOrEmpty(user.Role))
                {
                    user.Role = "SupportAgent";
                    needsUpdate = true;
                    Console.WriteLine($"Fixed Role to: {user.Role}");
                }

                if (!user.IsActive)
                {
                    user.IsActive = true;
                    needsUpdate = true;
                    Console.WriteLine($"Fixed IsActive to: {user.IsActive}");
                }

                if (needsUpdate)
                {
                    user.UpdatedAt = DateTime.UtcNow;
                    var success = await _userRepository.UpdateAsync(user);

                    Console.WriteLine($"User update result: {success}");

                    return Ok(new
                    {
                        message = "User data fixed successfully",
                        updatedUser = new
                        {
                            Id = user.Id,
                            Username = user.Username,
                            FullName = user.FullName,
                            Email = user.Email,
                            Role = user.Role,
                            IsActive = user.IsActive
                        }
                    });
                }
                else
                {
                    return Ok(new { message = "User data is already correct", user });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fixing user data: {ex}");
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
        #endregion
    }
}