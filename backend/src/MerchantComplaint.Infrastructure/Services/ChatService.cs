using MerchantComplaint.Application.Interfaces;
using MerchantComplaint.Application.DTOs;
using MerchantComplaint.Application.Repositories;
using MerchantComplaint.Domain.Entities;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using System;
using System.Data;
using Dapper;
using System.Text.Json;

namespace MerchantComplaint.Infrastructure.Services
{
    public class ChatService : IChatService
    {
        private readonly IChatRepository _chatRepository;
        private readonly INotificationService _notificationService;
        private readonly INotificationRepository _notificationRepository;
        private readonly IDbConnection _dbConnection;
        private readonly ILogger<ChatService> _logger;

        public ChatService(
            IChatRepository chatRepository, 
            INotificationService notificationService,
            INotificationRepository notificationRepository,
            IDbConnection dbConnection,
            ILogger<ChatService> logger)
        {
            _chatRepository = chatRepository;
            _notificationService = notificationService;
            _notificationRepository = notificationRepository;
            _dbConnection = dbConnection;
            _logger = logger;
        }

        public async Task<int> SendMessageAsync(SendMessageDto messageDto, int senderId, string senderType)
        {
            var chatMessage = new ChatMessage
            {
                ComplaintId = messageDto.ComplaintId,
                SenderId = senderId,
                SenderType = senderType,
                Message = messageDto.Message,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

            var messageId = await _chatRepository.SendMessageAsync(chatMessage);

            // Send notifications to relevant parties (excluding sender)
            await SendChatNotificationsAsync(messageDto.ComplaintId, senderId, senderType, messageDto.Message);

            // CRITICAL FIX: If admin/agent sends message, immediately mark their chat notifications as read
            // This prevents admin from accumulating notifications for conversations they're participating in
            if (senderType == "Admin" || senderType == "Agent" || senderType == "SupportAgent")
            {
                _logger.LogInformation("?? ADMIN NOTIFICATION CLEANUP: Admin sent message, clearing their notifications for ComplaintId={ComplaintId}", messageDto.ComplaintId);
                
                // Mark admin's own notifications as read for this complaint
                await MarkChatNotificationsAsReadAsync(messageDto.ComplaintId, senderId, senderType);
                
                // Also mark any general admin role notifications as read for this complaint
                await MarkAdminRoleNotificationsAsReadAsync(messageDto.ComplaintId);
                
                _logger.LogInformation("? ADMIN NOTIFICATION CLEANUP COMPLETE: Admin notifications cleared for ComplaintId={ComplaintId}", messageDto.ComplaintId);
            }

            return messageId;
        }

        public async Task<IEnumerable<ChatMessageDto>> GetMessagesAsync(int complaintId, int userId, string userType)
        {
            var messages = await _chatRepository.GetMessagesAsync(complaintId);
            
            var messageDtos = new List<ChatMessageDto>();
            
            foreach (var message in messages)
            {
                var senderName = await GetSenderNameAsync(message.SenderId, message.SenderType);
                
                messageDtos.Add(new ChatMessageDto
                {
                    Id = message.Id,
                    ComplaintId = message.ComplaintId,
                    SenderId = message.SenderId,
                    SenderType = message.SenderType,
                    SenderName = senderName,
                    Message = message.Message,
                    IsRead = message.IsRead,
                    CreatedAt = message.CreatedAt,
                    AttachmentUrl = message.AttachmentUrl,
                    AttachmentName = message.AttachmentName
                });
            }

            return messageDtos;
        }

        public async Task<bool> MarkMessagesAsReadAsync(int complaintId, int userId, string userType)
        {
            // Mark chat messages as read
            var chatResult = await _chatRepository.MarkMessagesAsReadAsync(complaintId, userId, userType);
            
            // Mark related notifications as read
            await MarkChatNotificationsAsReadAsync(complaintId, userId, userType);
            
            return chatResult;
        }

        public async Task<int> GetUnreadCountAsync(int complaintId, int userId, string userType)
        {
            return await _chatRepository.GetUnreadCountAsync(complaintId, userId, userType);
        }

        private async Task<string> GetSenderNameAsync(int senderId, string senderType)
        {
            try
            {
                if (senderType == "Merchant")
                {
                    const string sql = "SELECT MerchantName FROM Merchants WHERE Id = @SenderId";
                    var name = await _dbConnection.QuerySingleOrDefaultAsync<string>(sql, new { SenderId = senderId });
                    return name ?? "Unknown Merchant";
                }
                else if (senderType == "Admin" || senderType == "Agent" || senderType == "SupportAgent")
                {
                    const string sql = "SELECT FullName FROM Users WHERE Id = @SenderId";
                    var name = await _dbConnection.QuerySingleOrDefaultAsync<string>(sql, new { SenderId = senderId });
                    return name ?? "Support Agent";
                }
                
                return "System";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get sender name for SenderId={SenderId}, SenderType={SenderType}", 
                    senderId, senderType);
                return "Unknown";
            }
        }

        private async Task SendChatNotificationsAsync(int complaintId, int senderId, string senderType, string message)
        {
            try
            {
                _logger.LogInformation("SendChatNotificationsAsync called: ComplaintId={ComplaintId}, SenderId={SenderId}, SenderType={SenderType}", 
                    complaintId, senderId, senderType);

                // Get complaint and merchant info
                const string complaintSql = @"
                    SELECT c.TicketId, c.MerchantId, c.AssignedToUserId, m.MerchantName 
                    FROM Complaints c 
                    JOIN Merchants m ON c.MerchantId = m.Id 
                    WHERE c.Id = @ComplaintId";
                
                var complaintInfo = await _dbConnection.QuerySingleOrDefaultAsync(complaintSql, new { ComplaintId = complaintId });
                
                if (complaintInfo == null) 
                {
                    _logger.LogWarning("Complaint not found for ComplaintId={ComplaintId}", complaintId);
                    return;
                }

                var senderName = await GetSenderNameAsync(senderId, senderType);
                var shortMessage = message.Length > 100 ? message.Substring(0, 97) + "..." : message;

                // Extract values with proper casting
                var ticketId = (string)complaintInfo.TicketId;
                var merchantId = (int)complaintInfo.MerchantId;
                var assignedUserId = complaintInfo.AssignedToUserId != null ? (int?)complaintInfo.AssignedToUserId : null;
                var merchantName = (string)complaintInfo.MerchantName;

                // Create notification payload
                var payload = JsonSerializer.Serialize(new
                {
                    complaintId = complaintId,
                    ticketId = ticketId,
                    senderName = senderName,
                    senderType = senderType,
                    message = shortMessage,
                    actionUrl = $"/complaint-detail.html?id={complaintId}"
                });

                // Check if sender is merchant
                if (senderType == "Merchant")
                {
                    _logger.LogInformation("MERCHANT sent message - Creating notifications for admins and agents");
                    
                    // Merchant sent message - notify all admins and assigned agent
                    var adminNotification = new NotificationDto
                    {
                        RecipientRole = "Admin",
                        TemplateKey = "new_chat_message",
                        Payload = payload,
                        Status = "PENDING",
                        CreatedAt = DateTime.UtcNow
                    };
                    await _notificationService.CreateNotificationAsync(adminNotification);
                    _logger.LogInformation("? Created admin notification for merchant message");

                    // Notify assigned agent if exists
                    if (assignedUserId != null)
                    {
                        var agentNotification = new NotificationDto
                        {
                            RecipientUserId = assignedUserId.Value,
                            RecipientRole = "SupportAgent",
                            TemplateKey = "new_chat_message",
                            Payload = payload,
                            Status = "PENDING",
                            CreatedAt = DateTime.UtcNow
                        };
                        await _notificationService.CreateNotificationAsync(agentNotification);
                        _logger.LogInformation("? Created agent notification for merchant message (UserId={UserId})", assignedUserId.Value);
                    }
                }
                // Check if sender is admin, agent, or support staff (any variation)
                else if (senderType == "Admin" || senderType == "Agent" || senderType == "SupportAgent" || senderType == "Support")
                {
                    _logger.LogInformation("?? ADMIN/AGENT sent message - ZERO admin notifications will be created.");
                    
                    // Admin or Agent sent message - ONLY notify merchant
                    // ABSOLUTELY NO admin/agent notifications should be created
                    var merchantNotification = new NotificationDto
                    {
                        RecipientUserId = merchantId,
                        RecipientRole = "Merchant",
                        TemplateKey = "new_chat_message",
                        Payload = payload,
                        Status = "PENDING",
                        CreatedAt = DateTime.UtcNow
                    };
                    await _notificationService.CreateNotificationAsync(merchantNotification);
                    _logger.LogInformation("? Created ONLY merchant notification for admin/agent message (MerchantId={MerchantId})", merchantId);

                    // EXPLICIT PREVENTION LOG
                    _logger.LogInformation("?? PREVENTION CONFIRMED: Zero admin notifications created for admin message");
                    _logger.LogInformation("?? SenderType={SenderType}, SenderId={SenderId} will NOT receive ANY notifications", senderType, senderId);
                }
                else
                {
                    _logger.LogWarning("?? Unknown sender type: {SenderType} for SenderId={SenderId}, ComplaintId={ComplaintId}. No notifications created.", 
                        senderType, senderId, complaintId);
                }

                _logger.LogInformation("Chat notifications processing completed for ComplaintId={ComplaintId}, SenderType={SenderType}, SenderId={SenderId}", 
                    complaintId, senderType, senderId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send chat notifications for ComplaintId={ComplaintId}", complaintId);
            }
        }

        private async Task MarkChatNotificationsAsReadAsync(int complaintId, int userId, string userType)
        {
            try
            {
                // First, get all chat notifications for this user that are pending
                const string selectSql = @"
                    SELECT Id, Payload FROM Notifications 
                    WHERE Status = 'PENDING' 
                    AND TemplateKey = 'new_chat_message'
                    AND (
                        (RecipientUserId = @UserId AND RecipientRole = @UserType) OR
                        (RecipientRole = @UserType AND RecipientUserId IS NULL)
                    )";

                var notifications = await _dbConnection.QueryAsync<dynamic>(selectSql, new 
                { 
                    UserId = userId, 
                    UserType = userType
                });

                var notificationIdsToUpdate = new List<int>();

                // Filter notifications by complaint ID by parsing JSON payload
                foreach (var notification in notifications)
                {
                    try
                    {
                        var payload = notification.Payload?.ToString();
                        if (!string.IsNullOrEmpty(payload))
                        {
                            var payloadObj = JsonSerializer.Deserialize<JsonElement>(payload);
                            if (payloadObj.TryGetProperty("complaintId", out JsonElement complaintIdElement))
                            {
                                if (complaintIdElement.GetInt32() == complaintId)
                                {
                                    notificationIdsToUpdate.Add((int)notification.Id);
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to parse notification payload for notification {NotificationId}", (int)notification.Id);
                    }
                }

                if (notificationIdsToUpdate.Any())
                {
                    // Update notifications by IDs - only update Status, not UpdatedAt
                    const string updateSql = @"
                        UPDATE Notifications 
                        SET Status = 'read'
                        WHERE Id IN @NotificationIds";

                    var result = await _dbConnection.ExecuteAsync(updateSql, new 
                    { 
                        NotificationIds = notificationIdsToUpdate
                    });

                    _logger.LogInformation("Marked {Count} chat notifications as read for ComplaintId={ComplaintId}, UserId={UserId}, UserType={UserType}", 
                        result, complaintId, userId, userType);
                }
                else
                {
                    _logger.LogDebug("No matching chat notifications found to mark as read for ComplaintId={ComplaintId}, UserId={UserId}, UserType={UserType}", 
                        complaintId, userId, userType);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to mark chat notifications as read for ComplaintId={ComplaintId}, UserId={UserId}", 
                    complaintId, userId);
            }
        }

        private async Task MarkAdminRoleNotificationsAsReadAsync(int complaintId)
        {
            try
            {
                // Mark all admin role notifications as read for this complaint
                const string selectSql = @"
                    SELECT Id, Payload FROM Notifications 
                    WHERE Status = 'PENDING' 
                    AND TemplateKey = 'new_chat_message'
                    AND RecipientRole = 'Admin'
                    AND RecipientUserId IS NULL";

                var notifications = await _dbConnection.QueryAsync<dynamic>(selectSql);
                var notificationIdsToUpdate = new List<int>();

                // Filter notifications by complaint ID by parsing JSON payload
                foreach (var notification in notifications)
                {
                    try
                    {
                        var payload = notification.Payload?.ToString();
                        if (!string.IsNullOrEmpty(payload))
                        {
                            var payloadObj = JsonSerializer.Deserialize<JsonElement>(payload);
                            if (payloadObj.TryGetProperty("complaintId", out JsonElement complaintIdElement))
                            {
                                if (complaintIdElement.GetInt32() == complaintId)
                                {
                                    notificationIdsToUpdate.Add((int)notification.Id);
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to parse admin role notification payload for notification {NotificationId}", (int)notification.Id);
                    }
                }

                if (notificationIdsToUpdate.Any())
                {
                    // Update admin role notifications by IDs
                    const string updateSql = @"
                        UPDATE Notifications 
                        SET Status = 'read'
                        WHERE Id IN @NotificationIds";

                    var result = await _dbConnection.ExecuteAsync(updateSql, new 
                    { 
                        NotificationIds = notificationIdsToUpdate
                    });

                    _logger.LogInformation("Marked {Count} admin role notifications as read for ComplaintId={ComplaintId}", 
                        result, complaintId);
                }
                else
                {
                    _logger.LogDebug("No admin role notifications found to mark as read for ComplaintId={ComplaintId}", complaintId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to mark admin role notifications as read for ComplaintId={ComplaintId}", complaintId);
            }
        }
    }
}