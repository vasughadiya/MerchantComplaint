using Dapper;
using MerchantComplaint.Application.Repositories;
using MerchantComplaint.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace MerchantComplaint.Infrastructure.Repositories
{
    public class DapperComplaintRepository : IComplaintRepository
    {
        private readonly IDbConnection _dbConnection;

        public DapperComplaintRepository(IDbConnection dbConnection)
        {
            _dbConnection = dbConnection;
        }

        public async Task<int> CreateAsync(Complaint complaint)
        {
            const string sql = @"
                INSERT INTO Complaints (TicketId, MerchantId, CategoryId, ShortDescription, Priority, Status, DeviceOrderId, CreatedAt, UpdatedAt)
                VALUES (@TicketId, @MerchantId, @CategoryId, @ShortDescription, @Priority, @Status, @DeviceOrderId, @CreatedAt, @UpdatedAt);
                SELECT LAST_INSERT_ID();";
            return await _dbConnection.ExecuteScalarAsync<int>(sql, complaint);
        }

        public async Task AddAttachmentsAsync(IEnumerable<Attachment> attachments)
        {
            const string sql = @"
                INSERT INTO Attachments (ComplaintId, FilePath, FileName, FileType, UploadedByMerchantId, CreatedAt)
                VALUES (@ComplaintId, @FilePath, @FileName, @FileType, @UploadedByMerchantId, @CreatedAt);";
            await _dbConnection.ExecuteAsync(sql, attachments);
        }

        public async Task<Complaint?> GetByIdAsync(int id)
        {
            // Note: This simple query doesn't load related data like history.
            // We'll handle that in the service for now.
            const string sql = "SELECT * FROM Complaints WHERE Id = @Id";
            return await _dbConnection.QuerySingleOrDefaultAsync<Complaint>(sql, new { Id = id });
        }

        public async Task<IEnumerable<Complaint>> GetByMerchantIdAsync(int merchantId)
        {
            const string sql = "SELECT * FROM Complaints WHERE MerchantId = @MerchantId ORDER BY CreatedAt DESC";
            return await _dbConnection.QueryAsync<Complaint>(sql, new { MerchantId = merchantId });
        }

        // Add these new methods to your DapperComplaintRepository class
        public async Task<IEnumerable<Complaint>> GetAllAsync()
        {
            const string sql = "SELECT * FROM Complaints ORDER BY CreatedAt DESC";
            return await _dbConnection.QueryAsync<Complaint>(sql);
        }

        public async Task<bool> UpdateStatusAsync(int id, string status, DateTime? resolvedAt)
        {
            const string sql = "UPDATE Complaints SET Status = @Status, ResolvedAt = @ResolvedAt, UpdatedAt = UTC_TIMESTAMP() WHERE Id = @Id";
            var affectedRows = await _dbConnection.ExecuteAsync(sql, new { Status = status, ResolvedAt = resolvedAt, Id = id });
            return affectedRows > 0;
        }

        public async Task<bool> AssignAsync(int id, int agentId)
        {
            const string sql = "UPDATE Complaints SET AssignedToUserId = @AgentId, UpdatedAt = UTC_TIMESTAMP() WHERE Id = @Id";
            var affectedRows = await _dbConnection.ExecuteAsync(sql, new { AgentId = agentId, Id = id });
            return affectedRows > 0;
        }

        // In DapperComplaintRepository.cs
        public async Task<IEnumerable<ComplaintCategory>> GetCategoriesAsync()
        {
            const string sql = "SELECT * FROM ComplaintCategories WHERE IsActive = 1";
            return await _dbConnection.QueryAsync<ComplaintCategory>(sql);
        }
    }
}