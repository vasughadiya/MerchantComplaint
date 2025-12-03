using System;

namespace MerchantComplaint.Application.DTOs
{
    public class CategoryDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
        public int TotalTickets { get; set; }
        public int OpenTickets { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}