using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using testingCode.Models;

namespace testingCode.Controllers
{
    public class CartController : BaseController
    {
        private readonly ApplicationDbContext _db;

        public CartController(ApplicationDbContext db):base(db)
        {
            _db = db;
        }

        // =====================================================
        // SHOW CART PAGE
        // URL: /Cart/Index
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            int? customerId = HttpContext.Session.GetInt32("CustomerId");

            if (customerId == null)
            {
                TempData["ErrorMessage"] = "Please sign in to view your cart.";
                return RedirectToAction("Login", "Home");
            }

            var cart = await _db.tbl_cart
                .Include(c => c.products)
                    .ThenInclude(p => p.category)
                .Where(c => c.cust_id == customerId && c.cart_status == 0)
                .ToListAsync();

            return View(cart);
        }

        // =====================================================
        // ADD TO CART
        // URL: /Cart/AddToCart
        // Returns JSON so the page does NOT reload
        // =====================================================
        [HttpPost]
        public async Task<IActionResult> AddToCart(int prod_id, int quantity = 1)
        {
            int? customerId = HttpContext.Session.GetInt32("CustomerId");

            // Not logged in — return JSON so JS can show a message
            if (customerId == null)
                return Json(new { success = false, message = "Please sign in to add items to your cart." });

            var product = await _db.tbl_product
                .FirstOrDefaultAsync(p => p.product_id == prod_id);

            if (product == null)
                return Json(new { success = false, message = "Product not found." });

            var cartItem = await _db.tbl_cart.FirstOrDefaultAsync(c =>
                c.prod_id == prod_id &&
                c.cust_id == customerId &&
                c.cart_status == 0);

            if (cartItem != null)
            {
                // Already in cart — increase quantity
                cartItem.product_quantity += quantity;
                _db.tbl_cart.Update(cartItem);
            }
            else
            {
                // New cart item
                _db.tbl_cart.Add(new Cart
                {
                    prod_id = prod_id,
                    cust_id = customerId.Value,
                    product_quantity = quantity,
                    cart_status = 0
                });
            }

            await _db.SaveChangesAsync();

            // Count total items in cart for the navbar badge
            int totalQuantity = await _db.tbl_cart
     .Where(c => c.cust_id == customerId && c.cart_status == 0)
     .SumAsync(c => c.product_quantity);

            return Json(new
            {
                success = true,
                message = product.product_name + " added to cart!",
                cartCount = totalQuantity
            });
        }

        // =====================================================
        // UPDATE QUANTITY — called by JavaScript (returns JSON)
        // URL: /Cart/UpdateQuantityAjax
        // JS sends:  cart_id, action ("increase" or "decrease")
        // Returns:   JSON with new quantity and updated totals
        // NOTE: quantity will never go below 1 — use Remove to delete
        // =====================================================
        [HttpPost]
        public async Task<IActionResult> UpdateQuantityAjax(int cart_id, string action)
        {
            int? customerId = HttpContext.Session.GetInt32("CustomerId");
            if (customerId == null)
                return Json(new { success = false, message = "Not logged in." });

            // Load the cart item and its product (we need price to recalculate)
            var cartItem = await _db.tbl_cart
                .Include(c => c.products)
                .FirstOrDefaultAsync(c => c.cart_id == cart_id && c.cust_id == customerId);

            if (cartItem == null)
                return Json(new { success = false, message = "Item not found." });

            // Increase or decrease — but never go below 1
            if (action == "increase")
            {
                cartItem.product_quantity += 1;
            }
            else if (action == "decrease")
            {
                // Stop at 1 — do not remove (customer must click Remove button)
                if (cartItem.product_quantity > 1)
                    cartItem.product_quantity -= 1;
                // If already 1, do nothing
            }

            _db.tbl_cart.Update(cartItem);
            await _db.SaveChangesAsync();

            // Work out the effective price for this item:
            // Use discounted price if available and greater than 0, else use normal price
            decimal effectivePrice = (Convert.ToDecimal(cartItem.products.product_dis_price) > 0)
                ? Convert.ToDecimal(cartItem.products.product_dis_price)
                : Convert.ToDecimal(cartItem.products.product_price);

            // Line total = price × new quantity
            decimal lineTotal = effectivePrice * cartItem.product_quantity;

            // Recalculate whole cart subtotal for this customer
            var allItems = await _db.tbl_cart
                .Include(c => c.products)
                .Where(c => c.cust_id == customerId && c.cart_status == 0)
                .ToListAsync();

            decimal subtotal = 0;
            foreach (var i in allItems)
            {
                decimal p = (Convert.ToDecimal(i.products.product_dis_price) > 0)
                    ? Convert.ToDecimal(i.products.product_dis_price)
                    : Convert.ToDecimal(i.products.product_price);
                subtotal += p * i.product_quantity;
            }

            decimal shipping = (subtotal >= 5000) ? 0 : (subtotal > 0 ? 150 : 0);
            decimal grandTotal = subtotal + shipping;
            int totalQuantity = await _db.tbl_cart
       .Where(c => c.cust_id == customerId && c.cart_status == 0)
       .SumAsync(c => c.product_quantity);

            // Return everything the JS needs to update the page without reloading
            return Json(new
            {
                success = true,
                newQty = cartItem.product_quantity,
                lineTotal = lineTotal.ToString("N0"),
                subtotal = subtotal.ToString("N0"),
                shipping = shipping == 0 ? "FREE" : "Rs " + shipping.ToString("N0"),
                grandTotal = grandTotal.ToString("N0"),
                isFreeShip = shipping == 0,
                totalQty = totalQuantity  // sum of all quantities e.g. 11+3+2 = 16
            });
        }

        // =====================================================
        // REMOVE SINGLE ITEM — called by JavaScript (returns JSON)
        // URL: /Cart/RemoveAjax
        // =====================================================
        [HttpPost]
        public async Task<IActionResult> RemoveAjax(int cart_id)
        {
            int? customerId = HttpContext.Session.GetInt32("CustomerId");
            if (customerId == null)
                return Json(new { success = false, message = "Not logged in." });

            var cartItem = await _db.tbl_cart
                .Include(c => c.products)
                .FirstOrDefaultAsync(c => c.cart_id == cart_id && c.cust_id == customerId);

            if (cartItem == null)
                return Json(new { success = false, message = "Item not found." });

            _db.tbl_cart.Remove(cartItem);
            await _db.SaveChangesAsync();

            // Recalculate totals after removal
            var allItems = await _db.tbl_cart
                .Include(c => c.products)
                .Where(c => c.cust_id == customerId && c.cart_status == 0)
                .ToListAsync();

            decimal subtotal = 0;
            foreach (var i in allItems)
            {
                decimal p = (Convert.ToDecimal(i.products.product_dis_price)> 0)
                    ? Convert.ToDecimal(i.products.product_dis_price)
                    : Convert.ToDecimal(i.products.product_price);
                subtotal += p * i.product_quantity;
            }

            decimal shipping = (subtotal >= 5000) ? 0 : (subtotal > 0 ? 150 : 0);
            decimal grandTotal = subtotal + shipping;

            int totalQty = allItems.Sum(i => i.product_quantity);

            return Json(new
            {
                success = true,
                remainingCount = allItems.Count,
                totalQty = totalQty,
                subtotal = subtotal.ToString("N0"),
                shipping = shipping == 0 ? "FREE" : "Rs " + shipping.ToString("N0"),
                grandTotal = grandTotal.ToString("N0"),
                isFreeShip = shipping == 0
            });
        }

        // =====================================================
        // CLEAR CART (full page post — reloads intentionally)
        // =====================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ClearCart()
        {
            int? customerId = HttpContext.Session.GetInt32("CustomerId");
            if (customerId == null)
                return RedirectToAction("Login", "Home");

            var items = await _db.tbl_cart
                .Where(c => c.cust_id == customerId && c.cart_status == 0)
                .ToListAsync();

            if (items.Any())
            {
                _db.tbl_cart.RemoveRange(items);
                await _db.SaveChangesAsync();
            }

            TempData["SuccessMessage"] = "Cart cleared successfully.";
            return RedirectToAction("Index");
        }
        // =====================================================
        // GET  /Cart/GetCartCount
        // Called by layout on every page load to show
        // the real cart item count in the navbar badge
        // Returns SUM of all quantities e.g. 3 phones + 2 laptops = 5
         //=====================================================
        [HttpGet]
        public async Task<IActionResult> GetCartCount()
        {
            int? customerId = HttpContext.Session.GetInt32("CustomerId");

            // Not logged in — return 0
            if (customerId == null)
                return Json(new { count = 0 });

            // SUM of product_quantity across all cart rows
            // e.g. iPhone x3, Laptop x2 → count = 5 (not 2)
            int count = await _db.tbl_cart
                .Where(c => c.cust_id == customerId && c.cart_status == 0)
                .SumAsync(c => c.product_quantity);

            return Json(new { count });
        }
        // POST /Cart/BuyNow
        [HttpPost]
        public async Task<IActionResult> BuyNow(int prod_id, int quantity = 1)
        {
            var customerId = HttpContext.Session.GetInt32("CustomerId");
            if (customerId == null)
                return Json(new { success = false, message = "Please log in first." });

            var product = await _db.tbl_product.FindAsync(prod_id);
            if (product == null)
                return Json(new { success = false, message = "Product not found." });

            // Save BuyNow item in session — checkout will read this
            HttpContext.Session.SetInt32("BuyNowProductId", prod_id);
            HttpContext.Session.SetInt32("BuyNowQuantity", quantity);

            return Json(new { success = true });
        }
    }
}