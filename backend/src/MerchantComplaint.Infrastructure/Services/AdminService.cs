using MerchantComplaint.Application.DTOs;
using MerchantComplaint.Application.Interfaces;
using MerchantComplaint.Application.Repositories;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Data;
using Dapper;
using MerchantComplaint.Domain.Entities;
using System;
using System.Data.Common;

namespace MerchantComplaint.Infrastructure.Services
{
    public class AdminService : IAdminService
    {
        private readonly IDbConnection _dbConnection;
        private readonly IComplaintRepository _complaintRepo;
        private readonly IUserRepository _userRepo;
        private readonly IStatusRequestRepository _statusRequestRepo;
        private readonly INotificationService _notificationService;

        public AdminService(IDbConnection dbConnection, IComplaintRepository complaintRepo, IUserRepository userRepo, IStatusRequestRepository statusRequestRepo, INotificationService notificationService)
        {
            _dbConnection = dbConnection;
            _complaintRepo = complaintRepo;
            _userRepo = userRepo;
            _statusRequestRepo = statusRequestRepo;
            _notificationService = notificationService;
        }

        #region Existing Methods
        public async Task<IEnumerable<ComplaintDto>> GetAllComplaintsAsync(TicketFilterDto filter)
        {
            var sql = @"
                SELECT c.*, m.MerchantName 
                FROM Complaints c
                JOIN Merchants m ON c.MerchantId = m.Id
                /**where**/
                ORDER BY c.CreatedAt DESC";

            var builder = new SqlBuilder();
            builder.Where("1=1");

            if (!string.IsNullOrWhiteSpace(filter.Status))
                builder.Where("c.Status = @Status", new { Status = filter.Status });

            if (!string.IsNullOrWhiteSpace(filter.Priority))
                builder.Where("c.Priority = @Priority", new { Priority = filter.Priority });

            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var searchTerm = $"%{filter.SearchTerm}%";
                builder.Where(@"(c.TicketId LIKE @searchTerm OR 
                                 c.ShortDescription LIKE @searchTerm OR 
                                 m.MerchantName LIKE @searchTerm)", new { searchTerm });
            }

            var template = builder.AddTemplate(sql);
            var complaints = await _dbConnection.QueryAsync<ComplaintDto>(template.RawSql, template.Parameters);
            return complaints;
        }

        public async Task<bool> UpdateTicketStatusAsync(int ticketId, UpdateTicketStatusDto statusUpdateDto, int adminUserId)
        {
            var resolvedAt = (statusUpdateDto.NewStatus == "Resolved" || statusUpdateDto.NewStatus == "Closed")
                ? DateTime.UtcNow : (DateTime?)null;

            var success = await _complaintRepo.UpdateStatusAsync(ticketId, statusUpdateDto.NewStatus, resolvedAt);
            if (!success) return false;

            var statusUpdate = new StatusUpdate
            {
                ComplaintId = ticketId,
                Status = statusUpdateDto.NewStatus,
                Notes = statusUpdateDto.InternalNotes,
                UpdatedByUserId = adminUserId,
                CreatedAt = DateTime.UtcNow
            };
            const string historySql = "INSERT INTO StatusUpdates (ComplaintId, Status, Notes, UpdatedByUserId, CreatedAt) VALUES (@ComplaintId, @Status, @Notes, @UpdatedByUserId, @CreatedAt)";
            await _dbConnection.ExecuteAsync(historySql, statusUpdate);

            return true;
        }

        public async Task<bool> AssignTicketAsync(int ticketId, int assignToUserId, int adminUserId)
        {
            var complaint = await _complaintRepo.GetByIdAsync(ticketId);
            if (complaint == null) return false;

            var userToAssign = await _dbConnection.QuerySingleOrDefaultAsync<User>("SELECT * FROM Users WHERE Id = @Id AND IsActive = 1", new { Id = assignToUserId });
            if (userToAssign == null) return false;

            var success = await _complaintRepo.AssignAsync(ticketId, assignToUserId);
            if (!success) return false;

            var statusUpdate = new StatusUpdate
            {
                ComplaintId = ticketId,
                Status = complaint.Status,
                Notes = $"Ticket assigned to {userToAssign.FullName} by admin.",
                UpdatedByUserId = adminUserId,
                CreatedAt = DateTime.UtcNow
            };
            const string historySql = "INSERT INTO StatusUpdates (ComplaintId, Status, Notes, UpdatedByUserId, CreatedAt) VALUES (@ComplaintId, @Status, @Notes, @UpdatedByUserId, @CreatedAt)";
            await _dbConnection.ExecuteAsync(historySql, statusUpdate);

            return true;
        }

        public async Task<AdminComplaintDetailDto?> GetComplaintDetailsForAdminAsync(int ticketId)
        {
            const string sql = @"
                SELECT 
                    c.Id, c.TicketId, c.Status, c.Priority, c.CreatedAt, c.ResolvedAt, c.ShortDescription,
                    m.Id as MerchantId, m.MerchantName, m.ContactNumber as MerchantContactNumber,
                    u.Id as AssignedToUserId, u.FullName as AssignedToUserName,
                    do.DeviceOrderId
                FROM Complaints c
                JOIN Merchants m ON c.MerchantId = m.Id
                LEFT JOIN Users u ON c.AssignedToUserId = u.Id
                LEFT JOIN DeviceOrders do ON c.DeviceOrderId = do.Id
                WHERE c.Id = @ticketId";

            var detailDto = await _dbConnection.QuerySingleOrDefaultAsync<AdminComplaintDetailDto>(sql, new { ticketId });

            if (detailDto != null)
            {
                const string historySql = "SELECT * FROM StatusUpdates WHERE ComplaintId = @ticketId ORDER BY CreatedAt";
                var history = await _dbConnection.QueryAsync<StatusUpdateDto>(historySql, new { ticketId });
                detailDto.History = history.ToList();
            }

            return detailDto;
        }
        #endregion

        #region Dashboard Methods - FIXED
        public async Task<DashboardMetricsDto> GetDashboardMetricsAsync()
        {
            try
            {
                const string sql = @"
                    SELECT 
                        COUNT(*) as TotalTickets,
                        SUM(CASE WHEN Status = 'Open' THEN 1 ELSE 0 END) as OpenTickets,
                        SUM(CASE WHEN Status = 'Resolved' THEN 1 ELSE 0 END) as ResolvedTickets,
                        SUM(CASE WHEN Status = 'In-Progress' THEN 1 ELSE 0 END) as InProgressTickets,
                        SUM(CASE WHEN Status = 'Closed' THEN 1 ELSE 0 END) as ClosedTickets,
                        SUM(CASE WHEN Priority = 'Urgent' THEN 1 ELSE 0 END) as UrgentTickets,
                        SUM(CASE WHEN Priority = 'Normal' THEN 1 ELSE 0 END) as NormalTickets,
                        SUM(CASE WHEN Priority = 'Low' THEN 1 ELSE 0 END) as LowTickets,
                        SUM(CASE WHEN SlaBreachTime IS NOT NULL AND SlaBreachTime < UTC_TIMESTAMP() THEN 1 ELSE 0 END) as SlaBreaches
                    FROM Complaints";

                var metrics = await _dbConnection.QuerySingleOrDefaultAsync<DashboardMetricsDto>(sql);
                
                if (metrics == null)
                {
                    metrics = new DashboardMetricsDto();
                }

                // Get total merchants count
                const string merchantSql = "SELECT COUNT(*) FROM Merchants WHERE IsActive = 1";
                metrics.TotalMerchants = await _dbConnection.QuerySingleOrDefaultAsync<int>(merchantSql);

                return metrics;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error getting dashboard metrics: {ex.Message}", ex);
            }
        }
        #endregion

        #region Enhanced Ticket Management - FIXED
        public async Task<PaginatedResponseDto<EnhancedComplaintDto>> GetAllComplaintsWithPaginationAsync(EnhancedTicketFilterDto filter)
        {
            try
            {
                Console.WriteLine($"=== AdminService.GetAllComplaintsWithPaginationAsync called ===");
                Console.WriteLine($"Filter MerchantId: {filter.MerchantId}");

                var sql = @"
                    SELECT 
                        c.Id, c.TicketId, c.ShortDescription, c.Priority, c.Status, 
                        c.CreatedAt, c.UpdatedAt, c.ResolvedAt, c.SlaBreachTime,
                        c.AssignedToUserId, c.CategoryId, c.MerchantId,
                        m.MerchantName,
                        cc.Name as CategoryName,
                        do.DeviceOrderId,
                        u.FullName as AssignedToUserName,
                        CASE 
                            WHEN c.SlaBreachTime IS NULL THEN 'N/A'
                            WHEN c.SlaBreachTime > UTC_TIMESTAMP() THEN 'On Time'
                            ELSE 'Breached'
                        END as SlaStatus,
                        CASE 
                            WHEN c.SlaBreachTime IS NOT NULL AND c.SlaBreachTime < UTC_TIMESTAMP() THEN 1
                            ELSE 0
                        END as IsSlaBreached
                    FROM Complaints c
                    JOIN Merchants m ON c.MerchantId = m.Id
                    LEFT JOIN ComplaintCategories cc ON c.CategoryId = cc.Id
                    LEFT JOIN DeviceOrders do ON c.DeviceOrderId = do.Id
                    LEFT JOIN Users u ON c.AssignedToUserId = u.Id
                    /**where**/
                    /**orderby**/";

                var countSql = @"
                    SELECT COUNT(*)
                    FROM Complaints c
                    JOIN Merchants m ON c.MerchantId = m.Id
                    LEFT JOIN ComplaintCategories cc ON c.CategoryId = cc.Id
                    LEFT JOIN DeviceOrders do ON c.DeviceOrderId = do.Id
                    LEFT JOIN Users u ON c.AssignedToUserId = u.Id
                    /**where**/";

                var builder = new SqlBuilder();
                builder.Where("1=1");

                ApplyFilters(builder, filter);

                var sortDirection = filter.SortDirection?.ToUpper() == "ASC" ? "ASC" : "DESC";
                var orderBy = filter.SortBy switch
                {
                    "TicketId" => $"c.TicketId {sortDirection}",
                    "MerchantName" => $"m.MerchantName {sortDirection}",
                    "Priority" => $"c.Priority {sortDirection}",
                    "Status" => $"c.Status {sortDirection}",
                    "UpdatedAt" => $"c.UpdatedAt {sortDirection}",
                    _ => $"c.CreatedAt {sortDirection}"
                };
                builder.OrderBy(orderBy);

                var template = builder.AddTemplate(sql);
                var countTemplate = builder.AddTemplate(countSql);

                // Log the generated SQL
                Console.WriteLine($"Generated SQL: {template.RawSql}");
                Console.WriteLine($"SQL Parameters:");
                if (template.Parameters != null)
                {
                    // Handle DynamicParameters properly
                    var dynamicParams = template.Parameters as DynamicParameters;
                    if (dynamicParams != null)
                    {
                        // For DynamicParameters, we need to use reflection or just print the object
                        Console.WriteLine($"  Parameters: {dynamicParams}");
                    }
                    else
                    {
                        // For anonymous objects, convert to string
                        Console.WriteLine($"  Parameters: {template.Parameters}");
                    }
                }

                var totalRecords = await _dbConnection.QuerySingleOrDefaultAsync<int>(countTemplate.RawSql, countTemplate.Parameters);
                Console.WriteLine($"Total records found: {totalRecords}");

                var offset = (filter.Page - 1) * filter.PageSize;
                var parameters = new DynamicParameters();
                parameters.AddDynamicParams(template.Parameters);
                parameters.Add("PageSize", filter.PageSize);
                parameters.Add("Offset", offset);

                var finalSql = template.RawSql + " LIMIT @PageSize OFFSET @Offset";
                Console.WriteLine($"Final SQL with pagination: {finalSql}");
                
                var complaints = await _dbConnection.QueryAsync<EnhancedComplaintDto>(finalSql, parameters);
                Console.WriteLine($"Retrieved {complaints?.Count()} complaints from database");

                return new PaginatedResponseDto<EnhancedComplaintDto>
                {
                    Data = complaints,
                    TotalRecords = totalRecords,
                    CurrentPage = filter.Page,
                    PageSize = filter.PageSize,
                    TotalPages = (int)Math.Ceiling((double)totalRecords / filter.PageSize),
                    HasPreviousPage = filter.Page > 1,
                    HasNextPage = filter.Page < (int)Math.Ceiling((double)totalRecords / filter.PageSize)
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in AdminService.GetAllComplaintsWithPaginationAsync: {ex.Message}");
                throw new Exception($"Error getting paginated complaints: {ex.Message}", ex);
            }
        }

        private void ApplyFilters(SqlBuilder builder, EnhancedTicketFilterDto filter)
        {
            Console.WriteLine($"=== ApplyFilters called ===");

            if (!string.IsNullOrWhiteSpace(filter.Status))
            {
                Console.WriteLine($"Adding Status filter: {filter.Status}");
                builder.Where("c.Status = @Status", new { Status = filter.Status });
            }

            if (!string.IsNullOrWhiteSpace(filter.Priority))
            {
                Console.WriteLine($"Adding Priority filter: {filter.Priority}");
                builder.Where("c.Priority = @Priority", new { Priority = filter.Priority });
            }

            if (filter.CategoryId.HasValue)
            {
                Console.WriteLine($"Adding CategoryId filter: {filter.CategoryId}");
                builder.Where("c.CategoryId = @CategoryId", new { CategoryId = filter.CategoryId });
            }

            if (filter.AssignedToUserId.HasValue)
            {
                Console.WriteLine($"Adding AssignedToUserId filter: {filter.AssignedToUserId}");
                builder.Where("c.AssignedToUserId = @AssignedToUserId", new { AssignedToUserId = filter.AssignedToUserId });
            }

            if (filter.MerchantId.HasValue)
            {
                Console.WriteLine($"Adding MerchantId filter: {filter.MerchantId}");
                builder.Where("c.MerchantId = @MerchantId", new { MerchantId = filter.MerchantId });
            }

            if (filter.CreatedFromDate.HasValue)
            {
                Console.WriteLine($"Adding CreatedFromDate filter: {filter.CreatedFromDate}");
                builder.Where("c.CreatedAt >= @CreatedFromDate", new { CreatedFromDate = filter.CreatedFromDate });
            }

            if (filter.CreatedToDate.HasValue)
            {
                Console.WriteLine($"Adding CreatedToDate filter: {filter.CreatedToDate}");
                builder.Where("c.CreatedAt <= @CreatedToDate", new { CreatedToDate = filter.CreatedToDate });
            }

            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                Console.WriteLine($"Adding SearchTerm filter: {filter.SearchTerm}");
                var searchTerm = $"%{filter.SearchTerm}%";
                builder.Where(@"(c.TicketId LIKE @searchTerm OR 
                                 c.ShortDescription LIKE @searchTerm OR 
                                 m.MerchantName LIKE @searchTerm)", new { searchTerm });
            }

            Console.WriteLine("=== ApplyFilters completed ===");
        }
        #endregion

        #region Bulk Operations - FIXED
        public async Task<bool> BulkAssignTicketsAsync(List<int> ticketIds, int assignToUserId, int adminUserId)
        {
            if (ticketIds == null || ticketIds.Count == 0) return false;

            try
            {
                var userToAssign = await _dbConnection.QuerySingleOrDefaultAsync<User>(
                    "SELECT * FROM Users WHERE Id = @Id AND IsActive = 1", new { Id = assignToUserId });
                if (userToAssign == null) return false;

                if (_dbConnection is DbConnection dbConn && dbConn.State != ConnectionState.Open)
                {
                    await dbConn.OpenAsync();
                }

                using var transaction = _dbConnection.BeginTransaction();
                try
                {
                    var updateSql = "UPDATE Complaints SET AssignedToUserId = @assignToUserId, UpdatedAt = UTC_TIMESTAMP() WHERE Id IN @Ids";
                    await _dbConnection.ExecuteAsync(updateSql, new { assignToUserId, Ids = ticketIds }, transaction);

                    foreach (var ticketId in ticketIds)
                    {
                        var statusUpdateSql = @"
                            INSERT INTO StatusUpdates (ComplaintId, Status, Notes, UpdatedByUserId, CreatedAt)
                            SELECT @ticketId, Status, @notes, @adminUserId, UTC_TIMESTAMP() 
                            FROM Complaints WHERE Id = @ticketId";

                        await _dbConnection.ExecuteAsync(statusUpdateSql, new
                        {
                            ticketId,
                            notes = $"Ticket bulk assigned to {userToAssign.FullName} by admin.",
                            adminUserId
                        }, transaction);
                    }

                    transaction.Commit();
                    return true;
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error in bulk assign: {ex.Message}", ex);
            }
        }

        public async Task<bool> BulkUpdateTicketStatusAsync(List<int> ticketIds, string newStatus, int adminUserId)
        {
            if (ticketIds == null || ticketIds.Count == 0) return false;

            try
            {
                if (_dbConnection is DbConnection dbConn && dbConn.State != ConnectionState.Open)
                {
                    await dbConn.OpenAsync();
                }

                using var transaction = _dbConnection.BeginTransaction();
                try
                {
                    var resolvedAt = (newStatus == "Resolved" || newStatus == "Closed") ? DateTime.UtcNow : (DateTime?)null;

                    var updateSql = @"
                        UPDATE Complaints 
                        SET Status = @newStatus, UpdatedAt = UTC_TIMESTAMP(), ResolvedAt = @resolvedAt 
                        WHERE Id IN @Ids";

                    await _dbConnection.ExecuteAsync(updateSql, new { newStatus, resolvedAt, Ids = ticketIds }, transaction);

                    foreach (var ticketId in ticketIds)
                    {
                        var statusUpdateSql = @"
                            INSERT INTO StatusUpdates (ComplaintId, Status, Notes, UpdatedByUserId, CreatedAt)
                            VALUES (@ticketId, @newStatus, @notes, @adminUserId, UTC_TIMESTAMP())";

                        await _dbConnection.ExecuteAsync(statusUpdateSql, new
                        {
                            ticketId,
                            newStatus,
                            notes = $"Ticket status bulk updated to {newStatus} by admin.",
                            adminUserId
                        }, transaction);
                    }

                    transaction.Commit();
                    return true;
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error in bulk status update: {ex.Message}", ex);
            }
        }
        #endregion

        #region Category Management
        public async Task<IEnumerable<CategoryDto>> GetCategoriesAsync()
        {
            const string sql = @"
                SELECT 
                    cc.Id, cc.Name, cc.Description, cc.IsActive, cc.CreatedAt,
                    COUNT(c.Id) as TotalTickets,
                    SUM(CASE WHEN c.Status = 'Open' THEN 1 ELSE 0 END) as OpenTickets
                FROM ComplaintCategories cc
                LEFT JOIN Complaints c ON cc.Id = c.CategoryId
                GROUP BY cc.Id, cc.Name, cc.Description, cc.IsActive, cc.CreatedAt
                ORDER BY cc.Name";

            return await _dbConnection.QueryAsync<CategoryDto>(sql);
        }

        public async Task<bool> CreateCategoryAsync(CreateCategoryDto categoryDto)
        {
            const string sql = @"
                INSERT INTO ComplaintCategories (Name, Description, IsActive, CreatedAt) 
                VALUES (@Name, @Description, @IsActive, @CreatedAt)";

            var rowsAffected = await _dbConnection.ExecuteAsync(sql, new
            {
                categoryDto.Name,
                categoryDto.Description,
                categoryDto.IsActive,
                CreatedAt = DateTime.UtcNow
            });

            return rowsAffected > 0;
        }

        public async Task<bool> UpdateCategoryAsync(int categoryId, CreateCategoryDto categoryDto)
        {
            const string sql = @"
                UPDATE ComplaintCategories 
                SET Name = @Name, Description = @Description, IsActive = @IsActive, UpdatedAt = @UpdatedAt
                WHERE Id = @categoryId";

            var rowsAffected = await _dbConnection.ExecuteAsync(sql, new
            {
                categoryDto.Name,
                categoryDto.Description,
                categoryDto.IsActive,
                UpdatedAt = DateTime.UtcNow,
                categoryId
            });

            return rowsAffected > 0;
        }

        public async Task<bool> DeleteCategoryAsync(int categoryId)
        {
            const string checkSql = "SELECT COUNT(*) FROM Complaints WHERE CategoryId = @categoryId";
            var usageCount = await _dbConnection.QuerySingleAsync<int>(checkSql, new { categoryId });

            if (usageCount > 0)
            {
                const string softDeleteSql = "UPDATE ComplaintCategories SET IsActive = 0, UpdatedAt = @UpdatedAt WHERE Id = @categoryId";
                var rowsAffected = await _dbConnection.ExecuteAsync(softDeleteSql, new { UpdatedAt = DateTime.UtcNow, categoryId });
                return rowsAffected > 0;
            }
            else
            {
                const string deleteSql = "DELETE FROM ComplaintCategories WHERE Id = @categoryId";
                var rowsAffected = await _dbConnection.ExecuteAsync(deleteSql, new { categoryId });
                return rowsAffected > 0;
            }
        }
        #endregion

        #region Merchant Management - FIXED
        public async Task<PaginatedResponseDto<MerchantDto>> GetMerchantsAsync(MerchantFilterDto filter)
        {
            try
            {
                var sql = @"
                    SELECT 
                        m.Id, 
                        m.MerchantName, 
                        m.ContactNumber, 
                        COALESCE(m.Email, '') as Email,
                        COALESCE(m.BusinessType, '') as BusinessType,
                        m.IsActive, 
                        m.CreatedAt,
                        COUNT(c.Id) as TotalTickets,
                        SUM(CASE WHEN c.Status = 'Open' THEN 1 ELSE 0 END) as OpenTickets,
                        SUM(CASE WHEN c.Status = 'Resolved' THEN 1 ELSE 0 END) as ResolvedTickets,
                        MAX(c.CreatedAt) as LastTicketDate
                    FROM Merchants m
                    LEFT JOIN Complaints c ON m.Id = c.MerchantId
                    /**where**/
                    GROUP BY m.Id, m.MerchantName, m.ContactNumber, m.Email, m.BusinessType, m.IsActive, m.CreatedAt
                    /**orderby**/";

                var countSql = @"
                    SELECT COUNT(DISTINCT m.Id)
                    FROM Merchants m
                    LEFT JOIN Complaints c ON m.Id = c.MerchantId
                    /**where**/";

                var builder = new SqlBuilder();
                builder.Where("1=1");

                if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
                {
                    var searchTerm = $"%{filter.SearchTerm}%";
                    builder.Where("(m.MerchantName LIKE @searchTerm OR COALESCE(m.Email, '') LIKE @searchTerm)", new { searchTerm });
                }

                if (!string.IsNullOrWhiteSpace(filter.BusinessType))
                    builder.Where("m.BusinessType = @BusinessType", new { BusinessType = filter.BusinessType });

                if (filter.IsActive.HasValue)
                    builder.Where("m.IsActive = @IsActive", new { IsActive = filter.IsActive });

                var sortDirection = filter.SortDirection?.ToUpper() == "DESC" ? "DESC" : "ASC";
                var orderBy = filter.SortBy switch
                {
                    "ContactNumber" => $"m.ContactNumber {sortDirection}",
                    "Email" => $"m.Email {sortDirection}",
                    "BusinessType" => $"m.BusinessType {sortDirection}",
                    "CreatedAt" => $"m.CreatedAt {sortDirection}",
                    "TotalTickets" => $"TotalTickets {sortDirection}",
                    _ => $"m.MerchantName {sortDirection}"
                };
                builder.OrderBy(orderBy);

                var template = builder.AddTemplate(sql);
                var countTemplate = builder.AddTemplate(countSql);

                var totalRecords = await _dbConnection.QuerySingleAsync<int>(countTemplate.RawSql, countTemplate.Parameters);

                var offset = (filter.Page - 1) * filter.PageSize;
                var parameters = new DynamicParameters();
                parameters.AddDynamicParams(template.Parameters);
                parameters.Add("PageSize", filter.PageSize);
                parameters.Add("Offset", offset);

                var finalSql = template.RawSql + " LIMIT @PageSize OFFSET @Offset";
                var merchants = await _dbConnection.QueryAsync<MerchantDto>(finalSql, parameters);

                return new PaginatedResponseDto<MerchantDto>
                {
                    Data = merchants,
                    TotalRecords = totalRecords,
                    CurrentPage = filter.Page,
                    PageSize = filter.PageSize,
                    TotalPages = (int)Math.Ceiling((double)totalRecords / filter.PageSize),
                    HasPreviousPage = filter.Page > 1,
                    HasNextPage = filter.Page < Math.Ceiling((double)totalRecords / filter.PageSize)
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetMerchantsAsync: {ex.Message}");
                throw new Exception($"Error retrieving merchants: {ex.Message}", ex);
            }
        }

        public async Task<MerchantDto?> GetMerchantByIdAsync(int merchantId)
        {
            const string sql = @"
                SELECT 
                    m.Id, 
                    m.MerchantName, 
                    m.ContactNumber, 
                    COALESCE(m.Email, '') as Email,
                    COALESCE(m.BusinessType, '') as BusinessType,
                    m.IsActive, 
                    m.CreatedAt,
                    COUNT(c.Id) as TotalTickets,
                    SUM(CASE WHEN c.Status = 'Open' THEN 1 ELSE 0 END) as OpenTickets,
                    SUM(CASE WHEN c.Status = 'Resolved' THEN 1 ELSE 0 END) as ResolvedTickets,
                    MAX(c.CreatedAt) as LastTicketDate
                FROM Merchants m
                LEFT JOIN Complaints c ON m.Id = c.MerchantId
                WHERE m.Id = @merchantId
                GROUP BY m.Id, m.MerchantName, m.ContactNumber, m.Email, m.BusinessType, m.IsActive, m.CreatedAt";

            return await _dbConnection.QuerySingleOrDefaultAsync<MerchantDto>(sql, new { merchantId });
        }
        #endregion

        #region Support Staff Management
        public async Task<IEnumerable<SupportStaffDto>> GetSupportStaffAsync()
        {
            const string sql = @"
                SELECT 
                    u.Id, u.Username, u.Email, u.FullName, u.Role, u.IsActive, u.CreatedAt,
                    COUNT(c.Id) as AssignedTickets,
                    SUM(CASE WHEN c.Status = 'Resolved' THEN 1 ELSE 0 END) as ResolvedTickets
                FROM Users u
                LEFT JOIN Complaints c ON u.Id = c.AssignedToUserId
                WHERE u.Role IN ('Admin', 'SupportAgent')
                GROUP BY u.Id, u.Username, u.Email, u.FullName, u.Role, u.IsActive, u.CreatedAt
                ORDER BY u.FullName";

            return await _dbConnection.QueryAsync<SupportStaffDto>(sql);
        }

        public async Task<bool> CreateSupportStaffAsync(CreateSupportStaffDto staffDto)
        {
            const string checkSql = "SELECT COUNT(*) FROM Users WHERE Username = @Username OR Email = @Email";
            var existingCount = await _dbConnection.QuerySingleAsync<int>(checkSql, new { staffDto.Username, staffDto.Email });

            if (existingCount > 0) return false;

            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(staffDto.Password);

            const string insertSql = @"
                INSERT INTO Users (Username, Email, FullName, PasswordHash, Role, IsActive, CreatedAt) 
                VALUES (@Username, @Email, @FullName, @PasswordHash, @Role, @IsActive, @CreatedAt)";

            var rowsAffected = await _dbConnection.ExecuteAsync(insertSql, new
            {
                staffDto.Username,
                staffDto.Email,
                staffDto.FullName,
                PasswordHash = hashedPassword,
                staffDto.Role,
                staffDto.IsActive,
                CreatedAt = DateTime.UtcNow
            });

            return rowsAffected > 0;
        }

        public async Task<bool> UpdateSupportStaffAsync(int staffId, CreateSupportStaffDto staffDto)
        {
            const string checkSql = "SELECT COUNT(*) FROM Users WHERE (Username = @Username OR Email = @Email) AND Id != @staffId";
            var existingCount = await _dbConnection.QuerySingleAsync<int>(checkSql, new { staffDto.Username, staffDto.Email, staffId });

            if (existingCount > 0) return false;

            string sql = @"
                UPDATE Users 
                SET Username = @Username, Email = @Email, FullName = @FullName, Role = @Role, IsActive = @IsActive, UpdatedAt = @UpdatedAt";

            object parameters;

            if (!string.IsNullOrWhiteSpace(staffDto.Password))
            {
                var hashedPassword = BCrypt.Net.BCrypt.HashPassword(staffDto.Password);
                sql += ", PasswordHash = @PasswordHash";
                parameters = new
                {
                    staffDto.Username,
                    staffDto.Email,
                    staffDto.FullName,
                    staffDto.Role,
                    staffDto.IsActive,
                    PasswordHash = hashedPassword,
                    UpdatedAt = DateTime.UtcNow,
                    staffId
                };
            }
            else
            {
                parameters = new
                {
                    staffDto.Username,
                    staffDto.Email,
                    staffDto.FullName,
                    staffDto.Role,
                    staffDto.IsActive,
                    UpdatedAt = DateTime.UtcNow,
                    staffId
                };
            }

            sql += " WHERE Id = @staffId";

            var rowsAffected = await _dbConnection.ExecuteAsync(sql, parameters);
            return rowsAffected > 0;
        }

        public async Task<bool> DeactivateSupportStaffAsync(int staffId)
        {
            const string sql = "UPDATE Users SET IsActive = 0, UpdatedAt = @UpdatedAt WHERE Id = @staffId AND Role IN ('Admin', 'SupportAgent')";
            var rowsAffected = await _dbConnection.ExecuteAsync(sql, new { UpdatedAt = DateTime.UtcNow, staffId });
            return rowsAffected > 0;
        }
        #endregion

        #region Feedback Management
        public async Task<PaginatedResponseDto<FeedbackDto>> GetFeedbackAsync(FeedbackFilterDto filter)
        {
            var sql = @"
                SELECT 
                    f.Id, f.ComplaintId, f.Rating, f.Comments, f.CreatedAt, f.Status,
                    c.TicketId, m.MerchantName
                FROM Feedback f
                JOIN Complaints c ON f.ComplaintId = c.Id
                JOIN Merchants m ON c.MerchantId = m.Id
                /**where**/
                /**orderby**/";

            var countSql = @"
                SELECT COUNT(*)
                FROM Feedback f
                JOIN Complaints c ON f.ComplaintId = c.Id
                JOIN Merchants m ON c.MerchantId = m.Id
                /**where**/";

            var builder = new SqlBuilder();
            builder.Where("1=1");

            if (filter.Rating.HasValue)
                builder.Where("f.Rating = @Rating", new { Rating = filter.Rating });

            if (!string.IsNullOrWhiteSpace(filter.Status))
                builder.Where("f.Status = @Status", new { Status = filter.Status });

            if (filter.FromDate.HasValue)
                builder.Where("f.CreatedAt >= @FromDate", new { FromDate = filter.FromDate });

            if (filter.ToDate.HasValue)
                builder.Where("f.CreatedAt <= @ToDate", new { ToDate = filter.ToDate });

            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var searchTerm = $"%{filter.SearchTerm}%";
                builder.Where("(c.TicketId LIKE @searchTerm OR m.MerchantName LIKE @searchTerm OR f.Comments LIKE @searchTerm)", new { searchTerm });
            }

            var sortDirection = filter.SortDirection?.ToUpper() == "ASC" ? "ASC" : "DESC";
            var orderBy = filter.SortBy switch
            {
                "Rating" => $"f.Rating {sortDirection}",
                "Status" => $"f.Status {sortDirection}",
                "TicketId" => $"c.TicketId {sortDirection}",
                "MerchantName" => $"m.MerchantName {sortDirection}",
                _ => $"f.CreatedAt {sortDirection}"
            };
            builder.OrderBy(orderBy);

            var template = builder.AddTemplate(sql);
            var countTemplate = builder.AddTemplate(countSql);

            var totalRecords = await _dbConnection.QuerySingleAsync<int>(countTemplate.RawSql, countTemplate.Parameters);

            var offset = (filter.Page - 1) * filter.PageSize;
            var parameters = new DynamicParameters();
            parameters.AddDynamicParams(template.Parameters);
            parameters.Add("PageSize", filter.PageSize);
            parameters.Add("Offset", offset);

            var finalSql = template.RawSql + " LIMIT @PageSize OFFSET @Offset";
            var feedback = await _dbConnection.QueryAsync<FeedbackDto>(finalSql, parameters);

            return new PaginatedResponseDto<FeedbackDto>
            {
                Data = feedback,
                TotalRecords = totalRecords,
                CurrentPage = filter.Page,
                PageSize = filter.PageSize,
                TotalPages = (int)Math.Ceiling((double)totalRecords / filter.PageSize),
                HasPreviousPage = filter.Page > 1,
                HasNextPage = filter.Page < Math.Ceiling((double)totalRecords / filter.PageSize)
            };
        }

        public async Task<bool> UpdateFeedbackStatusAsync(int feedbackId, string status)
        {
            const string sql = "UPDATE Feedback SET Status = @status, UpdatedAt = @UpdatedAt WHERE Id = @feedbackId";
            var rowsAffected = await _dbConnection.ExecuteAsync(sql, new { status, UpdatedAt = DateTime.UtcNow, feedbackId });
            return rowsAffected > 0;
        }
        #endregion

        #region Status Request Management
        public async Task<IEnumerable<StatusRequestDto>> GetStatusRequestsAsync()
        {
            var items = await _statusRequestRepo.GetPendingAsync();
            return items.Select(i => new StatusRequestDto
            {
                Id = i.Id,
                ComplaintId = i.ComplaintId,
                RequestedStatus = i.RequestedStatus,
                Notes = i.Notes,
                RequestedByUserId = i.RequestedByUserId,
                CreatedAt = i.CreatedAt
            });
        }

        public async Task<StatusRequestDto?> GetStatusRequestByIdAsync(int id)
        {
            var i = await _statusRequestRepo.GetByIdAsync(id);
            if (i == null) return null;
            return new StatusRequestDto
            {
                Id = i.Id,
                ComplaintId = i.ComplaintId,
                RequestedStatus = i.RequestedStatus,
                Notes = i.Notes,
                RequestedByUserId = i.RequestedByUserId,
                CreatedAt = i.CreatedAt,
                ProcessedAt = i.ProcessedAt,
                ProcessedByUserId = i.ProcessedByUserId,
                Decision = i.Decision,
                AdminNotes = i.AdminNotes
            };
        }

        public async Task<bool> ProcessStatusRequestAsync(int id, int adminUserId, string decision, string adminNotes)
        {
            var ok = await _statusRequestRepo.MarkProcessedAsync(id, adminUserId, decision, adminNotes);
            if (!ok) return false;

            if (decision?.ToLower() == "approved")
            {
                var req = await _statusRequestRepo.GetByIdAsync(id);
                if (req != null)
                {
                    await _complaintRepo.UpdateStatusAsync(req.ComplaintId, req.RequestedStatus, req.RequestedStatus.ToLower() == "resolved" ? System.DateTime.UtcNow : (System.DateTime?)null);
                }
            }

            return true;
        }
        #endregion
    }
}