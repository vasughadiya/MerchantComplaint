using MerchantComplaint.Application.Interfaces;
using MerchantComplaint.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading.Tasks;

namespace MerchantComplaintAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService _notificationService;

        public NotificationsController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        private string? GetRoleFromClaims()
        {
            // Try common claim types for role
            var role = User.FindFirstValue(ClaimTypes.Role);
            if (!string.IsNullOrEmpty(role)) return role;
            role = User.FindFirstValue("role");
            if (!string.IsNullOrEmpty(role)) return role;
            role = User.FindFirstValue("roles");
            return role;
        }

        private int? GetUserIdFromClaims()
        {
            var idClaim = User.FindFirstValue("id");
            if (!string.IsNullOrEmpty(idClaim) && int.TryParse(idClaim, out var id1)) return id1;

            var nameId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(nameId) && int.TryParse(nameId, out var id2)) return id2;

            var sub = User.FindFirstValue("sub");
            if (!string.IsNullOrEmpty(sub) && int.TryParse(sub, out var id3)) return id3;

            return null;
        }

        [HttpGet]
        public async Task<IActionResult> GetMyNotifications()
        {
            var userId = GetUserIdFromClaims();
            var role = GetRoleFromClaims();
            var notifs = await _notificationService.GetNotificationsAsync(userId, role);
            var notifsList = notifs?.ToList() ?? new List<NotificationDto>();
            
            Console.WriteLine($"Found {notifsList.Count} notifications");
            
            return Ok(notifsList);
        }

        [HttpGet("unread-count")]
        public async Task<IActionResult> GetUnreadCount()
        {
            var userId = GetUserIdFromClaims();
            var role = GetRoleFromClaims();

            var notifs = await _notificationService.GetNotificationsAsync(userId, role);
            var count = 0;
            if (notifs != null) count = System.Linq.Enumerable.Count(notifs, n => (n.Status ?? "").ToUpper() == "PENDING");
            return Ok(new { unread = count });
        }

        [HttpPost("{id}/mark-read")]
        public async Task<IActionResult> MarkRead(int id)
        {
            var ok = await _notificationService.MarkReadAsync(id);
            if (!ok) return NotFound();
            return Ok();
        }

        [HttpPost("mark-all-read")]
        public async Task<IActionResult> MarkAllRead()
        {
            var userId = GetUserIdFromClaims();
            var role = GetRoleFromClaims();
            var ok = await _notificationService.MarkAllReadAsync(userId, role);
            return Ok();
        }

        // simple test endpoint used by frontend fallback
        [AllowAnonymous]
        [HttpPost("test")]
        public IActionResult TestNotify([FromBody] object payload)
        {
            // In production this would enqueue/send an email or SMS. For now, just accept.
            return Ok(new { success = true, received = payload });
        }

        [HttpGet("notifications")]
        [Authorize(Roles = "Admin, SupportAgent")]
        public async Task<IActionResult> GetNotifications()
        {
            var userId = GetUserIdFromClaims();
            var role = GetRoleFromClaims();

            var notifs = await _notificationService.GetNotificationsAsync(userId, role);
            return Ok(notifs);
        }
    }
}
