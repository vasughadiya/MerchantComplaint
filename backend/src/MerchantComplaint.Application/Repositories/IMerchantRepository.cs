using MerchantComplaint.Domain.Entities;
using System.Threading.Tasks;

namespace MerchantComplaint.Application.Repositories
{
    public interface IMerchantRepository
    {
        Task<Merchant?> GetByContactNumberAsync(string contactNumber);
        Task<Merchant?> GetByIdAsync(int id);
        Task<int> CreateAsync(Merchant merchant);
        Task UpdateAsync(Merchant merchant);
        Task UpdateProfileAsync(Merchant merchant);
        Task UpdateStatusAsync(Merchant merchant);
    }
}