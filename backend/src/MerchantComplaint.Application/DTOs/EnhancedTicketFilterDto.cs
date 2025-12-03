using System;

namespace MerchantComplaint.Application.DTOs
{
    public class EnhancedTicketFilterDto
    {
        public string? Status { get; set; }
        public string? Priority { get; set; }
        public string? SearchTerm { get; set; }
        public int? CategoryId { get; set; }
        public int? AssignedToUserId { get; set; }
        public int? MerchantId { get; set; } // Add merchant filtering support
        public DateTime? CreatedFromDate { get; set; }
        public DateTime? CreatedToDate { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? SortBy { get; set; } = "CreatedAt";
        public string? SortDirection { get; set; } = "DESC";
    }
}