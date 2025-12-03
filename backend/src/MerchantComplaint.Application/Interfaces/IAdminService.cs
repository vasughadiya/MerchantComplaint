using MerchantComplaint.Application.DTOs;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MerchantComplaint.Application.Interfaces
{
    public interface IAdminService
    {
        // Existing methods
        Task<IEnumerable<ComplaintDto>> GetAllComplaintsAsync(TicketFilterDto filter);
        Task<bool> UpdateTicketStatusAsync(int ticketId, UpdateTicketStatusDto statusUpdateDto, int adminUserId);
        Task<bool> AssignTicketAsync(int ticketId, int assignToUserId, int adminUserId);
        Task<AdminComplaintDetailDto?> GetComplaintDetailsForAdminAsync(int ticketId);

        // Dashboard methods
        Task<DashboardMetricsDto> GetDashboardMetricsAsync();

        // Enhanced ticket management
        Task<PaginatedResponseDto<EnhancedComplaintDto>> GetAllComplaintsWithPaginationAsync(EnhancedTicketFilterDto filter);

        // Bulk operations
        Task<bool> BulkAssignTicketsAsync(List<int> ticketIds, int assignToUserId, int adminUserId);
        Task<bool> BulkUpdateTicketStatusAsync(List<int> ticketIds, string newStatus, int adminUserId);

        // Category management
        Task<IEnumerable<CategoryDto>> GetCategoriesAsync();
        Task<bool> CreateCategoryAsync(CreateCategoryDto categoryDto);
        Task<bool> UpdateCategoryAsync(int categoryId, CreateCategoryDto categoryDto);
        Task<bool> DeleteCategoryAsync(int categoryId);

        // Merchant management
        Task<PaginatedResponseDto<MerchantDto>> GetMerchantsAsync(MerchantFilterDto filter);
        Task<MerchantDto?> GetMerchantByIdAsync(int merchantId);

        // Support staff management
        Task<IEnumerable<SupportStaffDto>> GetSupportStaffAsync();
        Task<bool> CreateSupportStaffAsync(CreateSupportStaffDto staffDto);
        Task<bool> UpdateSupportStaffAsync(int staffId, CreateSupportStaffDto staffDto);
        Task<bool> DeactivateSupportStaffAsync(int staffId);

        // Feedback management
        Task<PaginatedResponseDto<FeedbackDto>> GetFeedbackAsync(FeedbackFilterDto filter);
        Task<bool> UpdateFeedbackStatusAsync(int feedbackId, string status);

        // Status request management
        Task<IEnumerable<MerchantComplaint.Application.DTOs.StatusRequestDto>> GetStatusRequestsAsync();
        Task<MerchantComplaint.Application.DTOs.StatusRequestDto?> GetStatusRequestByIdAsync(int id);
        Task<bool> ProcessStatusRequestAsync(int id, int adminUserId, string decision, string adminNotes);
    }
}