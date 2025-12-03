using System.Collections.Generic;
using System.Threading.Tasks;
using MerchantComplaint.Application.DTOs;

namespace MerchantComplaint.Application.Interfaces
{
    public interface IChatService
    {
        Task<int> SendMessageAsync(SendMessageDto messageDto, int senderId, string senderType);
        Task<IEnumerable<ChatMessageDto>> GetMessagesAsync(int complaintId, int userId, string userType);
        Task<bool> MarkMessagesAsReadAsync(int complaintId, int userId, string userType);
        Task<int> GetUnreadCountAsync(int complaintId, int userId, string userType);
    }
}