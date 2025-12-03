using MerchantComplaint.Application.Interfaces;
using MerchantComplaint.Application.DTOs;
using MerchantComplaint.Application.Repositories;
using MerchantComplaint.Domain.Entities;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace MerchantComplaint.Infrastructure.Services
{
    public class NotificationService : INotificationService
    {
        private readonly INotificationRepository _repo;
        private readonly ILogger<NotificationService> _logger;
        public NotificationService(INotificationRepository repo, ILogger<NotificationService> logger)
        {
            _repo = repo;
            _logger = logger;
        }

        public async Task<int> CreateNotificationAsync(NotificationDto dto)
        {
            var n = new Notification
            {
                RecipientUserId = dto.RecipientUserId,
                RecipientRole = dto.RecipientRole,
                TemplateKey = dto.TemplateKey,
                Payload = dto.Payload,
                Status = dto.Status ?? "PENDING",
                CreatedAt = dto.CreatedAt == default ? System.DateTime.UtcNow : dto.CreatedAt
            };

            var id = await _repo.CreateAsync(n);
            _logger.LogInformation("Notification created: Id={Id}, RecipientUserId={UserId}, RecipientRole={Role}, TemplateKey={Key}", id, n.RecipientUserId, n.RecipientRole, n.TemplateKey);
            return id;
        }

        public async Task<IEnumerable<NotificationDto>> GetNotificationsAsync(int? userId, string? role)
        {
            _logger.LogDebug("GetNotificationsAsync called for userId={UserId} role={Role}", userId, role);
            var items = await _repo.GetByRecipientAsync(userId, role);
            var dtos = items.Select(i => new NotificationDto
            {
                Id = i.Id,
                RecipientUserId = i.RecipientUserId,
                RecipientRole = i.RecipientRole,
                TemplateKey = i.TemplateKey,
                Payload = i.Payload,
                Status = i.Status,
                CreatedAt = i.CreatedAt
            });
            _logger.LogDebug("GetNotificationsAsync returning {Count} items for userId={UserId}", dtos.Count(), userId);
            return dtos;
        }

        public async Task<bool> MarkReadAsync(int id)
        {
            _logger.LogInformation("Marking notification {Id} as read", id);
            return await _repo.MarkReadAsync(id);
        }
        public async Task<bool> MarkAllReadAsync(int? userId, string? role)
        {
            _logger.LogInformation("MarkAllRead called for userId={UserId} role={Role}", userId, role);
            return await _repo.MarkAllReadAsync(userId, role);
        }
    }
}