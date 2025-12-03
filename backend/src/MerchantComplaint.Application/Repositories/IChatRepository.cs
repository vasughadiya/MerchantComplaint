using System.Collections.Generic;
using System.Threading.Tasks;
using MerchantComplaint.Domain.Entities;

namespace MerchantComplaint.Application.Repositories
{
    public interface IChatRepository
    {
        Task<int> SendMessageAsync(ChatMessage message);
        Task<IEnumerable<ChatMessage>> GetMessagesAsync(int complaintId);
        Task<bool> MarkMessagesAsReadAsync(int complaintId, int userId, string userType);
        Task<int> GetUnreadCountAsync(int complaintId, int userId, string userType);
        Task<ChatMessage?> GetMessageByIdAsync(int messageId);
    }
}