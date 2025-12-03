using MerchantComplaint.Application.Interfaces;
using MerchantComplaint.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Data;
using Dapper;

namespace MerchantComplaintAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ChatController : ControllerBase
    {
        private readonly IChatService _chatService;
        private readonly IDbConnection _dbConnection;

        public ChatController(IChatService chatService, IDbConnection dbConnection)
        {
            _chatService = chatService;
            _dbConnection = dbConnection;
        }

        [HttpPost("send")]
        public async Task<IActionResult> SendMessage([FromBody] SendMessageDto messageDto)
        {
            var userId = GetCurrentUserId();
            var userRole = GetCurrentUserRole();

            if (userId == null || string.IsNullOrEmpty(userRole))
                return Unauthorized();

            // Verify user has access to this complaint
            if (!await CanAccessComplaint(messageDto.ComplaintId, userId.Value, userRole))
                return Forbid("You don't have access to this complaint.");

            var messageId = await _chatService.SendMessageAsync(messageDto, userId.Value, userRole);
            return Ok(new { messageId, success = true });
        }

        [HttpGet("{complaintId}/messages")]
        public async Task<IActionResult> GetMessages(int complaintId)
        {
            var userId = GetCurrentUserId();
            var userRole = GetCurrentUserRole();

            if (userId == null || string.IsNullOrEmpty(userRole))
                return Unauthorized();

            // Verify user has access to this complaint
            if (!await CanAccessComplaint(complaintId, userId.Value, userRole))
                return Forbid("You don't have access to this complaint.");

            var messages = await _chatService.GetMessagesAsync(complaintId, userId.Value, userRole);
            return Ok(messages);
        }

        [HttpPost("{complaintId}/mark-read")]
        public async Task<IActionResult> MarkMessagesAsRead(int complaintId)
        {
            var userId = GetCurrentUserId();
            var userRole = GetCurrentUserRole();

            if (userId == null || string.IsNullOrEmpty(userRole))
                return Unauthorized();

            // Verify user has access to this complaint
            if (!await CanAccessComplaint(complaintId, userId.Value, userRole))
                return Forbid("You don't have access to this complaint.");

            var success = await _chatService.MarkMessagesAsReadAsync(complaintId, userId.Value, userRole);
            return Ok(new { success });
        }

        [HttpGet("{complaintId}/unread-count")]
        public async Task<IActionResult> GetUnreadCount(int complaintId)
        {
            var userId = GetCurrentUserId();
            var userRole = GetCurrentUserRole();

            if (userId == null || string.IsNullOrEmpty(userRole))
                return Unauthorized();

            // Verify user has access to this complaint
            if (!await CanAccessComplaint(complaintId, userId.Value, userRole))
                return Forbid("You don't have access to this complaint.");

            var count = await _chatService.GetUnreadCountAsync(complaintId, userId.Value, userRole);
            return Ok(new { unreadCount = count });
        }

        private int? GetCurrentUserId()
        {
            // Try different claim types that might contain the user ID
            var userIdClaim = User.FindFirstValue("id") ?? 
                             User.FindFirstValue(ClaimTypes.NameIdentifier) ?? 
                             User.FindFirstValue("sub") ?? 
                             User.FindFirstValue("nameid");

            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return null;
            }
            return userId;
        }

        private string? GetCurrentUserRole()
        {
            // Try to get role from standard claims first
            var role = User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role");
            
            if (!string.IsNullOrEmpty(role))
            {
                // Log the role for debugging
                Console.WriteLine($"ChatController: Found role claim: {role}");
                return role;
            }

            // For merchants, the role might be inferred differently
            // Check if this is a merchant endpoint based on token type or other claims
            if (User.HasClaim("type", "merchant") || User.HasClaim("userType", "merchant"))
            {
                Console.WriteLine("ChatController: Identified as Merchant via type claim");
                return "Merchant";
            }

            // Check if this is an admin token
            if (User.HasClaim("type", "admin") || User.HasClaim("userType", "admin"))
            {
                Console.WriteLine("ChatController: Identified as Admin via type claim");
                return "Admin";
            }

            // Check if there's a contactNumber claim (indicates merchant)
            if (User.FindFirstValue("contactNumber") != null)
            {
                Console.WriteLine("ChatController: Identified as Merchant via contactNumber claim");
                return "Merchant";
            }

            // Check if there's a username claim (indicates admin/agent)
            if (User.FindFirstValue(ClaimTypes.Name) != null && User.FindFirstValue("contactNumber") == null)
            {
                Console.WriteLine("ChatController: Identified as Admin via username claim (no contactNumber)"); 
                return "Admin"; // Default to Admin for users with username but no contactNumber
            }

            // Log all claims for debugging
            Console.WriteLine("ChatController: Unable to determine role. Claims:");
            foreach (var claim in User.Claims)
            {
                Console.WriteLine($"  {claim.Type}: {claim.Value}");
            }

            // Default fallback
            Console.WriteLine("ChatController: Defaulting to Merchant role");
            return "Merchant";
        }

        private async Task<bool> CanAccessComplaint(int complaintId, int userId, string userRole)
        {
            try
            {
                // Merchants can only access their own complaints
                if (userRole == "Merchant")
                {
                    const string sql = "SELECT COUNT(*) FROM Complaints WHERE Id = @ComplaintId AND MerchantId = @UserId";
                    var count = await _dbConnection.QuerySingleOrDefaultAsync<int>(sql, new { ComplaintId = complaintId, UserId = userId });
                    return count > 0;
                }
                
                // Admins and agents can access all complaints
                if (userRole == "Admin" || userRole == "SupportAgent" || userRole == "Agent")
                {
                    // Verify complaint exists
                    const string sql = "SELECT COUNT(*) FROM Complaints WHERE Id = @ComplaintId";
                    var count = await _dbConnection.QuerySingleOrDefaultAsync<int>(sql, new { ComplaintId = complaintId });
                    return count > 0;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }
    }
}