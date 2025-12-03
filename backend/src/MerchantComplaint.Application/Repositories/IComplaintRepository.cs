using MerchantComplaint.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MerchantComplaint.Application.Repositories
{
    public interface IComplaintRepository
    {
        Task<Complaint?> GetByIdAsync(int id);
        Task<IEnumerable<Complaint>> GetByMerchantIdAsync(int merchantId);
        Task<int> CreateAsync(Complaint complaint);
        Task AddAttachmentsAsync(IEnumerable<Attachment> attachments);

        Task<IEnumerable<Complaint>> GetAllAsync();
        Task<bool> UpdateStatusAsync(int id, string status, DateTime? resolvedAt);
        Task<bool> AssignAsync(int id, int agentId);
        Task<IEnumerable<ComplaintCategory>> GetCategoriesAsync(); // <-- Add this line

    }
}