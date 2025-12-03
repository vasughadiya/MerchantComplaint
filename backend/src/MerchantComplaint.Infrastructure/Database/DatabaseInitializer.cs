using System;
using System.IO;
using System.Threading.Tasks;
using System.Data;
using Dapper;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace MerchantComplaint.Infrastructure.Database
{
    public class DatabaseInitializer
    {
        private readonly IDbConnection _dbConnection;
        private readonly IConfiguration _config;

        public DatabaseInitializer(IDbConnection dbConnection, IConfiguration config)
        {
            _dbConnection = dbConnection;
            _config = config;
        }

        public async Task InitializeAsync()
        {
            try
            {
                Console.WriteLine("=== DatabaseInitializer Starting ===");

                // run CreateDatabase.sql and UpdateSchema.sql if present
                var basePath = AppContext.BaseDirectory;
                var createPath = Path.Combine(basePath, "CreateDatabase.sql");
                var updatePath = Path.Combine(basePath, "UpdateSchema.sql");

                Console.WriteLine($"Base path: {basePath}");
                Console.WriteLine($"Create script path: {createPath} (exists: {File.Exists(createPath)})");
                Console.WriteLine($"Update script path: {updatePath} (exists: {File.Exists(updatePath)})");

                if (File.Exists(createPath))
                {
                    Console.WriteLine("Executing CreateDatabase.sql...");
                    var createSql = File.ReadAllText(createPath);
                    await _dbConnection.ExecuteAsync(createSql);
                    Console.WriteLine("CreateDatabase.sql executed successfully");
                }
                if (File.Exists(updatePath))
                {
                    Console.WriteLine("Executing UpdateSchema.sql...");
                    var updateSql = File.ReadAllText(updatePath);
                    await _dbConnection.ExecuteAsync(updateSql);
                    Console.WriteLine("UpdateSchema.sql executed successfully");
                }

                // Ensure essential tables exist (in case UpdateSchema.sql was not applied)
                Console.WriteLine("Ensuring essential tables exist...");
                await EnsureTableExistsAsync("StatusRequests", @"
                    CREATE TABLE IF NOT EXISTS StatusRequests (
                        Id INT AUTO_INCREMENT PRIMARY KEY,
                        ComplaintId INT NOT NULL,
                        RequestedStatus VARCHAR(64) NOT NULL,
                        Notes TEXT NULL,
                        RequestedByUserId INT NOT NULL,
                        CreatedAt DATETIME NOT NULL,
                        ProcessedAt DATETIME NULL,
                        ProcessedByUserId INT NULL,
                        Decision VARCHAR(32) NULL,
                        AdminNotes TEXT NULL,
                        FOREIGN KEY (ComplaintId) REFERENCES Complaints(Id)
                    ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
                ");

                await EnsureTableExistsAsync("Notifications", @"
                    CREATE TABLE IF NOT EXISTS Notifications (
                        Id INT AUTO_INCREMENT PRIMARY KEY,
                        RecipientUserId INT NULL,
                        RecipientRole VARCHAR(64) NULL,
                        TemplateKey VARCHAR(128) NULL,
                        Payload TEXT NULL,
                        Status VARCHAR(32) DEFAULT 'PENDING',
                        CreatedAt DATETIME NOT NULL
                    ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
                ");

                await EnsureTableExistsAsync("ChatMessages", @"
                    CREATE TABLE IF NOT EXISTS ChatMessages (
                        Id INT AUTO_INCREMENT PRIMARY KEY,
                        ComplaintId INT NOT NULL,
                        SenderId INT NOT NULL,
                        SenderType VARCHAR(50) NOT NULL,
                        Message TEXT NOT NULL,
                        IsRead BOOLEAN DEFAULT FALSE,
                        CreatedAt DATETIME NOT NULL,
                        AttachmentUrl VARCHAR(500) NULL,
                        AttachmentName VARCHAR(255) NULL,
                        FOREIGN KEY (ComplaintId) REFERENCES Complaints(Id)
                    ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
                ");

                // Ensure columns exist (MySQL-compatible checks using information_schema)
                Console.WriteLine("Ensuring columns exist...");
                
                await EnsureColumnExistsAsync("ComplaintCategories", "IsActive", "BOOLEAN DEFAULT TRUE");
                await EnsureColumnExistsAsync("ComplaintCategories", "CreatedAt", "DATETIME DEFAULT CURRENT_TIMESTAMP");
                await EnsureColumnExistsAsync("ComplaintCategories", "UpdatedAt", "DATETIME NULL DEFAULT NULL ON UPDATE CURRENT_TIMESTAMP");

                await EnsureColumnExistsAsync("Feedback", "Status", "VARCHAR(50) DEFAULT 'Pending'");
                await EnsureColumnExistsAsync("Feedback", "UpdatedAt", "DATETIME NULL DEFAULT NULL ON UPDATE CURRENT_TIMESTAMP");

                Console.WriteLine("Ensuring Merchants table columns...");
                await EnsureColumnExistsAsync("Merchants", "Email", "VARCHAR(255) NULL");
                await EnsureColumnExistsAsync("Merchants", "BusinessName", "VARCHAR(255) NULL");
                await EnsureColumnExistsAsync("Merchants", "BusinessAddress", "TEXT NULL");
                await EnsureColumnExistsAsync("Merchants", "BusinessType", "VARCHAR(255) NULL");
                await EnsureColumnExistsAsync("Merchants", "UpdatedAt", "DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP");

                Console.WriteLine("Ensuring DeviceOrders table columns...");
                await EnsureColumnExistsAsync("DeviceOrders", "DeviceOrderId", "VARCHAR(255) NULL");
                await EnsureColumnExistsAsync("DeviceOrders", "DeviceType", "VARCHAR(100) NULL");
                await EnsureColumnExistsAsync("DeviceOrders", "SerialNumber", "VARCHAR(255) NULL");
                await EnsureColumnExistsAsync("DeviceOrders", "Status", "VARCHAR(50) DEFAULT 'Active'");

                await EnsureColumnExistsAsync("Users", "UpdatedAt", "DATETIME NULL DEFAULT NULL ON UPDATE CURRENT_TIMESTAMP");
                await EnsureColumnExistsAsync("Users", "LastLoginAt", "DATETIME NULL");

                // Ensure indexes
                Console.WriteLine("Ensuring indexes exist...");
                await EnsureIndexExistsAsync("Complaints", "idx_complaints_status", "Status");
                await EnsureIndexExistsAsync("Complaints", "idx_complaints_priority", "Priority");
                await EnsureIndexExistsAsync("Complaints", "idx_complaints_category", "CategoryId");
                await EnsureIndexExistsAsync("Complaints", "idx_complaints_assigned", "AssignedToUserId");
                await EnsureIndexExistsAsync("Complaints", "idx_complaints_created", "CreatedAt");
                await EnsureIndexExistsAsync("Feedback", "idx_feedback_rating", "Rating");
                await EnsureIndexExistsAsync("Feedback", "idx_feedback_status", "Status");
                await EnsureIndexExistsAsync("ChatMessages", "idx_chat_complaint", "ComplaintId");
                await EnsureIndexExistsAsync("ChatMessages", "idx_chat_sender", "SenderId, SenderType");
                await EnsureIndexExistsAsync("ChatMessages", "idx_chat_created", "CreatedAt");

                Console.WriteLine("=== DatabaseInitializer Completed Successfully ===");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"=== DatabaseInitializer Failed ===");
                Console.WriteLine($"Error: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                throw;
            }
        }

        private async Task EnsureTableExistsAsync(string tableName, string createSql)
        {
            var sql = @"SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @Table";
            var count = await _dbConnection.QuerySingleAsync<int>(sql, new { Table = tableName });
            if (count == 0)
            {
                await _dbConnection.ExecuteAsync(createSql);
            }
        }

        private async Task EnsureColumnExistsAsync(string tableName, string columnName, string columnDefinition)
        {
            try
            {
                Console.WriteLine($"Checking if column {tableName}.{columnName} exists...");
                var sql = @"SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @Table AND COLUMN_NAME = @Column";
                var count = await _dbConnection.QuerySingleAsync<int>(sql, new { Table = tableName, Column = columnName });
                
                if (count == 0)
                {
                    Console.WriteLine($"Column {tableName}.{columnName} does not exist, adding it...");
                    var alterSql = $"ALTER TABLE `{tableName}` ADD COLUMN `{columnName}` {columnDefinition};";
                    Console.WriteLine($"Executing: {alterSql}");
                    await _dbConnection.ExecuteAsync(alterSql);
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
                // Don't throw, just log the error to avoid breaking the entire initialization
            }
        }

        private async Task EnsureIndexExistsAsync(string tableName, string indexName, string columnName)
        {
            var sql = @"SELECT COUNT(*) FROM INFORMATION_SCHEMA.STATISTICS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @Table AND INDEX_NAME = @Index";
            var count = await _dbConnection.QuerySingleAsync<int>(sql, new { Table = tableName, Index = indexName });
            if (count == 0)
            {
                var createSql = $"CREATE INDEX `{indexName}` ON `{tableName}`(`{columnName}`);";
                await _dbConnection.ExecuteAsync(createSql);
            }
        }
    }
}