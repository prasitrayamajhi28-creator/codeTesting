// ViewModels/AdminDashboardVM.cs
// Make sure your existing VM has the RecentOrders property

using testingCode.Models;

namespace testingCode.ViewModels
{
    public class AdminDashboardVM
    {
        public int TotalCustomers { get; set; }
        public int TotalProducts { get; set; }
        public int TotalOrders { get; set; }
        public decimal TotalRevenue { get; set; }

        // ← Add this if it's missing
        public List<Order> RecentOrders { get; set; } = new List<Order>();
    }
}
