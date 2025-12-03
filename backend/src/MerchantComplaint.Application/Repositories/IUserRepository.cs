using MerchantComplaint.Domain.Entities;
using System.Threading.Tasks;

namespace MerchantComplaint.Application.Repositories
{
    public interface IUserRepository
    {
        Task<User?> GetByUsernameAsync(string username);
        Task<User?> GetByEmailAsync(string email);
        Task<User?> GetByIdAsync(int id);
        Task<int> CreateAsync(User user);
        Task<bool> UpdateAsync(User user);
        Task<IEnumerable<User>> GetSupportAgentsAsync();
    }
}