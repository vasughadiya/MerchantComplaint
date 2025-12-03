using Dapper;
using MerchantComplaint.Application.Repositories;
using MerchantComplaint.Domain.Entities;
using System.Data;
using System.Threading.Tasks;

namespace MerchantComplaint.Infrastructure.Repositories
{
    public class DapperMerchantRepository : IMerchantRepository
    {
        private readonly IDbConnection _dbConnection;

        public DapperMerchantRepository(IDbConnection dbConnection)
        {
            _dbConnection = dbConnection;
        }

        public async Task<Merchant?> GetByContactNumberAsync(string contactNumber)
        {
            const string sql = "SELECT * FROM Merchants WHERE ContactNumber = @ContactNumber";
            return await _dbConnection.QuerySingleOrDefaultAsync<Merchant>(sql, new { ContactNumber = contactNumber });
        }

        public async Task<Merchant?> GetByIdAsync(int id)
        {
            try
            {
                Console.WriteLine($"DapperMerchantRepository.GetByIdAsync called with ID: {id}");
                const string sql = "SELECT * FROM Merchants WHERE Id = @Id";
                var result = await _dbConnection.QuerySingleOrDefaultAsync<Merchant>(sql, new { Id = id });
                
                if (result == null)
                {
                    Console.WriteLine($"No merchant found with ID: {id}");
                }
                else
                {
                    Console.WriteLine($"Found merchant: ID={result.Id}, Name={result.MerchantName}, Contact={result.ContactNumber}");
                }
                
                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetByIdAsync: {ex.Message}");
                throw;
            }
        }

        public async Task<int> CreateAsync(Merchant merchant)
        {
            try
            {
                Console.WriteLine($"DapperMerchantRepository.CreateAsync called for merchant: {merchant.MerchantName}, Contact: {merchant.ContactNumber}");
                const string sql = @"
                    INSERT INTO Merchants (ContactNumber, MerchantName, Email, BusinessName, BusinessType, BusinessAddress, CreatedAt, UpdatedAt)
                    VALUES (@ContactNumber, @MerchantName, @Email, @BusinessName, @BusinessType, @BusinessAddress, @CreatedAt, @UpdatedAt);
                    SELECT LAST_INSERT_ID();";

                var newId = await _dbConnection.ExecuteScalarAsync<int>(sql, merchant);
                Console.WriteLine($"Created merchant with ID: {newId}");
                return newId;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in CreateAsync: {ex.Message}");
                throw;
            }
        }

        public async Task UpdateAsync(Merchant merchant)
        {
            const string sql = @"
                UPDATE Merchants SET 
                    Otp = @Otp, 
                    OtpExpiry = @OtpExpiry, 
                    LastLogin = @LastLogin,
                    UpdatedAt = @UpdatedAt
                WHERE Id = @Id";

            await _dbConnection.ExecuteAsync(sql, merchant);
        }

        public async Task UpdateProfileAsync(Merchant merchant)
        {
            const string sql = @"
                UPDATE Merchants SET 
                    MerchantName = @MerchantName,
                    Email = @Email,
                    BusinessName = @BusinessName,
                    BusinessType = @BusinessType,
                    BusinessAddress = @BusinessAddress,
                    UpdatedAt = @UpdatedAt
                WHERE Id = @Id";

            await _dbConnection.ExecuteAsync(sql, merchant);
        }

        public async Task UpdateStatusAsync(Merchant merchant)
        {
            try
            {
                Console.WriteLine($"DapperMerchantRepository.UpdateStatusAsync called for merchant ID: {merchant.Id}, IsActive: {merchant.IsActive}");
                
                const string sql = @"
                    UPDATE Merchants SET 
                        IsActive = @IsActive,
                        UpdatedAt = @UpdatedAt
                    WHERE Id = @Id";

                var rowsAffected = await _dbConnection.ExecuteAsync(sql, merchant);
                Console.WriteLine($"Updated {rowsAffected} rows for merchant ID: {merchant.Id}");
                
                if (rowsAffected == 0)
                {
                    Console.WriteLine($"Warning: No rows were updated for merchant ID: {merchant.Id}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in UpdateStatusAsync: {ex.Message}");
                throw;
            }
        }
    }
}