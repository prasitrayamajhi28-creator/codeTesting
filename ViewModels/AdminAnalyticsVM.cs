// ViewModels/AdminAnalyticsVM.cs

using testingCode.Models;

namespace testingCode.ViewModels
{
    public class AdminAnalyticsVM
    {
        // ── Summary cards ──
        public decimal TotalRevenue { get; set; }
        public int TotalOrders { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalProducts { get; set; }

        // ── Revenue + Orders by day (last 30 days) ──
        // Key = "dd MMM"  Value = amount / count
        public Dictionary<string, decimal> RevenueByDay { get; set; } = new();
        public Dictionary<string, int> OrdersByDay { get; set; } = new();

        // ── Revenue + Orders by month (last 12 months) ──
        // Key = "MMM yyyy"
        public Dictionary<string, decimal> RevenueByMonth { get; set; } = new();
        public Dictionary<string, int> OrdersByMonth { get; set; } = new();

        // ── Top 5 selling products ──
        public List<TopProductItem> TopProducts { get; set; } = new();

        // ── Customer registrations by day (last 30 days) ──
        public Dictionary<string, int> CustomersByDay { get; set; } = new();

        // ── Payment method split ──
        public int PaidOrders { get; set; }
        public int PendingOrders { get; set; }
        public int FailedOrders { get; set; }

        // ── Delivery status split ──
        public int ProcessingOrders { get; set; }
        public int ShippedOrders { get; set; }
        public int DeliveredOrders { get; set; }
        public int CancelledOrders { get; set; }
    }

    public class TopProductItem
    {
        public string ProductName { get; set; } = "";
        public string ProductImage { get; set; } = "";
        public int TotalQtySold { get; set; }
        public decimal TotalRevenue { get; set; }
    }
}
