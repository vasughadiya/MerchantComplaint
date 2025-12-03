//using Microsoft.AspNetCore.Mvc;
//using System.Threading.Tasks;
//using Dapper;
//using System.Data;
//using MerchantComplaint.Application.DTOs;
//using MerchantComplaint.Domain.Entities; // Assuming you create a Customer.cs entity

//[ApiController]
//[Route("api/[controller]")]
//public class CustomerController : ControllerBase
//{
//    private readonly IDbConnection _dbConnection;

//    public CustomerController(IDbConnection dbConnection)
//    {
//        _dbConnection = dbConnection;
//    }

//    [HttpPost("signup")]
//    public async Task<IActionResult> SignUp([FromBody] CustomerSignUpDto customerDto)
//    {
//        // Check if customer already exists
//        var existingCustomer = await _dbConnection.QuerySingleOrDefaultAsync<Customer>(
//            "SELECT * FROM Customers WHERE ContactNumber = @ContactNumber",
//            new { customerDto.ContactNumber });

//        if (existingCustomer != null)
//        {
//            return Conflict(new { Message = "A customer with this contact number already exists." });
//        }

//        const string sql = @"
//            INSERT INTO Customers (Name, ContactNumber, BusinessName, BusinessAddress)
//            VALUES (@Name, @ContactNumber, @BusinessName, @BusinessAddress);";

//        await _dbConnection.ExecuteAsync(sql, customerDto);

//        return Ok(new { Message = "Customer signed up successfully." });
//    }
//}