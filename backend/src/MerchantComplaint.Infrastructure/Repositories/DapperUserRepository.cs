using Dapper;
using MerchantComplaint.Application.Repositories;
using MerchantComplaint.Domain.Entities;
using System.Data;
using System.Threading.Tasks;

namespace MerchantComplaint.Infrastructure.Repositories
{
    public class DapperUserRepository : IUserRepository
    {
        private readonly IDbConnection _dbConnection;

        public DapperUserRepository(IDbConnection dbConnection)
        {
            _dbConnection = dbConnection;
        }

        public async Task<User?> GetByUsernameAsync(string username)
        {
            const string sql = "SELECT * FROM Users WHERE Username = @Username AND IsActive = 1";
            return await _dbConnection.QuerySingleOrDefaultAsync<User>(sql, new { Username = username });
        }

        public async Task<User?> GetByEmailAsync(string email)
        {
            const string sql = "SELECT * FROM Users WHERE Email = @Email";
            return await _dbConnection.QuerySingleOrDefaultAsync<User>(sql, new { Email = email });
        }

        public async Task<User?> GetByIdAsync(int id)
        {
            try
            {
                Console.WriteLine($"DapperUserRepository.GetByIdAsync called with id: {id}");
                
                const string sql = "SELECT * FROM Users WHERE Id = @Id";
                Console.WriteLine($"Executing SQL: {sql} with Id = {id}");
                
                var user = await _dbConnection.QuerySingleOrDefaultAsync<User>(sql, new { Id = id });
                
                Console.WriteLine($"GetByIdAsync result: {(user != null ? $"Found user {user.Username} (Active: {user.IsActive})" : "User not found")}");
                
                return user;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetByIdAsync: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                throw;
            }
        }

        public async Task<int> CreateAsync(User user)
        {
            const string sql = @"
                INSERT INTO Users (Username, Email, FullName, PasswordHash, Role, IsActive, CreatedAt) 
                VALUES (@Username, @Email, @FullName, @PasswordHash, @Role, @IsActive, @CreatedAt);
                SELECT LAST_INSERT_ID();";
            
            return await _dbConnection.QuerySingleAsync<int>(sql, user);
        }

        public async Task<bool> UpdateAsync(User user)
        {
            const string sql = @"
                UPDATE Users 
                SET Username = @Username, Email = @Email, FullName = @FullName, 
                    PasswordHash = @PasswordHash, Role = @Role, IsActive = @IsActive, 
                    LastLoginAt = @LastLoginAt, UpdatedAt = @UpdatedAt
                WHERE Id = @Id";
            
            var rowsAffected = await _dbConnection.ExecuteAsync(sql, user);
            return rowsAffected > 0;
        }

        public async Task<IEnumerable<User>> GetSupportAgentsAsync()
        {
            const string sql = "SELECT * FROM Users WHERE Role = 'SupportAgent' AND IsActive = 1";
            return await _dbConnection.QueryAsync<User>(sql);
        }
    }
}