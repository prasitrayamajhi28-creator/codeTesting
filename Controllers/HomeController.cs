using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using testingCode.Models;

namespace testingCode.Controllers
{
    public class HomeController : BaseController
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        public HomeController(ApplicationDbContext context, IWebHostEnvironment env) : base(context)
        {
            _context = context;
            _env = env;
        }
        public IActionResult Index()
        {
            List<Category> category = _context.tbl_Category.ToList();
            ViewData["category"] = category;
            List<Product> products = _context.tbl_product.Include(a => a.category).ToList();
            ViewData["products"] = products;
            var reviewData = _context.tbl_review
             .GroupBy(r => r.product_id)
           .ToDictionary(
             g => g.Key,
            g => (Avg: g.Average(r => (double)r.rating), Count: g.Count())
            );

            ViewBag.Reviews = reviewData;

            return View(products);
        }



        [HttpGet]
        public IActionResult Login()
        {
            if (HttpContext.Session.GetInt32("CustomerId") != null)
                return RedirectToAction("Index", "Home");

            return View();
        }


        //   POST  /Customer/Login

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string cust_email, string cust_password)
        {
            // Server-side empty checks
            if (string.IsNullOrWhiteSpace(cust_email) || string.IsNullOrWhiteSpace(cust_password))
            {
                TempData["ErrorMessage"] = "Email and password are required.";
                return View();
            }

            var customer = await _context.tbl_customer
                .FirstOrDefaultAsync(c => c.cust_email == cust_email.Trim().ToLower());

            if (customer == null)
            {
                TempData["ErrorMessage"] = "No account found with this email address.";
                return View();
            }

            if (customer.cust_password != cust_password)
            {
                TempData["ErrorMessage"] = "Incorrect password. Please try again.";
                return View();
            }

            HttpContext.Session.SetInt32("CustomerId", customer.cust_id);
            HttpContext.Session.SetString("CustomerName", customer.cust_name ?? "");
            HttpContext.Session.SetString("CustomerEmail", customer.cust_email ?? "");
            HttpContext.Session.SetString("CustomerImage", customer.customer_image ?? "");

            TempData["SuccessMessage"] = $"Welcome back, {customer.cust_name}!";
            return RedirectToAction("Index", "Home");
        }


        //   GET  /Customer/Register

        [HttpGet]
        public IActionResult Register()
        {
            if (HttpContext.Session.GetInt32("CustomerId") != null)
                return RedirectToAction("Index", "Home");

            return View();
        }


        //   POST  /Customer/Register

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            string? cust_name,
            string? cust_email,
            string? cust_phone,
            string? cust_country,
            string? cust_address,
            string? cust_city,
            int? cust_age,
            string? cust_gender,
            string? cust_password,
            string? cust_confirm_password,
            IFormFile? customer_image)
        {
            // ── 1. Server-side: check every required field manually ──
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(cust_name))
                errors.Add("Full name is required.");

            if (!cust_age.HasValue || cust_age < 10 || cust_age > 100)
                errors.Add("A valid age (10–100) is required.");

            if (string.IsNullOrWhiteSpace(cust_gender))
                errors.Add("Gender is required.");

            if (string.IsNullOrWhiteSpace(cust_phone))
                errors.Add("Phone number is required.");

            if (string.IsNullOrWhiteSpace(cust_email))
                errors.Add("Email address is required.");

            if (string.IsNullOrWhiteSpace(cust_password))
                errors.Add("Password is required.");

            if (string.IsNullOrWhiteSpace(cust_country))
                errors.Add("Country is required.");

            if (string.IsNullOrWhiteSpace(cust_city))
                errors.Add("City is required.");

            if (string.IsNullOrWhiteSpace(cust_address))
                errors.Add("Address is required.");

            // ── 2. Password confirmation check ──
            if (!string.IsNullOrWhiteSpace(cust_password) &&
                !string.IsNullOrWhiteSpace(cust_confirm_password) &&
                cust_password != cust_confirm_password)
            {
                errors.Add("Passwords do not match.");
            }

            // ── 3. Password strength check ──
            if (!string.IsNullOrWhiteSpace(cust_password))
            {
                bool hasUpper = cust_password.Any(char.IsUpper);
                bool hasDigit = cust_password.Any(char.IsDigit);
                bool hasSpecial = cust_password.Any(c => "!@#$%^&*()_+-=[]{}|;':\",./<>?".Contains(c));
                bool hasLength = cust_password.Length >= 6;

                if (!hasLength) errors.Add("Password must be at least 6 characters.");
                if (!hasUpper) errors.Add("Password must contain at least one uppercase letter.");
                if (!hasDigit) errors.Add("Password must contain at least one number.");
                if (!hasSpecial) errors.Add("Password must contain at least one special character.");
            }

            // ── 4. If any validation failed, return with combined message ──
            if (errors.Count > 0)
            {
                TempData["ErrorMessage"] = string.Join(" | ", errors);
                return View();
            }

            // ── 5. Duplicate email check ──
            bool emailExists = await _context.tbl_customer
                .AnyAsync(c => c.cust_email == cust_email!.Trim().ToLower());

            if (emailExists)
            {
                TempData["ErrorMessage"] = "An account with this email already exists. Please sign in.";
                return View();
            }

            // ── 6. Build the Customer object safely ──
            var newCustomer = new Customer
            {
                cust_name = cust_name!.Trim(),
                cust_email = cust_email!.Trim().ToLower(),
                cust_phone = cust_phone!.Trim(),
                cust_country = cust_country!.Trim(),
                cust_city = cust_city!.Trim(),
                cust_address = cust_address!.Trim(),
                cust_age = cust_age!.Value,
                cust_gender = cust_gender!.Trim(),
                cust_password = cust_password!,
                customer_image = null
            };

            // ── 7. Handle profile image upload ──
            if (customer_image != null && customer_image.Length > 0)
            {
                var allowedExt = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                var ext = Path.GetExtension(customer_image.FileName).ToLower();

                if (!allowedExt.Contains(ext))
                {
                    TempData["ErrorMessage"] = "Only JPG, PNG, and WEBP images are allowed.";
                    return View();
                }

                if (customer_image.Length > 5 * 1024 * 1024)
                {
                    TempData["ErrorMessage"] = "Profile image must be smaller than 5 MB.";
                    return View();
                }

                string uploadFolder = Path.Combine(_env.WebRootPath, "customer_image");
                if (!Directory.Exists(uploadFolder))
                    Directory.CreateDirectory(uploadFolder);

                string uniqueFileName = Guid.NewGuid().ToString() + ext;
                string filePath = Path.Combine(uploadFolder, uniqueFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await customer_image.CopyToAsync(stream);
                }

                newCustomer.customer_image = uniqueFileName;
            }

            // ── 8. Save to database ──
            try
            {
                _context.tbl_customer.Add(newCustomer);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Something went wrong while saving your account. Please try again.";
                // Log ex.Message to your logger if needed
                return View();
            }

            // ── 9. Auto-login ──
            HttpContext.Session.SetInt32("CustomerId", newCustomer.cust_id);
            HttpContext.Session.SetString("CustomerName", newCustomer.cust_name);
            HttpContext.Session.SetString("CustomerEmail", newCustomer.cust_email);
            HttpContext.Session.SetString("CustomerImage", newCustomer.customer_image ?? "");

            TempData["SuccessMessage"] = $"Welcome to My-Shop, {newCustomer.cust_name}! Your account has been created.";
            return RedirectToAction("Index", "Home");
        }

        // ══════════════════════════════════════════
        //   GET  /Customer/Logout
        // ══════════════════════════════════════════
        [HttpGet]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            TempData["SuccessMessage"] = "You have been signed out successfully.";
            return RedirectToAction("Login");
        }
        public IActionResult QuickView(int id)
        {
            ViewBag.customerSession = HttpContext.Session.GetInt32("CustomerId");
            // Load the product
            var product = _context.tbl_product
                .Include(p => p.category)
                .FirstOrDefault(p => p.product_id == id);

            if (product == null) return NotFound();

            // Load reviews for this product
            var reviews = _context.tbl_review
                .Include(r => r.customer)
                .Where(r => r.product_id == id)
                .OrderByDescending(r => r.review_date)
                .ToList();

            double avgRating = reviews.Any() ? reviews.Average(r => r.rating) : 0;

            // ── Cosine Similarity for Similar Products ──
            // Feature vector per product: [price, dis_price, category_id]
            // Normalised then dot-product / (|A| * |B|)

            var allProducts = _context.tbl_product
                .Include(p => p.category)
                .Where(p => p.product_id != id)
                .ToList();

            // Build feature vector: [product_price, product_dis_price, cat_id]
            double[] targetVec = BuildVector(product);

            var scored = allProducts
                .Select(p => new
                {
                    Product = p,
                    Score = CosineSimilarity(targetVec, BuildVector(p))
                })
                .OrderByDescending(x => x.Score)
                .Take(6)
                .Select(x => x.Product)
                .ToList();

            var vm = new testingCode.ViewModels.ProductDetailVM
            {
                Product = product,
                Reviews = reviews,
                AverageRating = avgRating,
                Similar = scored
            };

            return View(vm);
        }

        // ── DTO for review submission ──
        public class ReviewSubmitDto
        {
            public int product_id { get; set; }
            public int rating { get; set; }
            public string review_text { get; set; } = "";
        }

        // ── POST /Home/SubmitReview ──
        [HttpPost]
        public IActionResult SubmitReview([FromBody] ReviewSubmitDto dto)
        {
            // Safety check
            if (dto == null || dto.product_id == 0)
                return Json(new { success = false, message = "Invalid product." });

            var custId = HttpContext.Session.GetInt32("CustomerId");
            if (custId == null)
                return Json(new { success = false, message = "Please log in to leave a review." });

            if (dto.rating < 1 || dto.rating > 5)
                return Json(new { success = false, message = "Rating must be between 1 and 5." });

            // Verify product actually exists
            var productExists = _context.tbl_product.Any(p => p.product_id == dto.product_id);
            if (!productExists)
                return Json(new { success = false, message = "Product not found." });

            // One review per customer per product — update if exists
            var existing = _context.tbl_review
                .FirstOrDefault(r => r.product_id == dto.product_id && r.cust_id == custId.Value);

            if (existing != null)
            {
                existing.rating = dto.rating;
                existing.review_text = dto.review_text ?? "";
                existing.review_date = DateTime.Now;
                _context.tbl_review.Update(existing);
            }
            else
            {
                var review = new testingCode.Models.Review
                {
                    product_id = dto.product_id,
                    cust_id = custId.Value,
                    rating = dto.rating,
                    review_text = dto.review_text ?? "",
                    review_date = DateTime.Now
                };
                _context.tbl_review.Add(review);
            }

            _context.SaveChanges();

            // Recalculate average
            var allReviews = _context.tbl_review
                .Where(r => r.product_id == dto.product_id).ToList();
            double newAvg = allReviews.Average(r => r.rating);
            int count = allReviews.Count;

            return Json(new { success = true, newAvg = Math.Round(newAvg, 1), count });
        }

        // ════════════════════════════════════════
        // COSINE SIMILARITY HELPERS
        // (add these as private methods in HomeController)
        // ════════════════════════════════════════

        // Builds a feature vector for a product
        // Features: [normalised price, normalised dis_price, category_id]
        private double[] BuildVector(testingCode.Models.Product p)
        {
            var vector = new double[50];

            // Product name words
            var nameWords = (p.product_name ?? "")
                .ToLower()
                .Split(new[] { ' ', '-', '_' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var word in nameWords)
            {
                int idx = Math.Abs(word.GetHashCode()) % 50;
                vector[idx] += 1.0;
            }

            // Category name words (weighted stronger)
            var catWords = (p.category?.cat_name ?? "")
                .ToLower()
                .Split(new[] { ' ', '-', '_' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var word in catWords)
            {
                int idx = Math.Abs(word.GetHashCode()) % 50;
                vector[idx] += 2.0;  // category counts double
            }

            return vector;
        }

        // Computes cosine similarity between two vectors
        private double CosineSimilarity(double[] a, double[] b)
        {
            if (a.Length != b.Length) return 0;

            double dot = 0;
            double magA = 0;
            double magB = 0;

            for (int i = 0; i < a.Length; i++)
            {
                dot += a[i] * b[i];
                magA += a[i] * a[i];
                magB += b[i] * b[i];
            }

            double denom = Math.Sqrt(magA) * Math.Sqrt(magB);
            return denom == 0 ? 0 : dot / denom;
        }

        public IActionResult Deals()
        {
            // Only show products that have a discounted price (on sale)
            var saleProducts = _context.tbl_product
                .Include(p => p.category)
                .ToList()
                .Where(p => {
                    decimal old = 0, disc = 0;
                    decimal.TryParse(p.product_price, out old);
                    decimal.TryParse(p.product_dis_price, out disc);
                    return old > 0 && disc > 0 && disc < old;
                })
                .ToList();

            ViewBag.customerSession = HttpContext.Session.GetString("CustomerName");
            return View(saleProducts);
        }
        public IActionResult Shop(string q, string cat)
        {
            var products = _context.tbl_product.Include(p => p.category).AsQueryable();

            if (!string.IsNullOrEmpty(q))
            {
                q = q.ToLower();
                products = products.Where(p =>
                    p.product_name.ToLower().Contains(q) ||
                    p.product_description.ToLower().Contains(q)
                );
            }

            if (!string.IsNullOrEmpty(cat) && cat != "all")
            {
                products = products.Where(p =>
                    p.category.cat_name.ToLower() == cat.ToLower()
                );
            }

            ViewBag.Categories = _context.tbl_Category.Select(c => c.cat_name).ToList();
            ViewBag.SearchQuery = q;
            ViewBag.SelectedCat = cat?.ToLower();  // pass this to highlight active nav

            return View(products.ToList());
        }
    }
}

