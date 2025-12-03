using Microsoft.AspNetCore.Mvc;
using System.Data;
using Dapper;
using Microsoft.Extensions.Logging;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using MerchantComplaint.Application.Repositories;

namespace MerchantComplaintAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TestController : ControllerBase
    {
        private readonly IDbConnection _dbConnection;
        private readonly ILogger<TestController> _logger;
        private readonly IUserRepository _userRepository;

        public TestController(IDbConnection dbConnection, ILogger<TestController> logger, IUserRepository userRepository)
        {
            _dbConnection = dbConnection;
            _logger = logger;
            _userRepository = userRepository;
        }

        [HttpGet("database-connection")]
        public async Task<IActionResult> TestDatabaseConnection()
        {
            try
            {
                var result = await _dbConnection.QuerySingleAsync<int>("SELECT 1");
                return Ok(new { success = true, message = "Database connection successful", result });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, message = "Database connection failed", error = ex.Message });
            }
        }

        [HttpGet("tables")]
        public async Task<IActionResult> TestTables()
        {
            try
            {
                var tables = await _dbConnection.QueryAsync<string>("SHOW TABLES");
                return Ok(new { success = true, tables });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, error = ex.Message });
            }
        }

        [HttpPost("create-test-staff")]
        public async Task<IActionResult> CreateTestStaff()
        {
            try
            {
                const string username = "support_agent_1";
                const string password = "password123";
                
                // Check if user already exists
                var existingUser = await _userRepository.GetByUsernameAsync(username);
                if (existingUser != null)
                {
                    // Update to make sure it's active
                    existingUser.IsActive = true;
                    existingUser.Role = "SupportAgent";
                    await _userRepository.UpdateAsync(existingUser);
                    
                    return Ok(new { 
                        message = "Test staff user already exists and has been activated", 
                        username = username,
                        password = password,
                        role = existingUser.Role,
                        isActive = existingUser.IsActive
                    });
                }

                // Create new test user
                var hashedPassword = BCrypt.Net.BCrypt.HashPassword(password);
                
                var newUser = new MerchantComplaint.Domain.Entities.User
                {
                    Username = username,
                    Email = "support1@example.com",
                    FullName = "Test Support Agent",
                    PasswordHash = hashedPassword,
                    Role = "SupportAgent",
                    IsActive = true, // Make active immediately for testing
                    CreatedAt = DateTime.UtcNow
                };

                var userId = await _userRepository.CreateAsync(newUser);
                
                return Ok(new { 
                    message = "Test staff user created successfully", 
                    userId = userId,
                    username = username,
                    password = password,
                    role = "SupportAgent",
                    isActive = true
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating test staff user");
                return StatusCode(500, new { error = ex.Message, stackTrace = ex.StackTrace });
            }
        }

        [HttpGet("users")]
        public async Task<IActionResult> GetUsers()
        {
            try
            {
                var users = await _dbConnection.QueryAsync(@"
                    SELECT Id, Username, Email, FullName, Role, IsActive, CreatedAt, LastLoginAt 
                    FROM Users 
                    ORDER BY CreatedAt DESC");
                
                return Ok(new { success = true, users });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, error = ex.Message });
            }
        }

        [HttpGet("health")]
        [AllowAnonymous]
        public IActionResult Health()
        {
            return Ok(new { status = "healthy", timestamp = DateTime.UtcNow });
        }

        [HttpGet("auth-test")]
        [Authorize]
        public IActionResult AuthTest()
        {
            try
            {
                var claims = User.Claims.Select(c => new { type = c.Type, value = c.Value }).ToList();
                var userId = User.FindFirstValue("id");
                var role = User.FindFirstValue(ClaimTypes.Role);
                var name = User.FindFirstValue(ClaimTypes.Name);

                return Ok(new
                {
                    message = "Authentication successful",
                    userId = userId,
                    role = role,
                    name = name,
                    claims = claims,
                    timestamp = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in auth test");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("echo")]
        [AllowAnonymous]
        public IActionResult Echo([FromBody] object payload)
        {
            return Ok(new { received = payload, timestamp = DateTime.UtcNow });
        }

        [HttpGet("debug-staff-token")]
        public IActionResult DebugStaffToken()
        {
            try
            {
                var authHeader = Request.Headers["Authorization"].FirstOrDefault();
                
                if (authHeader?.StartsWith("Bearer ") == true)
                {
                    var token = authHeader.Substring("Bearer ".Length).Trim();
                    
                    // Decode the JWT token to inspect claims
                    var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
                    var jsonToken = handler.ReadJwtToken(token);
                    
                    var claims = jsonToken.Claims.Select(c => new { 
                        Type = c.Type, 
                        Value = c.Value 
                    }).ToList();
                    
                    return Ok(new {
                        message = "Token analysis",
                        tokenPresent = true,
                        claims = claims,
                        userId = jsonToken.Claims.FirstOrDefault(c => c.Type == "id")?.Value,
                        role = jsonToken.Claims.FirstOrDefault(c => c.Type == "http://schemas.microsoft.com/ws/2008/06/identity/claims/role")?.Value,
                        username = jsonToken.Claims.FirstOrDefault(c => c.Type == "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name")?.Value
                    });
                }
                
                return Ok(new {
                    message = "No Bearer token found",
                    tokenPresent = false,
                    authHeader = authHeader
                });
            }
            catch (Exception ex)
            {
                return Ok(new {
                    message = "Error analyzing token",
                    error = ex.Message
                });
            }
        }

        [HttpGet("staff-user-data/{username}")]
        public async Task<IActionResult> GetStaffUserData(string username)
        {
            try
            {
                var user = await _userRepository.GetByUsernameAsync(username);
                
                if (user == null)
                {
                    return Ok(new { 
                        message = "User not found",
                        username = username,
                        userFound = false
                    });
                }
                
                // Also check for any assigned tickets
                var ticketCount = await _dbConnection.QuerySingleAsync<int>(
                    "SELECT COUNT(*) FROM Complaints WHERE AssignedToUserId = @UserId", 
                    new { UserId = user.Id });
                
                return Ok(new {
                    message = "User found",
                    userFound = true,
                    user = new {
                        Id = user.Id,
                        Username = user.Username,
                        Email = user.Email,
                        FullName = user.FullName,
                        Role = user.Role,
                        IsActive = user.IsActive,
                        CreatedAt = user.CreatedAt,
                        LastLoginAt = user.LastLoginAt
                    },
                    assignedTicketsCount = ticketCount
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { 
                    message = "Error checking user data", 
                    error = ex.Message 
                });
            }
        }
    }
}