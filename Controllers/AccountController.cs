// ═══════════════════════════════════════════════════════════
// Add these actions to your CustomerController.cs
// or create a new AccountController.cs
// ═══════════════════════════════════════════════════════════

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Client;
using testingCode.Models;
using testingCode.ViewModels;

namespace testingCode.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _env;

        public AccountController(ApplicationDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        // ─────────────────────────────────────────────
        // GET /Account/Index
        // Main account page — loads all sections
        // ─────────────────────────────────────────────
        public async Task<IActionResult> Index()
        {
            int? customerId = HttpContext.Session.GetInt32("CustomerId");
            if (customerId == null)
                return RedirectToAction("Login", "Home");

            var customer = await _db.tbl_customer
                .FirstOrDefaultAsync(c => c.cust_id == customerId.Value);

            if (customer == null)
                return RedirectToAction("Login", "Home");

            // Orders with items
            var orders = await _db.tbl_order
                .Include(o => o.orderItems)
                    .ThenInclude(oi => oi.product)
                .Where(o => o.cust_id == customerId.Value)
                .OrderByDescending(o => o.order_date)
                .ToListAsync();

            // Wishlist items
            var wishlist = await _db.tbl_wishlist
                .Include(w => w.product)
                    .ThenInclude(p => p.category)
                .Where(w => w.cust_id == customerId.Value)
                .OrderByDescending(w => w.added_date)
                .Take(6) // show latest 6 on account page
                .ToListAsync();

            var vm = new AccountVM
            {
                Customer = customer,
                Orders = orders,
                WishlistItems = wishlist,
                TotalOrders = orders.Count,
                TotalWishlist = await _db.tbl_wishlist.CountAsync(w => w.cust_id == customerId.Value),
                TotalSpent = orders
                    .Where(o => o.payment_status == "Paid")
                    .Sum(o => o.total_amount)
            };

            return View(vm);
        }

        // ─────────────────────────────────────────────
        // POST /Account/UpdateProfile
        // Updates customer name, email, phone, address, etc.
        // ─────────────────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> UpdateProfile(
    string cust_name, string cust_email, string cust_phone,
    string cust_gender, int? cust_age,
    string cust_country, string cust_city, string cust_address)
        {
            int? customerId = HttpContext.Session.GetInt32("CustomerId");
            if (customerId == null)
                return RedirectToAction("Login", "Home");

            var customer = await _db.tbl_customer
                .FirstOrDefaultAsync(c => c.cust_id == customerId.Value);

            if (customer == null)
                return RedirectToAction("Login", "Home");

            // Validate required fields
            if (string.IsNullOrWhiteSpace(cust_name) ||
                string.IsNullOrWhiteSpace(cust_email))
            {
                TempData["ErrorMessage"] = "Name and email are required.";
                return RedirectToAction("Index");
            }

            // Check if email is taken by another customer
            bool emailTaken = await _db.tbl_customer
                .AnyAsync(c => c.cust_email == cust_email && c.cust_id != customerId.Value);

            if (emailTaken)
            {
                TempData["ErrorMessage"] = "This email is already used by another account.";
                return RedirectToAction("Index");
            }

            // Update fields
            customer.cust_name = cust_name.Trim();
            customer.cust_email = cust_email.Trim();
            customer.cust_phone = cust_phone?.Trim() ?? "";
            customer.cust_gender = cust_gender?.Trim() ?? "";
            customer.cust_age = cust_age ?? 0;
            customer.cust_country = cust_country?.Trim() ?? "";
            customer.cust_city = cust_city?.Trim() ?? "";
            customer.cust_address = cust_address?.Trim() ?? "";

            await _db.SaveChangesAsync();

            // Update session name
            HttpContext.Session.SetString("CustomerName", customer.cust_name);

            TempData["SuccessMessage"] = "Profile updated successfully!";
            return RedirectToAction("Index");
        }

        // ─────────────────────────────────────────────
        // POST /Account/ChangePassword
        // Validates old password then saves new one
        // ─────────────────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> ChangePassword(
            string current_password,
            string new_password,
            string confirm_password)
        {
            int? customerId = HttpContext.Session.GetInt32("CustomerId");
            if (customerId == null)
                return RedirectToAction("Login", "Home");

            var customer = await _db.tbl_customer
                .FirstOrDefaultAsync(c => c.cust_id == customerId.Value);

            if (customer == null)
                return RedirectToAction("Login", "Home");

            // Check current password
            if (customer.cust_password != current_password)
            {
                TempData["ErrorMessage"] = "Current password is incorrect.";
                TempData["ActiveTab"] = "password";
                return RedirectToAction("Index");
            }

            // Check new password match
            if (new_password != confirm_password)
            {
                TempData["ErrorMessage"] = "New passwords do not match.";
                TempData["ActiveTab"] = "password";
                return RedirectToAction("Index");
            }

            // Validate strength
            if (new_password.Length < 6)
            {
                TempData["ErrorMessage"] = "Password must be at least 6 characters.";
                TempData["ActiveTab"] = "password";
                return RedirectToAction("Index");
            }

            customer.cust_password = new_password;
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = "Password changed successfully!";
            TempData["ActiveTab"] = "password";
            return RedirectToAction("Index");
        }

        // ─────────────────────────────────────────────
        // POST /Account/ChangePhoto
        // Saves new profile photo
        // ─────────────────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> ChangePhoto(IFormFile customer_image)
        {
            int? customerId = HttpContext.Session.GetInt32("CustomerId");
            if (customerId == null)
                return RedirectToAction("Login", "Home");

            if (customer_image == null || customer_image.Length == 0)
            {
                TempData["ErrorMessage"] = "Please select an image.";
                return RedirectToAction("Index");
            }

            // Validate file type
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
            var ext = Path.GetExtension(customer_image.FileName).ToLower();
            if (!allowed.Contains(ext))
            {
                TempData["ErrorMessage"] = "Only JPG, PNG, WebP, or GIF images are allowed.";
                return RedirectToAction("Index");
            }

            // Validate file size (max 5MB)
            if (customer_image.Length > 5 * 1024 * 1024)
            {
                TempData["ErrorMessage"] = "Image must be under 5MB.";
                return RedirectToAction("Index");
            }

            var customer = await _db.tbl_customer
                .FirstOrDefaultAsync(c => c.cust_id == customerId.Value);

            if (customer == null)
                return RedirectToAction("Login", "Home");

            // Save file
            var fileName = Guid.NewGuid().ToString() + ext;
            var imagePath = Path.Combine(_env.WebRootPath, "customer_image", fileName);
            using (var stream = new FileStream(imagePath, FileMode.Create))
            {
                await customer_image.CopyToAsync(stream);
            }

            customer.customer_image = fileName;
            await _db.SaveChangesAsync();

            // Update session
            HttpContext.Session.SetString("CustomerImage", fileName);

            TempData["SuccessMessage"] = "Profile photo updated!";
            return RedirectToAction("Index");
        }
    }
}