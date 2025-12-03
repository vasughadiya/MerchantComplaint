namespace MerchantComplaint.Application.DTOs
{
    public class MerchantFilterDto
    {
        public string? SearchTerm { get; set; }
        public string? BusinessType { get; set; }
        public bool? IsActive { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? SortBy { get; set; } = "MerchantName";
        public string? SortDirection { get; set; } = "ASC";
    }
}