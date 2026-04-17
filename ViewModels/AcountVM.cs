using testingCode.Models;

namespace testingCode.ViewModels
{
    public class AccountVM
    {
        public Customer Customer { get; set; }
        public List<Order> Orders { get; set; } = new();
        public List<Wishlist> WishlistItems { get; set; } = new();
        public int TotalOrders { get; set; }
        public int TotalWishlist { get; set; }
        public decimal TotalSpent { get; set; }
    }
}