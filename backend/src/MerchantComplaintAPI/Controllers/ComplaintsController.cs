using MerchantComplaint.Application.DTOs;
using MerchantComplaint.Application.Interfaces;
using MerchantComplaint.Application.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using System;
using System.Data;
using Dapper;

[ApiController]
[Route("api/[controller]")]
[Authorize] // This attribute protects all endpoints in this controller
public class ComplaintsController : ControllerBase
{
    private readonly IComplaintService _complaintService;
    private readonly IComplaintRepository _complaintRepository; // <-- Changed dependency
    private readonly IStatusRequestRepository _statusRequestRepository;
    private readonly INotificationService _notificationService;
    private readonly IMerchantRepository _merchantRepository; // Add this

    public ComplaintsController(IComplaintService complaintService, IComplaintRepository complaintRepository, IStatusRequestRepository statusRequestRepository, INotificationService notificationService, IMerchantRepository merchantRepository)
    {
        _complaintService = complaintService;
        _complaintRepository = complaintRepository; // <-- Changed dependency
        _statusRequestRepository = statusRequestRepository;
        _notificationService = notificationService;
        _merchantRepository = merchantRepository; // Add this
    }

    // Helper method to check merchant activation status
    private async Task<IActionResult?> CheckMerchantActivation()
    {
        var merchantIdClaim = User.FindFirstValue("id");
        if (string.IsNullOrEmpty(merchantIdClaim) || !int.TryParse(merchantIdClaim, out int merchantId))
        {
            return Unauthorized(new { message = "Invalid merchant ID" });
        }

        var merchant = await _merchantRepository.GetByIdAsync(merchantId);
        if (merchant == null)
        {
            return NotFound(new { message = "Merchant not found" });
        }

        if (!merchant.IsActive)
        {
            return StatusCode(403, new { 
                message = "Your account has been deactivated by the administrator. Please contact support.",
                isActive = false,
                merchantName = merchant.MerchantName
            });
        }

        return null; // Merchant is active, continue
    }

    [HttpGet("categories")]
    [AllowAnonymous]
    public async Task<IActionResult> GetCategories()
    {
        var categories = await _complaintRepository.GetCategoriesAsync();
        return Ok(categories);
    }

    [HttpPost]
    public async Task<IActionResult> CreateComplaint([FromForm] ComplaintCreateDto complaintDto, [FromForm] List<IFormFile> files)
    {
        // Check merchant activation status first
        var activationCheck = await CheckMerchantActivation();
        if (activationCheck != null) return activationCheck;

        var merchantIdClaim = User.FindFirstValue("id");
        if (string.IsNullOrEmpty(merchantIdClaim) || !int.TryParse(merchantIdClaim, out int merchantId))
        {
            return Unauthorized();
        }

        var newComplaint = await _complaintService.CreateComplaintAsync(complaintDto, merchantId, files);

        return Ok(newComplaint);
    }

    [HttpGet]
    public async Task<IActionResult> GetComplaints()
    {
        try
        {
            // Check merchant activation status first
            var activationCheck = await CheckMerchantActivation();
            if (activationCheck != null) return activationCheck;

            // Log all claims for debugging
            Console.WriteLine("ComplaintsController.GetComplaints - Claims:");
            foreach (var claim in User.Claims)
            {
                Console.WriteLine($"  {claim.Type}: {claim.Value}");
            }

            var merchantIdClaim = User.FindFirstValue("id");
            Console.WriteLine($"Found merchant ID claim: {merchantIdClaim}");
            
            if (string.IsNullOrEmpty(merchantIdClaim) || !int.TryParse(merchantIdClaim, out int merchantId))
            {
                Console.WriteLine("Failed to parse merchant ID from claims");
                return Unauthorized("Invalid or missing merchant ID in token");
            }

            Console.WriteLine($"Getting complaints for merchant ID: {merchantId}");
            var complaints = await _complaintService.GetComplaintsByMerchantIdAsync(merchantId);
            Console.WriteLine($"Found {complaints?.Count()} complaints");
            
            return Ok(complaints);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in GetComplaints: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
            return StatusCode(500, "Internal server error");
        }
    }
    [HttpGet("{id}")]
    public async Task<IActionResult> GetComplaintById(int id)
    {
        // Check merchant activation status first
        var activationCheck = await CheckMerchantActivation();
        if (activationCheck != null) return activationCheck;

        var merchantIdClaim = User.FindFirstValue("id");
        if (string.IsNullOrEmpty(merchantIdClaim) || !int.TryParse(merchantIdClaim, out int merchantId))
        {
            return Unauthorized();
        }

        var complaintDetails = await _complaintService.GetComplaintDetailsAsync(id, merchantId);

        if (complaintDetails == null)
        {
            // Return 404 Not Found if the complaint doesn't exist OR doesn't belong to this merchant
            return NotFound();
        }

        return Ok(complaintDetails);
    }

    [HttpPost("{id}/status-requests")]
    public async Task<IActionResult> RequestStatusChange(int id, [FromBody] StatusRequestCreateDto dto)
    {
        var userIdClaim = User.FindFirstValue("id");
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            return Unauthorized();

        // Basic check: ensure complaint exists
        var complaint = await _complaintRepository.GetByIdAsync(id);
        if (complaint == null) return NotFound();

        // Ensure the requesting user is the owner (merchant) of the complaint
        if (complaint.MerchantId != userId)
        {
            // If the user is not the owner, forbid this action
            return Forbid();
        }

        // Create status request record
        var sr = new MerchantComplaint.Domain.Entities.StatusRequest
        {
            ComplaintId = id,
            RequestedStatus = dto.RequestedStatus,
            Notes = dto.Notes,
            RequestedByUserId = userId,
            CreatedAt = System.DateTime.UtcNow
        };

        var newId = await _statusRequestRepository.CreateAsync(sr);

        // Notify admins about the new request
        var notif = new MerchantComplaint.Application.DTOs.NotificationDto
        {
            RecipientRole = "Admin",
            TemplateKey = "status_request_created",
            Payload = System.Text.Json.JsonSerializer.Serialize(new { requestId = newId, complaintId = id, requestedStatus = dto.RequestedStatus, merchantId = userId }),
            Status = "PENDING",
            CreatedAt = System.DateTime.UtcNow
        };
        await _notificationService.CreateNotificationAsync(notif);

        return Ok(new { requestId = newId });
    }

    [HttpGet("merchant/me")]
    public async Task<IActionResult> GetMerchantProfile()
    {
        try
        {
            Console.WriteLine("=== ComplaintsController.GetMerchantProfile called ===");
            
            var merchantIdClaim = User.FindFirstValue("id");
            Console.WriteLine($"Found merchant ID claim: {merchantIdClaim}");
            
            if (string.IsNullOrEmpty(merchantIdClaim) || !int.TryParse(merchantIdClaim, out int merchantId))
            {
                Console.WriteLine("Failed to parse merchant ID from claims");
                return Unauthorized(new { message = "Invalid or missing merchant ID in token" });
            }

            // Check merchant activation status
            var activationCheck = await CheckMerchantActivation();
            if (activationCheck != null)
            {
                return activationCheck;
            }

            // Get merchant repository from DI
            var merchantRepo = HttpContext.RequestServices.GetService<IMerchantRepository>();
            if (merchantRepo == null)
            {
                return StatusCode(500, new { message = "Merchant repository not available" });
            }

            Console.WriteLine($"Getting merchant profile for ID: {merchantId}");
            var merchant = await merchantRepo.GetByIdAsync(merchantId);
            
            if (merchant == null)
            {
                Console.WriteLine($"Merchant with ID {merchantId} not found in database");
                return NotFound(new { message = "Merchant profile not found" });
            }

            Console.WriteLine($"Found merchant: {merchant.MerchantName}");
            var merchantProfile = new MerchantProfileDto
            {
                Id = merchant.Id,
                MerchantName = merchant.MerchantName,
                MerchantCode = merchant.MerchantId,
                ContactNumber = merchant.ContactNumber,
                Email = merchant.Email,
                BusinessName = merchant.BusinessName,
                BusinessType = merchant.BusinessType,
                BusinessAddress = merchant.BusinessAddress
            };

            return Ok(merchantProfile);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in GetMerchantProfile: {ex}");
            return StatusCode(500, new { message = $"Error retrieving merchant profile: {ex.Message}" });
        }
    }

    [HttpPut("merchant/me")]
    public async Task<IActionResult> UpdateMerchantProfile([FromBody] UpdateMerchantProfileDto updateDto)
    {
        try
        {
            Console.WriteLine("=== ComplaintsController.UpdateMerchantProfile called ===");
            
            if (updateDto == null)
            {
                return BadRequest(new { message = "Profile data is required" });
            }
            
            var merchantIdClaim = User.FindFirstValue("id");
            if (string.IsNullOrEmpty(merchantIdClaim) || !int.TryParse(merchantIdClaim, out int merchantId))
            {
                return Unauthorized(new { message = "Invalid or missing merchant ID in token" });
            }

            // Get merchant repository from DI
            var merchantRepo = HttpContext.RequestServices.GetService<IMerchantRepository>();
            if (merchantRepo == null)
            {
                return StatusCode(500, new { message = "Merchant repository not available" });
            }

            // Check merchant activation status
            var activationCheck = await CheckMerchantActivation();
            if (activationCheck != null)
            {
                return activationCheck;
            }

            Console.WriteLine($"Updating profile for merchant ID: {merchantId}");
            var merchant = await merchantRepo.GetByIdAsync(merchantId);
            
            if (merchant == null)
            {
                Console.WriteLine($"Merchant with ID {merchantId} not found for update");
                return NotFound(new { message = "Merchant not found" });
            }

            // Update merchant profile fields
            Console.WriteLine($"Updating merchant name from '{merchant.MerchantName}' to '{updateDto.MerchantName}'");
            
            if (!string.IsNullOrWhiteSpace(updateDto.MerchantName))
                merchant.MerchantName = updateDto.MerchantName.Trim();
                
            if (updateDto.Email != null)
                merchant.Email = string.IsNullOrWhiteSpace(updateDto.Email) ? null : updateDto.Email.Trim();
                
            if (updateDto.BusinessName != null)
                merchant.BusinessName = string.IsNullOrWhiteSpace(updateDto.BusinessName) ? null : updateDto.BusinessName.Trim();
                
            if (updateDto.BusinessType != null)
                merchant.BusinessType = string.IsNullOrWhiteSpace(updateDto.BusinessType) ? null : updateDto.BusinessType.Trim();
                
            if (updateDto.BusinessAddress != null)
                merchant.BusinessAddress = string.IsNullOrWhiteSpace(updateDto.BusinessAddress) ? null : updateDto.BusinessAddress.Trim();
            
            merchant.UpdatedAt = DateTime.UtcNow;

            await merchantRepo.UpdateProfileAsync(merchant);
            Console.WriteLine("Profile updated successfully");

            var updatedProfile = new MerchantProfileDto
            {
                Id = merchant.Id,
                MerchantName = merchant.MerchantName,
                MerchantCode = merchant.MerchantId,
                ContactNumber = merchant.ContactNumber,
                Email = merchant.Email,
                BusinessName = merchant.BusinessName,
                BusinessType = merchant.BusinessType,
                BusinessAddress = merchant.BusinessAddress
            };

            return Ok(updatedProfile);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in UpdateMerchantProfile: {ex}");
            return StatusCode(500, new { message = $"Error updating merchant profile: {ex.Message}" });
        }
    }

    [HttpGet("debug/update-schema")]
    public async Task<IActionResult> UpdateDatabaseSchema()
    {
        try
        {
            Console.WriteLine("=== Manual Schema Update Called ===");
            
            // Get database connection from DI
            var dbConnection = HttpContext.RequestServices.GetService<IDbConnection>();
            if (dbConnection == null)
            {
                return StatusCode(500, new { message = "Database connection not available" });
            }

            // Manually add the missing columns
            await EnsureColumnExistsAsync(dbConnection, "Merchants", "Email", "VARCHAR(255) NULL");
            await EnsureColumnExistsAsync(dbConnection, "Merchants", "BusinessName", "VARCHAR(255) NULL");
            await EnsureColumnExistsAsync(dbConnection, "Merchants", "BusinessAddress", "TEXT NULL");
            await EnsureColumnExistsAsync(dbConnection, "Merchants", "BusinessType", "VARCHAR(255) NULL");

            Console.WriteLine("Schema update completed successfully");
            return Ok(new { message = "Database schema updated successfully" });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error updating schema: {ex}");
            return StatusCode(500, new { message = $"Error updating schema: {ex.Message}" });
        }
    }

    private async Task EnsureColumnExistsAsync(IDbConnection dbConnection, string tableName, string columnName, string columnDefinition)
    {
        try
        {
            Console.WriteLine($"Checking column {tableName}.{columnName}");
            
            // Check if column exists
            var sql = @"SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @Table AND COLUMN_NAME = @Column";
            var count = await dbConnection.QuerySingleAsync<int>(sql, new { Table = tableName, Column = columnName });
            
            if (count == 0)
            {
                Console.WriteLine($"Adding column {tableName}.{columnName}");
                var alterSql = $"ALTER TABLE `{tableName}` ADD COLUMN `{columnName}` {columnDefinition};";
                await dbConnection.ExecuteAsync(alterSql);
                Console.WriteLine($"Successfully added column {tableName}.{columnName}");
            }
            else
            {
                Console.WriteLine($"Column {tableName}.{columnName} already exists");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error ensuring column {tableName}.{columnName}: {ex.Message}");
            throw;
        }
    }

    [HttpGet("debug/fix-database")]
    public async Task<IActionResult> FixDatabase()
    {
        try
        {
            Console.WriteLine("=== Direct Database Fix Called ===");
            
            // Get database connection from DI
            var dbConnection = HttpContext.RequestServices.GetService<IDbConnection>();
            if (dbConnection == null)
            {
                return StatusCode(500, new { message = "Database connection not available" });
            }

            var results = new List<string>();

            // List of SQL commands to ensure columns exist
            var sqlCommands = new[]
            {
                "ALTER TABLE Merchants ADD COLUMN Email VARCHAR(255) NULL",
                "ALTER TABLE Merchants ADD COLUMN BusinessName VARCHAR(255) NULL", 
                "ALTER TABLE Merchants ADD COLUMN BusinessAddress TEXT NULL",
                "ALTER TABLE Merchants ADD COLUMN BusinessType VARCHAR(255) NULL"
            };

            foreach (var sqlCommand in sqlCommands)
            {
                try
                {
                    Console.WriteLine($"Executing: {sqlCommand}");
                    await dbConnection.ExecuteAsync(sqlCommand);
                    results.Add($"✓ {sqlCommand}");
                    Console.WriteLine($"Success: {sqlCommand}");
                }
                catch (Exception ex)
                {
                    if (ex.Message.Contains("Duplicate column name") || ex.Message.Contains("already exists"))
                    {
                        results.Add($"○ Column already exists: {sqlCommand}");
                        Console.WriteLine($"Column already exists: {sqlCommand}");
                    }
                    else
                    {
                        results.Add($"✗ Error: {sqlCommand} - {ex.Message}");
                        Console.WriteLine($"Error: {sqlCommand} - {ex.Message}");
                    }
                }
            }

            // Check current table structure
            try
            {
                var tableInfo = await dbConnection.QueryAsync("DESCRIBE Merchants");
                Console.WriteLine("Current Merchants table structure:");
                foreach (var column in tableInfo)
                {
                    Console.WriteLine($"  {column}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Could not describe table: {ex.Message}");
            }

            return Ok(new { 
                message = "Database fix completed", 
                results = results.ToArray(),
                note = "Check console for detailed logs" 
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in database fix: {ex}");
            return StatusCode(500, new { message = $"Error fixing database: {ex.Message}" });
        }
    }

    [HttpGet("debug/fix-device-orders")]
    public async Task<IActionResult> FixDeviceOrdersSchema()
    {
        try
        {
            Console.WriteLine("=== Fixing DeviceOrders Schema ===");
            
            // Get database connection from DI
            var dbConnection = HttpContext.RequestServices.GetService<IDbConnection>();
            if (dbConnection == null)
            {
                return StatusCode(500, new { message = "Database connection not available" });
            }

            var results = new List<string>();

            // Add DeviceOrderId column if it doesn't exist
            try
            {
                await dbConnection.ExecuteAsync("ALTER TABLE DeviceOrders ADD COLUMN IF NOT EXISTS DeviceOrderId VARCHAR(255) NULL");
                results.Add("✓ Added DeviceOrderId column to DeviceOrders table");
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("Duplicate column"))
                {
                    results.Add("○ DeviceOrderId column already exists");
                }
                else
                {
                    results.Add($"✗ Error adding DeviceOrderId: {ex.Message}");
                }
            }

            // Add other missing columns
            var columnsToAdd = new Dictionary<string, string>
            {
                ["DeviceType"] = "VARCHAR(100) NULL",
                ["SerialNumber"] = "VARCHAR(255) NULL",
                ["Status"] = "VARCHAR(50) DEFAULT 'Active'"
            };

            foreach (var column in columnsToAdd)
            {
                try
                {
                    await dbConnection.ExecuteAsync($"ALTER TABLE DeviceOrders ADD COLUMN IF NOT EXISTS {column.Key} {column.Value}");
                    results.Add($"✓ Added {column.Key} column");
                }
                catch (Exception ex)
                {
                    if (ex.Message.Contains("Duplicate column"))
                    {
                        results.Add($"○ {column.Key} column already exists");
                    }
                    else
                    {
                        results.Add($"✗ Error adding {column.Key}: {ex.Message}");
                    }
                }
            }

            // Check current DeviceOrders table structure
            try
            {
                var tableInfo = await dbConnection.QueryAsync("DESCRIBE DeviceOrders");
                Console.WriteLine("Current DeviceOrders table structure:");
                foreach (var column in tableInfo)
                {
                    Console.WriteLine($"  {column}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Could not describe DeviceOrders table: {ex.Message}");
            }

            return Ok(new { 
                message = "DeviceOrders schema fix completed", 
                results = results.ToArray(),
                note = "Check console for detailed logs" 
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in DeviceOrders schema fix: {ex}");
            return StatusCode(500, new { message = $"Error fixing DeviceOrders schema: {ex.Message}" });
        }
    }
}