using System;

namespace MerchantComplaint.Application.DTOs
{
    public class DashboardMetricsDto
    {
        public int TotalTickets { get; set; }
        public int OpenTickets { get; set; }
        public int ResolvedTickets { get; set; }
        public int SlaBreaches { get; set; }
        public int TotalMerchants { get; set; }
        public int InProgressTickets { get; set; }
        public int ClosedTickets { get; set; }
        public int UrgentTickets { get; set; }
        public int NormalTickets { get; set; }
        public int LowTickets { get; set; }
    }
}