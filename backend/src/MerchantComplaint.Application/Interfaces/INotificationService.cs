using System.Collections.Generic;
using System.Threading.Tasks;
using MerchantComplaint.Application.DTOs;

namespace MerchantComplaint.Application.Interfaces
{
    public interface INotificationService
    {
        Task<int> CreateNotificationAsync(NotificationDto dto);
        Task<IEnumerable<NotificationDto>> GetNotificationsAsync(int? userId, string? role);
        Task<bool> MarkReadAsync(int id);
        Task<bool> MarkAllReadAsync(int? userId, string? role);
    }
}