using MerchantComplaint.Application.DTOs;
using MerchantComplaint.Application.Interfaces;
using MerchantComplaint.Application.Repositories;
using MerchantComplaint.Domain.Entities;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using System.Data;

namespace MerchantComplaint.Infrastructure.Services
{
    public class ComplaintService : IComplaintService
    {
        private readonly IComplaintRepository _complaintRepo;
        private readonly IDbConnection _dbConnection;

        public ComplaintService(IComplaintRepository complaintRepo, IDbConnection dbConnection)
        {
            _complaintRepo = complaintRepo;
            _dbConnection = dbConnection;
        }

        public async Task<ComplaintDto> CreateComplaintAsync(ComplaintCreateDto complaintDto, int merchantId, List<IFormFile> files)
        {
            var newComplaint = new Complaint
            {
                MerchantId = merchantId,
                CategoryId = complaintDto.CategoryId,
                ShortDescription = complaintDto.ShortDescription,
                Priority = complaintDto.Priority,
                Status = "Open",
                TicketId = await GenerateNextTicketIdAsync(),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            // Handle DeviceOrderId if provided
            if (!string.IsNullOrWhiteSpace(complaintDto.DeviceOrOrderId))
            {
                // Try to find existing DeviceOrder or create a new one
                var deviceOrderId = await GetOrCreateDeviceOrderAsync(merchantId, complaintDto.DeviceOrOrderId.Trim());
                newComplaint.DeviceOrderId = deviceOrderId;
            }

            newComplaint.Id = await _complaintRepo.CreateAsync(newComplaint);

            if (files != null && files.Any())
            {
                var attachments = new List<Attachment>();
                foreach (var file in files)
                {
                    var uniqueFileName = $"{Guid.NewGuid()}_{file.FileName}";
                    var filePath = Path.Combine("wwwroot", "uploads", uniqueFileName);

                    // Ensure directory exists
                    Directory.CreateDirectory(Path.GetDirectoryName(filePath));

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }

                    attachments.Add(new Attachment
                    {
                        ComplaintId = newComplaint.Id,
                        FilePath = $"/uploads/{uniqueFileName}",
                        FileName = file.FileName,
                        FileType = file.ContentType,
                        UploadedByMerchantId = merchantId,
                        CreatedAt = DateTime.UtcNow
                    });
                }
                await _complaintRepo.AddAttachmentsAsync(attachments);
            }

            return new ComplaintDto
            {
                Id = newComplaint.Id,
                TicketId = newComplaint.TicketId,
                CategoryId = newComplaint.CategoryId,
                ShortDescription = newComplaint.ShortDescription,
                Priority = newComplaint.Priority,
                Status = newComplaint.Status,
                CreatedAt = newComplaint.CreatedAt
            };
        }

        public async Task<IEnumerable<EnhancedComplaintDto>> GetComplaintsByMerchantIdAsync(int merchantId)
        {
            const string sql = @"
                SELECT 
                    c.Id,
                    c.TicketId,
                    c.ShortDescription,
                    c.Priority,
                    c.Status,
                    c.CreatedAt,
                    c.UpdatedAt,
                    c.ResolvedAt,
                    c.SlaBreachTime,
                    m.MerchantName,
                    m.MerchantId as MerchantCode,
                    cc.Name as CategoryName,
                    cc.Id as CategoryId,
                    COALESCE(do.DeviceOrderId, CAST(do.Id as CHAR), NULL) as DeviceOrderId,
                    c.AssignedToUserId,
                    u.FullName as AssignedToUserName
                FROM Complaints c
                INNER JOIN Merchants m ON c.MerchantId = m.Id
                INNER JOIN ComplaintCategories cc ON c.CategoryId = cc.Id
                LEFT JOIN DeviceOrders do ON c.DeviceOrderId = do.Id
                LEFT JOIN Users u ON c.AssignedToUserId = u.Id
                WHERE c.MerchantId = @MerchantId
                ORDER BY c.CreatedAt DESC";

            var complaints = await _dbConnection.QueryAsync<EnhancedComplaintDto>(sql, new { MerchantId = merchantId });

            return complaints.Select(c => {
                var now = DateTime.UtcNow;
                c.IsSlaBreached = c.SlaBreachTime.HasValue && c.SlaBreachTime.Value < now;
                c.SlaStatus = c.SlaBreachTime.HasValue ? (c.IsSlaBreached ? "Breached" : "On Time") : "N/A";
                return c;
            });
        }

        public async Task<ComplaintDetailDto?> GetComplaintDetailsAsync(int complaintId, int merchantId)
        {
            const string complaintSql = @"
                SELECT 
                    c.*,
                    m.MerchantName,
                    cc.Name as CategoryName,
                    COALESCE(do.DeviceOrderId, CAST(do.Id as CHAR), NULL) as DeviceOrderId,
                    u.FullName as AssignedToUserName
                FROM Complaints c
                INNER JOIN Merchants m ON c.MerchantId = m.Id
                INNER JOIN ComplaintCategories cc ON c.CategoryId = cc.Id
                LEFT JOIN DeviceOrders do ON c.DeviceOrderId = do.Id
                LEFT JOIN Users u ON c.AssignedToUserId = u.Id
                WHERE c.Id = @ComplaintId AND c.MerchantId = @MerchantId";
                
            var complaint = await _dbConnection.QuerySingleOrDefaultAsync<dynamic>(complaintSql, new { ComplaintId = complaintId, MerchantId = merchantId });

            if (complaint == null) return null;

            const string historySql = "SELECT * FROM StatusUpdates WHERE ComplaintId = @ComplaintId ORDER BY CreatedAt";
            var history = await _dbConnection.QueryAsync<StatusUpdate>(historySql, new { ComplaintId = complaintId });

            return new ComplaintDetailDto
            {
                Id = (int)complaint.Id,
                TicketId = (string)complaint.TicketId,
                CategoryName = (string)(complaint.CategoryName ?? "Unknown"),
                ShortDescription = (string)complaint.ShortDescription,
                Priority = (string)complaint.Priority,
                Status = (string)complaint.Status,
                DeviceOrderId = complaint.DeviceOrderId?.ToString(),
                AssignedToUserName = complaint.AssignedToUserName?.ToString(),
                CreatedAt = (DateTime)complaint.CreatedAt,
                UpdatedAt = (DateTime)complaint.UpdatedAt,
                ResolvedAt = complaint.ResolvedAt as DateTime?,
                History = history.Select(h => new StatusUpdateDto { Status = h.Status, Notes = h.Notes, CreatedAt = h.CreatedAt }).ToList()
            };
        }

        private async Task<int?> GetOrCreateDeviceOrderAsync(int merchantId, string deviceOrderRef)
        {
            try
            {
                // First, check if this device order reference already exists for this merchant
                // Try with DeviceOrderId column first (new schema), then fallback to Id-based lookup
                const string checkSql = @"
                    SELECT Id FROM DeviceOrders 
                    WHERE MerchantId = @MerchantId 
                    AND (
                        (DeviceOrderId IS NOT NULL AND DeviceOrderId = @DeviceOrderRef) 
                        OR 
                        (DeviceOrderId IS NULL AND CAST(Id AS CHAR) = @DeviceOrderRef)
                    )
                    LIMIT 1";
                
                var existingId = await _dbConnection.QuerySingleOrDefaultAsync<int?>(checkSql, 
                    new { MerchantId = merchantId, DeviceOrderRef = deviceOrderRef });

                if (existingId.HasValue)
                    return existingId.Value;

                // Create new device order entry with proper DeviceOrderId
                const string insertSql = @"
                    INSERT INTO DeviceOrders (MerchantId, DeviceOrderId, Status, CreatedAt) 
                    VALUES (@MerchantId, @DeviceOrderRef, 'Active', NOW());
                    SELECT LAST_INSERT_ID();";
                    
                var newId = await _dbConnection.ExecuteScalarAsync<int>(insertSql, 
                    new { MerchantId = merchantId, DeviceOrderRef = deviceOrderRef });

                return newId;
            }
            catch (Exception ex)
            {
                // If there's an issue with DeviceOrderId column, fall back to simpler approach
                Console.WriteLine($"DeviceOrder creation error: {ex.Message}. Using fallback approach.");
                
                // Fallback: just return null so the complaint is created without device order reference
                return null;
            }
        }

        private async Task<string> GenerateNextTicketIdAsync()
        {
            var today = DateTime.UtcNow.ToString("yyyyMMdd");
            var prefix = $"MC-{today}-";

            const string sql = "SELECT TicketId FROM Complaints WHERE TicketId LIKE @Prefix ORDER BY TicketId DESC LIMIT 1";
            var lastTicketToday = await _dbConnection.QuerySingleOrDefaultAsync<string>(sql, new { Prefix = $"{prefix}%" });

            int nextSequence = 1;
            if (lastTicketToday != null)
            {
                var lastSequenceStr = lastTicketToday.Split('-').Last();
                if (int.TryParse(lastSequenceStr, out int lastSequence))
                {
                    nextSequence = lastSequence + 1;
                }
            }
            return $"{prefix}{nextSequence:D3}";
        }
    }
}