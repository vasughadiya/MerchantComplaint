using Dapper;
using MerchantComplaint.Application.Repositories;
using MerchantComplaint.Domain.Entities;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;

namespace MerchantComplaint.Infrastructure.Repositories
{
    public class DapperNotificationRepository : INotificationRepository
    {
        private readonly IDbConnection _dbConnection;
        private readonly ILogger<DapperNotificationRepository> _logger;
        public DapperNotificationRepository(IDbConnection dbConnection, ILogger<DapperNotificationRepository> logger)
        {
            _dbConnection = dbConnection;
            _logger = logger;
        }

        public async Task<int> CreateAsync(Notification notif)
        {
            const string sql = @"
                INSERT INTO Notifications (RecipientUserId, RecipientRole, TemplateKey, Payload, Status, CreatedAt)
                VALUES (@RecipientUserId, @RecipientRole, @TemplateKey, @Payload, @Status, @CreatedAt);
                SELECT LAST_INSERT_ID();";
            var id = await _dbConnection.ExecuteScalarAsync<int>(sql, notif);
            _logger.LogInformation("Inserted notification id={Id}", id);
            return id;
        }

        public async Task<IEnumerable<Notification>> GetByRecipientAsync(int? userId, string? role)
        {
            // If a specific userId is provided, return notifications addressed to that user OR to their role
            if (userId != null)
            {
                const string sql = @"SELECT * FROM Notifications WHERE (RecipientUserId = @UserId) OR (RecipientRole = @Role) ORDER BY CreatedAt DESC";
                _logger.LogDebug("Executing SQL: {Sql} UserId={UserId} Role={Role}", sql, userId, role);
                var results = await _dbConnection.QueryAsync<Notification>(sql, new { UserId = userId, Role = role });
                _logger.LogDebug("Query returned {Count} rows", results.AsList().Count);
                return results;
            }

            // If only role is provided (no specific user id), return role-targeted notifications
            if (!string.IsNullOrEmpty(role))
            {
                const string sql = "SELECT * FROM Notifications WHERE RecipientRole = @Role ORDER BY CreatedAt DESC";
                _logger.LogDebug("Executing SQL: {Sql} Role={Role}", sql, role);
                var results = await _dbConnection.QueryAsync<Notification>(sql, new { Role = role });
                _logger.LogDebug("Query returned {Count} rows", results.AsList().Count);
                return results;
            }

            // Otherwise return all
            const string allSql = "SELECT * FROM Notifications ORDER BY CreatedAt DESC";
            _logger.LogDebug("Executing SQL: {Sql}", allSql);
            var allResults = await _dbConnection.QueryAsync<Notification>(allSql);
            _logger.LogDebug("Query returned {Count} rows", allResults.AsList().Count);
            return allResults;
        }

        public async Task<bool> MarkReadAsync(int id)
        {
            const string sql = "UPDATE Notifications SET Status = 'read' WHERE Id = @Id";
            var aff = await _dbConnection.ExecuteAsync(sql, new { Id = id });
            _logger.LogInformation("MarkRead affected {Count} rows for id={Id}", aff, id);
            return aff > 0;
        }

        public async Task<bool> MarkAllReadAsync(int? userId, string? role)
        {
            if (userId != null && !string.IsNullOrEmpty(role))
            {
                const string sql = "UPDATE Notifications SET Status='read' WHERE RecipientUserId = @UserId OR RecipientRole = @Role";
                var aff = await _dbConnection.ExecuteAsync(sql, new { UserId = userId, Role = role });
                _logger.LogInformation("MarkAllRead (user+role) affected {Count}", aff);
                return aff > 0;
            }
            if (userId != null)
            {
                const string sql = "UPDATE Notifications SET Status='read' WHERE RecipientUserId = @UserId";
                var aff = await _dbConnection.ExecuteAsync(sql, new { UserId = userId });
                _logger.LogInformation("MarkAllRead (user) affected {Count}", aff);
                return aff > 0;
            }
            if (!string.IsNullOrEmpty(role))
            {
                const string sql = "UPDATE Notifications SET Status='read' WHERE RecipientRole = @Role";
                var aff = await _dbConnection.ExecuteAsync(sql, new { Role = role });
                _logger.LogInformation("MarkAllRead (role) affected {Count}", aff);
                return aff > 0;
            }
            const string sqlAll = "UPDATE Notifications SET Status='read'";
            var affected = await _dbConnection.ExecuteAsync(sqlAll);
            _logger.LogInformation("MarkAllRead (all) affected {Count}", affected);
            return affected > 0;
        }

        public async Task<bool> MarkChatNotificationsAsReadAsync(int complaintId, int userId, string userType)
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
                            var payloadObj = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(payload);
                            if (payloadObj.TryGetProperty("complaintId", out System.Text.Json.JsonElement complaintIdElement))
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
                    
                    return result > 0;
                }
                else
                {
                    _logger.LogDebug("No matching chat notifications found to mark as read for ComplaintId={ComplaintId}, UserId={UserId}, UserType={UserType}", 
                        complaintId, userId, userType);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to mark chat notifications as read for ComplaintId={ComplaintId}, UserId={UserId}", 
                    complaintId, userId);
                return false;
            }
        }
    }
}