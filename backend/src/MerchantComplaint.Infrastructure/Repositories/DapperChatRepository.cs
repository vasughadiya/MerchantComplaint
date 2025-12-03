using Dapper;
using MerchantComplaint.Application.Repositories;
using MerchantComplaint.Domain.Entities;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using System;

namespace MerchantComplaint.Infrastructure.Repositories
{
    public class DapperChatRepository : IChatRepository
    {
        private readonly IDbConnection _dbConnection;
        private readonly ILogger<DapperChatRepository> _logger;

        public DapperChatRepository(IDbConnection dbConnection, ILogger<DapperChatRepository> logger)
        {
            _dbConnection = dbConnection;
            _logger = logger;
        }

        public async Task<int> SendMessageAsync(ChatMessage message)
        {
            const string sql = @"
                INSERT INTO ChatMessages (ComplaintId, SenderId, SenderType, Message, IsRead, CreatedAt, AttachmentUrl, AttachmentName)
                VALUES (@ComplaintId, @SenderId, @SenderType, @Message, @IsRead, @CreatedAt, @AttachmentUrl, @AttachmentName);
                SELECT LAST_INSERT_ID();";

            var id = await _dbConnection.ExecuteScalarAsync<int>(sql, message);
            _logger.LogInformation("Chat message sent: Id={Id}, ComplaintId={ComplaintId}, SenderId={SenderId}", 
                id, message.ComplaintId, message.SenderId);
            return id;
        }

        public async Task<IEnumerable<ChatMessage>> GetMessagesAsync(int complaintId)
        {
            const string sql = @"
                SELECT * FROM ChatMessages 
                WHERE ComplaintId = @ComplaintId 
                ORDER BY CreatedAt ASC";

            return await _dbConnection.QueryAsync<ChatMessage>(sql, new { ComplaintId = complaintId });
        }

        public async Task<bool> MarkMessagesAsReadAsync(int complaintId, int userId, string userType)
        {
            const string sql = @"
                UPDATE ChatMessages 
                SET IsRead = 1 
                WHERE ComplaintId = @ComplaintId 
                AND SenderId != @UserId 
                AND SenderType != @UserType
                AND IsRead = 0";

            var rowsAffected = await _dbConnection.ExecuteAsync(sql, new 
            { 
                ComplaintId = complaintId, 
                UserId = userId, 
                UserType = userType 
            });

            _logger.LogInformation("Marked {Count} messages as read for ComplaintId={ComplaintId}, UserId={UserId}", 
                rowsAffected, complaintId, userId);
            
            return rowsAffected > 0;
        }

        public async Task<int> GetUnreadCountAsync(int complaintId, int userId, string userType)
        {
            const string sql = @"
                SELECT COUNT(*) FROM ChatMessages 
                WHERE ComplaintId = @ComplaintId 
                AND SenderId != @UserId 
                AND SenderType != @UserType
                AND IsRead = 0";

            return await _dbConnection.QuerySingleOrDefaultAsync<int>(sql, new 
            { 
                ComplaintId = complaintId, 
                UserId = userId, 
                UserType = userType 
            });
        }

        public async Task<ChatMessage?> GetMessageByIdAsync(int messageId)
        {
            const string sql = "SELECT * FROM ChatMessages WHERE Id = @MessageId";
            return await _dbConnection.QuerySingleOrDefaultAsync<ChatMessage>(sql, new { MessageId = messageId });
        }
    }
}