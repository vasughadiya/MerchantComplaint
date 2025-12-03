using MerchantComplaint.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MerchantComplaint.Application.Repositories
{
    public interface IStatusRequestRepository
    {
        Task<int> CreateAsync(StatusRequest request);
        Task<StatusRequest?> GetByIdAsync(int id);
        Task<IEnumerable<StatusRequest>> GetPendingAsync();
        Task<IEnumerable<StatusRequest>> GetAllAsync();
        Task<bool> MarkProcessedAsync(int id, int processedByUserId, string decision, string? adminNotes);
    }
}