using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using testingCode.Models;

namespace testingCode.Controllers
{
    public class WishlistController :BaseController
    {
        private readonly ApplicationDbContext _db;

        public WishlistController(ApplicationDbContext db):base(db)
        {
            _db = db;
        }

        // ─────────────────────────────────────────────
        // GET /Wishlist/Index
        // ─────────────────────────────────────────────
        public async Task<IActionResult> Index()
        {
            int? customerId = HttpContext.Session.GetInt32("CustomerId");
            if (customerId == null)
                return RedirectToAction("Login", "Home");

            var wishlistItems = await _db.tbl_wishlist
                .Include(w => w.product)
                    .ThenInclude(p => p.category)
                .Where(w => w.cust_id == customerId.Value)
                .OrderByDescending(w => w.added_date)
                .ToListAsync();

            return View(wishlistItems);
        }

        // ─────────────────────────────────────────────
        // POST /Wishlist/Add
        // Adds to wishlist. If already there — does NOTHING,
        // just returns alreadyAdded = true so the UI shows a message.
        // ─────────────────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> Add(int product_id)
        {
            int? customerId = HttpContext.Session.GetInt32("CustomerId");

            if (customerId == null)
                return Json(new
                {
                    success = false,
                    alreadyAdded = false,
                    requireLogin = true,
                    message = "Please sign in to save to your wishlist."
                });

            // Already in wishlist? Do nothing, just inform.
            bool alreadyExists = await _db.tbl_wishlist
                .AnyAsync(w => w.cust_id == customerId.Value && w.product_id == product_id);

            if (alreadyExists)
            {
                int currentCount = await _db.tbl_wishlist
                    .CountAsync(w => w.cust_id == customerId.Value);

                return Json(new
                {
                    success = false,
                    alreadyAdded = true,
                    message = "Already saved to your wishlist!",
                    wishlistCount = currentCount
                });
            }

            // Add to wishlist
            _db.tbl_wishlist.Add(new Wishlist
            {
                cust_id = customerId.Value,
                product_id = product_id,
                added_date = DateTime.Now
            });
            await _db.SaveChangesAsync();

            int wishlistCount = await _db.tbl_wishlist
                .CountAsync(w => w.cust_id == customerId.Value);

            return Json(new
            {
                success = true,
                alreadyAdded = false,
                message = "Saved to wishlist!",
                wishlistCount = wishlistCount
            });
        }

        // ─────────────────────────────────────────────
        // POST /Wishlist/Remove  (used on wishlist page)
        // ─────────────────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> Remove(int wishlist_id)
        {
            int? customerId = HttpContext.Session.GetInt32("CustomerId");
            if (customerId == null)
                return Json(new { success = false });

            var item = await _db.tbl_wishlist
                .FirstOrDefaultAsync(w => w.wishlist_id == wishlist_id
                                       && w.cust_id == customerId.Value);

            if (item == null)
                return Json(new { success = false });

            _db.tbl_wishlist.Remove(item);
            await _db.SaveChangesAsync();

            int remaining = await _db.tbl_wishlist
                .CountAsync(w => w.cust_id == customerId.Value);

            return Json(new { success = true, remaining = remaining });
        }

        // ─────────────────────────────────────────────
        // POST /Wishlist/MoveToCart
        // Adds product to cart + removes from wishlist
        // ─────────────────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> MoveToCart(int wishlist_id)
        {
            int? customerId = HttpContext.Session.GetInt32("CustomerId");
            if (customerId == null)
                return Json(new { success = false });

            var item = await _db.tbl_wishlist
                .FirstOrDefaultAsync(w => w.wishlist_id == wishlist_id
                                       && w.cust_id == customerId.Value);

            if (item == null)
                return Json(new { success = false });

            // Add to cart (or increase qty if already there)
            var existingCart = await _db.tbl_cart
                .FirstOrDefaultAsync(c => c.cust_id == customerId.Value
                                       && c.prod_id == item.product_id
                                       && c.cart_status == 0);
            if (existingCart != null)
                existingCart.product_quantity += 1;
            else
                _db.tbl_cart.Add(new Cart
                {
                    cust_id = customerId.Value,
                    prod_id = item.product_id,
                    product_quantity = 1,
                    cart_status = 0
                });

            _db.tbl_wishlist.Remove(item);
            await _db.SaveChangesAsync();

            int cartCount = await _db.tbl_cart
                .Where(c => c.cust_id == customerId.Value && c.cart_status == 0)
                .SumAsync(c => c.product_quantity);

            int wishlistCount = await _db.tbl_wishlist
                .CountAsync(w => w.cust_id == customerId.Value);

            return Json(new
            {
                success = true,
                cartCount = cartCount,
                wishlistCount = wishlistCount
            });
        }

        // ─────────────────────────────────────────────
        // POST /Wishlist/MoveAllToCart
        // ─────────────────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> MoveAllToCart()
        {
            int? customerId = HttpContext.Session.GetInt32("CustomerId");
            if (customerId == null)
                return Json(new { success = false });

            var items = await _db.tbl_wishlist
                .Where(w => w.cust_id == customerId.Value)
                .ToListAsync();

            foreach (var item in items)
            {
                var existing = await _db.tbl_cart
                    .FirstOrDefaultAsync(c => c.cust_id == customerId.Value
                                           && c.prod_id == item.product_id
                                           && c.cart_status == 0);
                if (existing != null)
                    existing.product_quantity += 1;
                else
                    _db.tbl_cart.Add(new Cart
                    {
                        cust_id = customerId.Value,
                        prod_id = item.product_id,
                        product_quantity = 1,
                        cart_status = 0
                    });

                _db.tbl_wishlist.Remove(item);
            }

            await _db.SaveChangesAsync();

            int cartCount = await _db.tbl_cart
                .Where(c => c.cust_id == customerId.Value && c.cart_status == 0)
                .SumAsync(c => c.product_quantity);

            return Json(new { success = true, cartCount = cartCount });
        }

        // ─────────────────────────────────────────────
        // GET /Wishlist/GetCount  (for navbar badge)
        // ─────────────────────────────────────────────
        public async Task<IActionResult> GetCount()
        {
            int? customerId = HttpContext.Session.GetInt32("CustomerId");
            if (customerId == null)
                return Json(new { count = 0 });

            int count = await _db.tbl_wishlist
                .CountAsync(w => w.cust_id == customerId.Value);

            return Json(new { count });
        }

        // ─────────────────────────────────────────────
        // GET /Wishlist/GetWishlistIds
        // Used to pre-fill hearts on product grid & Quick View
        // ─────────────────────────────────────────────
        public async Task<IActionResult> GetWishlistIds()
        {
            int? customerId = HttpContext.Session.GetInt32("CustomerId");
            if (customerId == null)
                return Json(new { ids = new List<int>() });

            var ids = await _db.tbl_wishlist
                .Where(w => w.cust_id == customerId.Value)
                .Select(w => w.product_id)
                .ToListAsync();

            return Json(new { ids });
        }
    }
}