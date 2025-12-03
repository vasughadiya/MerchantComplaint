using System.Collections.Generic;
using System.Threading.Tasks;
using MerchantComplaint.Application.DTOs;
using Microsoft.AspNetCore.Http;

namespace MerchantComplaint.Application.Interfaces
{
    public interface IComplaintService
    {
        Task<ComplaintDto> CreateComplaintAsync(ComplaintCreateDto complaintDto, int merchantId, List<IFormFile> files);
        Task<IEnumerable<EnhancedComplaintDto>> GetComplaintsByMerchantIdAsync(int merchantId);
        Task<ComplaintDetailDto?> GetComplaintDetailsAsync(int complaintId, int merchantId);
    }
}