using Microsoft.AspNetCore.Mvc;
using System;
using System.Data;
using System.Threading.Tasks;
using MerchantComplaint.Infrastructure.Database;
using Dapper;

namespace MerchantComplaintAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class HealthController : ControllerBase
    {
        private readonly IDbConnection _dbConnection;

        public HealthController(IDbConnection dbConnection)
        {
            _dbConnection = dbConnection;
        }

        [HttpGet]
        public IActionResult Get()
        {
            return Ok(new { status = "healthy", timestamp = DateTime.UtcNow });
        }

        [HttpGet("db")]
        public async Task<IActionResult> DatabaseHealth()
        {
            try
            {
                // Simple database connectivity check
                var result = await _dbConnection.QuerySingleAsync<int>("SELECT 1");
                
                return Ok(new { 
                    status = "healthy", 
                    database = "connected",
                    timestamp = DateTime.UtcNow 
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { 
                    status = "unhealthy", 
                    database = "disconnected",
                    error = ex.Message,
                    timestamp = DateTime.UtcNow 
                });
            }
        }

        [HttpGet("merchants-test")]
        public IActionResult MerchantsTest()
        {
            return Ok(new { message = "Merchants controller area is accessible" });
        }

        [HttpGet("update-schema")]
        public async Task<IActionResult> UpdateSchema()
        {
            try
            {
                // Get database initializer from DI
                var dbInitializer = HttpContext.RequestServices.GetService<DatabaseInitializer>();
                if (dbInitializer == null)
                {
                    return StatusCode(500, new { message = "Database initializer not available" });
                }

                // Run database initialization
                await dbInitializer.InitializeAsync();

                return Ok(new { message = "Database schema updated successfully" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating schema: {ex}");
                return StatusCode(500, new { message = $"Error updating schema: {ex.Message}" });
            }
        }
    }
}