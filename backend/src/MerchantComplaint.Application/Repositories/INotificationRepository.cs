using System.Collections.Generic;
using System.Threading.Tasks;
using MerchantComplaint.Domain.Entities;

namespace MerchantComplaint.Application.Repositories
{
    public interface INotificationRepository
    {
        Task<int> CreateAsync(Notification notification);
        Task<IEnumerable<Notification>> GetByRecipientAsync(int? userId, string? role);
        Task<bool> MarkReadAsync(int id);
        Task<bool> MarkAllReadAsync(int? userId, string? role);
        Task<bool> MarkChatNotificationsAsReadAsync(int complaintId, int userId, string userType);
    }
}