using Dapper;
using MerchantComplaint.Application.Repositories;
using MerchantComplaint.Domain.Entities;
using System.Data;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace MerchantComplaint.Infrastructure.Repositories
{
    public class DapperStatusRequestRepository : IStatusRequestRepository
    {
        private readonly IDbConnection _dbConnection;
        public DapperStatusRequestRepository(IDbConnection dbConnection)
        {
            _dbConnection = dbConnection;
        }

        public async Task<int> CreateAsync(StatusRequest request)
        {
            const string sql = @"
                INSERT INTO StatusRequests (ComplaintId, RequestedStatus, Notes, RequestedByUserId, CreatedAt)
                VALUES (@ComplaintId, @RequestedStatus, @Notes, @RequestedByUserId, @CreatedAt);
                SELECT LAST_INSERT_ID();";
            return await _dbConnection.ExecuteScalarAsync<int>(sql, request);
        }

        public async Task<StatusRequest?> GetByIdAsync(int id)
        {
            const string sql = "SELECT * FROM StatusRequests WHERE Id = @Id";
            return await _dbConnection.QuerySingleOrDefaultAsync<StatusRequest>(sql, new { Id = id });
        }

        public async Task<IEnumerable<StatusRequest>> GetPendingAsync()
        {
            const string sql = "SELECT * FROM StatusRequests WHERE ProcessedAt IS NULL ORDER BY CreatedAt DESC";
            return await _dbConnection.QueryAsync<StatusRequest>(sql);
        }

        public async Task<IEnumerable<StatusRequest>> GetAllAsync()
        {
            const string sql = "SELECT * FROM StatusRequests ORDER BY CreatedAt DESC";
            return await _dbConnection.QueryAsync<StatusRequest>(sql);
        }

        public async Task<bool> MarkProcessedAsync(int id, int processedByUserId, string decision, string? adminNotes)
        {
            const string sql = @"
                UPDATE StatusRequests
                SET ProcessedAt = UTC_TIMESTAMP(), ProcessedByUserId = @ProcessedByUserId, Decision = @Decision, AdminNotes = @AdminNotes
                WHERE Id = @Id";
            var affected = await _dbConnection.ExecuteAsync(sql, new { ProcessedByUserId = processedByUserId, Decision = decision, AdminNotes = adminNotes, Id = id });
            return affected > 0;
        }
    }
}