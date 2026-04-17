using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using testingCode.Filters;
using testingCode.Models;
using testingCode.ViewModels;


namespace testingCode.Controllers;

public class AdminController : BaseController
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _env;
    public AdminController(ApplicationDbContext context, IWebHostEnvironment env) : base(context)
    {
        _context = context;
        _env = env;

    }
    public IActionResult Index()
    {

        return View();
    }
    [AdminAuthorize]
    public IActionResult product()
    {
        var data = _context.tbl_product.Include(x => x.category).ToList();
        return View(data);
    }
    [AdminAuthorize]
    public IActionResult addProduct()
    {
        ViewBag.CategoryList = _context.tbl_Category.ToList();
        int count = _context.tbl_product.Count();
        ViewBag.ProductCount = count;

        return View();
    }

    [HttpPost]
    public IActionResult addProduct(Product prod, IFormFile product_image)
    {

        if (product_image != null)
        {
            string path = Path.Combine(_env.WebRootPath, "product_image", product_image.FileName);
            using (var fs = new FileStream(path, FileMode.Create))
            {
                product_image.CopyTo(fs);
            }
            prod.product_image = product_image.FileName;
        }


        _context.tbl_product.Add(prod);
        _context.SaveChanges();
        return RedirectToAction("Product");


    }
    [AdminAuthorize]
    public IActionResult deleteConfirmProduct(int id)

    {
        return View(_context.tbl_product.Include(p => p.category).FirstOrDefault(p => p.product_id == id));
    }
    [AdminAuthorize]
    public IActionResult deleteProduct(int id)
    {
        var product = _context.tbl_product.Find(id);
        _context.tbl_product.Remove(product);
       
        _context.SaveChanges();
        return RedirectToAction("Product");
    }
    [AdminAuthorize]
    public IActionResult productDetails(int id)
    {

        return View(_context.tbl_product.Include(p => p.category).FirstOrDefault(p => p.product_id == id));
    }
    [AdminAuthorize]
    public IActionResult updateProduct(int id)
    {
        ViewBag.CategoryList = _context.tbl_Category.ToList();
        var product = _context.tbl_product.Find(id);
        ViewBag.SelectedCategoryId = product.cat_id;
        return View(product);
    }
    [HttpPost]
    public IActionResult updateProduct(Product product)
    {
        var existingProduct = _context.tbl_product
                                      .AsNoTracking()
                                      .FirstOrDefault(p => p.product_id == product.product_id);

        if (existingProduct == null)
        {
            return NotFound();
        }

        // Check if values are same
        if (existingProduct.product_name == product.product_name &&
            existingProduct.product_price == product.product_price &&
            existingProduct.product_dis_price == product.product_dis_price &&
            existingProduct.product_description == product.product_description &&
            existingProduct.cat_id == product.cat_id)
        {
            TempData["WarningMessage"] = "No changes were made.";
            return RedirectToAction("updateProduct", new { id = product.product_id });
        }

        _context.tbl_product.Update(product);
        _context.SaveChanges();

        TempData["SuccessMessage"] = "Product updated successfully ✔";
        return RedirectToAction("updateProduct", new { id = product.product_id });
    }
    [HttpPost]
    public IActionResult ChangeProductImage(IFormFile product_image, Product product)
    {
        var existingProduct = _context.tbl_product.Find(product.product_id);

        if (existingProduct == null)
        {
            return NotFound();
        }

        // If no image selected
        if (product_image == null)
        {
            TempData["WarningMessage"] = "Please select an image.";
            return RedirectToAction("updateProduct", new { id = product.product_id });
        }

        // If same image selected
        if (existingProduct.product_image == product_image.FileName)
        {
            TempData["WarningMessage"] = "Same image selected. No changes made.";
            return RedirectToAction("updateProduct", new { id = product.product_id });
        }

        string imagePath = Path.Combine(
            _env.WebRootPath,
            "product_image",
            product_image.FileName
        );

        using (FileStream fs = new FileStream(imagePath, FileMode.Create))
        {
            product_image.CopyTo(fs);
        }

        existingProduct.product_image = product_image.FileName;

        _context.tbl_product.Update(existingProduct);
        _context.SaveChanges();

        TempData["SuccessMessage"] = "Product image changed successfully 🖼️";
        return RedirectToAction("updateProduct", new { id = product.product_id });
    }
    [AdminAuthorize]
    public IActionResult fetchCategory()
    {
        return View(_context.tbl_Category.ToList());
    }
    [AdminAuthorize]
    public IActionResult addCategory()
    {
        return View(new Category());
    }

    [HttpPost]
    public IActionResult addCategory(Category cat)
    {
        _context.tbl_Category.Add(cat);
        _context.SaveChanges();
        return RedirectToAction("fetchCategory");
    }
    [AdminAuthorize]
    public IActionResult updateCategory(int id)
    {
        return View(_context.tbl_Category.Find(id));
    }
    [HttpPost]
    public IActionResult updateCategory(Category cat)
    {
        _context.tbl_Category.Update(cat);
        _context.SaveChanges();
        return RedirectToAction("fetchCategory");
    }
    [AdminAuthorize]
    public IActionResult deleteConfirmCategory(int id)
    {
        return View(_context.tbl_Category.FirstOrDefault(a => a.cat_id == id));
    }
    [AdminAuthorize]

    public IActionResult deleteCategory(int id)
    {
        var category = _context.tbl_Category.Find(id);
        _context.tbl_Category.Remove(category);
        _context.SaveChanges();
        return RedirectToAction("fetchCategory");
    }
    [AdminAuthorize]
    public IActionResult fetchCustomers()
    {

        return View(
        _context.tbl_customer.ToList());
    }
    [AdminAuthorize]
    public IActionResult customerDetails(int id)
    {

        return View(_context.tbl_customer.FirstOrDefault(a => a.cust_id == id));
    }
    [AdminAuthorize]
    public IActionResult updateCustomer(int id)
    {
        return View(_context.tbl_customer.Find(id));
    }
    [HttpPost]
    public IActionResult updateCustomer(Customer customer, IFormFile? customer_image)
    {
        // fetch existing customer from DB
        var existingCustomer = _context.tbl_customer
            .FirstOrDefault(c => c.cust_id == customer.cust_id);

        if (existingCustomer == null)
            return NotFound();

        // update normal fields
        existingCustomer.cust_name = customer.cust_name;
        existingCustomer.cust_email = customer.cust_email;
        existingCustomer.cust_phone = customer.cust_phone;
        existingCustomer.cust_country = customer.cust_country;
        existingCustomer.cust_city = customer.cust_city;
        existingCustomer.cust_address = customer.cust_address;
        existingCustomer.cust_age = customer.cust_age;
        existingCustomer.cust_gender = customer.cust_gender;
        existingCustomer.cust_password = customer.cust_password;

        // image update (ONLY if new image uploaded)
        if (customer_image != null && customer_image.Length > 0)
        {
            string fileName = Guid.NewGuid() + Path.GetExtension(customer_image.FileName);
            string imagePath = Path.Combine(_env.WebRootPath, "customer_image", fileName);

            using (var fs = new FileStream(imagePath, FileMode.Create))
            {
                customer_image.CopyTo(fs);
            }

            existingCustomer.customer_image = fileName;
        }

        _context.SaveChanges();

        return RedirectToAction("fetchCustomers");
    }
    [AdminAuthorize]
    public IActionResult deleteConfirmCustomer(int id)
    {
        return View(_context.tbl_customer.FirstOrDefault(a => a.cust_id == id));
    }
    [AdminAuthorize]
    public IActionResult deleteCustomer(int id)
    {
        var customer = _context.tbl_customer.Find(id);
        _context.tbl_customer.Remove(customer);
        _context.SaveChanges();
        return RedirectToAction("fetchCustomers");
    }
    [AdminAuthorize]
    public IActionResult Dashboard()
    {
        var vm = new AdminDashboardVM
        {
            TotalCustomers = _context.tbl_customer.Count(),
            TotalProducts = _context.tbl_product.Count(),
            TotalOrders = _context.tbl_order.Count(),            // ← was tbl_customer by mistake
            TotalRevenue = _context.tbl_order
                                .Where(o => o.payment_status == "Paid")
                                .Sum(o => (decimal?)o.total_amount) ?? 0,  // ?? 0 prevents crash if no paid orders yet
            RecentOrders = _context.tbl_order
                                .Include(o => o.customer)
                                .Include(o => o.orderItems)
                                .OrderByDescending(o => o.order_date)
                                .Take(5)
                                .ToList()
        };

        return View(vm);
    }



    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]

    public IActionResult Login(string adminEmail, string adminPassword)
    {
        var admin = _context.tbl_admin.FirstOrDefault(a => a.admin_email == adminEmail);

        if (admin != null && admin.admin_password == adminPassword)
        {
            // Set session
            HttpContext.Session.SetString("admin_session", admin.admin_id.ToString());
            return RedirectToAction("Dashboard");
        }
        else
        {
            ViewBag.message = "Incorrect Username or Password";
            return View();
        }
    }
    [AdminAuthorize]
    public IActionResult Logout()
    {
        HttpContext.Session.Remove("admin_session");
        return RedirectToAction("Login");
    }
    [AdminAuthorize]
    public IActionResult Profile()
    {
        var adminId = HttpContext.Session.GetString("admin_session");

        if (string.IsNullOrEmpty(adminId))
        {
            return RedirectToAction("Login");
        }

        int id = int.Parse(adminId);

        var row = _context.tbl_admin
                          .FirstOrDefault(a => a.admin_id == id);


        return View(row);
    }

    [HttpPost]
    public IActionResult Profile(Admin admin)
    {
        _context.tbl_admin.Update(admin);
        _context.SaveChanges();
        return RedirectToAction("Profile");
    }
    [HttpPost]
    public IActionResult ChangeProfileImage(IFormFile admin_image, Admin admin)
    {

        string ImagePath = Path.Combine(_env.WebRootPath, "admin_picture", admin_image.FileName);
        FileStream fs = new FileStream(ImagePath, FileMode.Create);
        admin_image.CopyTo(fs);
        admin.admin_image = admin_image.FileName;
        _context.tbl_admin.Update(admin);
        _context.SaveChanges();
        return RedirectToAction("Profile");
    }



    // ── GET /Admin/FetchOrders ──
    // Shows all orders with customer info and items count
    [AdminAuthorize]
    public async Task<IActionResult> Orders()
    {
        var orders = await _context.tbl_order
            .Include(o => o.customer)
            .Include(o => o.orderItems)
            .OrderByDescending(o => o.order_date)   // newest first
            .ToListAsync();

        return View(orders);
    }

    // ── GET /Admin/OrderDetails?id=5 ──
    // Shows full detail of a single order
    [AdminAuthorize]
    public async Task<IActionResult> OrderDetails(int id)
    {
        var order = await _context.tbl_order
            .Include(o => o.customer)
            .Include(o => o.orderItems)
                .ThenInclude(oi => oi.product)
            .FirstOrDefaultAsync(o => o.order_id == id);

        if (order == null)
        {
            TempData["ErrorMessage"] = "Order not found.";
            return RedirectToAction("FetchOrders");
        }

        return View(order);
    }


    // Updates payment_status of an order (Pending / Paid / Failed)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateOrderStatus(int order_id, string payment_status)
    {
        var order = await _context.tbl_order.FindAsync(order_id);

        if (order == null)
        {
            TempData["ErrorMessage"] = "Order not found.";
            return RedirectToAction("FetchOrders");
        }

        order.payment_status = payment_status;
        _context.tbl_order.Update(order);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Order #{order_id} status updated to {payment_status}.";
        return RedirectToAction("OrderDetails", new { id = order_id });
    }

    // Updates delivery_status of an order
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDeliveryStatus(int order_id, string delivery_status)
    {
        var order = await _context.tbl_order.FindAsync(order_id);

        if (order == null)
        {
            TempData["ErrorMessage"] = "Order not found.";
            return RedirectToAction("FetchOrders");
        }

        order.delivery_status = delivery_status;
        _context.tbl_order.Update(order);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Order #{order_id} delivery status updated to {delivery_status}.";
        return RedirectToAction("OrderDetails", new { id = order_id });
    }
    [AdminAuthorize]
    public IActionResult Analytics()
    {
        var now = DateTime.Now;
        var day30 = now.AddDays(-29).Date;   // last 30 days
        var month12 = now.AddMonths(-11);      // last 12 months

        // ── Revenue & Orders by DAY (last 30 days) ──
        var paidOrders30 = _context.tbl_order
            .Where(o => o.payment_status == "Paid" && o.order_date >= day30)
            .ToList();

        var allOrders30 = _context.tbl_order
            .Where(o => o.order_date >= day30)
            .ToList();

        var revenueByDay = new Dictionary<string, decimal>();
        var ordersByDay = new Dictionary<string, int>();

        for (int i = 0; i < 30; i++)
        {
            var day = day30.AddDays(i);
            var label = day.ToString("dd MMM");

            revenueByDay[label] = paidOrders30
                .Where(o => o.order_date.Date == day)
                .Sum(o => o.total_amount);

            ordersByDay[label] = allOrders30
                .Count(o => o.order_date.Date == day);
        }

        // ── Revenue & Orders by MONTH (last 12 months) ──
        var allOrders12 = _context.tbl_order
            .Where(o => o.order_date >= month12)
            .ToList();

        var revenueByMonth = new Dictionary<string, decimal>();
        var ordersByMonth = new Dictionary<string, int>();

        for (int i = 11; i >= 0; i--)
        {
            var month = now.AddMonths(-i);
            var label = month.ToString("MMM yyyy");

            revenueByMonth[label] = allOrders12
                .Where(o => o.order_date.Month == month.Month && o.order_date.Year == month.Year
                         && o.payment_status == "Paid")
                .Sum(o => o.total_amount);

            ordersByMonth[label] = allOrders12
                .Count(o => o.order_date.Month == month.Month && o.order_date.Year == month.Year);
        }

        // ── Top 5 products by quantity sold ──
        var topProducts = _context.tbl_orderitem
            .Include(oi => oi.product)
            .GroupBy(oi => oi.product_id)
            .Select(g => new TopProductItem
            {
                ProductName = g.First().product.product_name,
                ProductImage = g.First().product.product_image,
                TotalQtySold = g.Sum(x => x.quantity),
                TotalRevenue = g.Sum(x => x.price * x.quantity)
            })
            .OrderByDescending(x => x.TotalQtySold)
            .Take(5)
            .ToList();

        // ── Customer registrations by day (last 30 days) ──
        var customers30 = _context.tbl_customer.ToList();
        var customersByDay = new Dictionary<string, int>();
        for (int i = 0; i < 30; i++)
        {
            var day = day30.AddDays(i);
            var label = day.ToString("dd MMM");

            customersByDay[label] = 0;
        }

        // ── Status splits ──
        var allOrders = _context.tbl_order.ToList();

        var vm = new AdminAnalyticsVM
        {
            TotalRevenue = allOrders.Where(o => o.payment_status == "Paid").Sum(o => (decimal?)o.total_amount) ?? 0,
            TotalOrders = allOrders.Count,
            TotalCustomers = _context.tbl_customer.Count(),
            TotalProducts = _context.tbl_product.Count(),

            RevenueByDay = revenueByDay,
            OrdersByDay = ordersByDay,
            RevenueByMonth = revenueByMonth,
            OrdersByMonth = ordersByMonth,

            TopProducts = topProducts,
            CustomersByDay = customersByDay,

            PaidOrders = allOrders.Count(o => o.payment_status == "Paid"),
            PendingOrders = allOrders.Count(o => o.payment_status == "Pending"),
            FailedOrders = allOrders.Count(o => o.payment_status == "Failed"),

            ProcessingOrders = allOrders.Count(o => (o.delivery_status ?? "Processing") == "Processing"),
            ShippedOrders = allOrders.Count(o => (o.delivery_status ?? "Processing") == "Shipped"),
            DeliveredOrders = allOrders.Count(o => (o.delivery_status ?? "Processing") == "Delivered"),
            CancelledOrders = allOrders.Count(o => (o.delivery_status ?? "Processing") == "Cancelled"),
        };

        return View(vm);
    }
    [AdminAuthorize]
    public IActionResult FetchReviews()
    {
        var reviews = _context.tbl_review
            .Include(r => r.customer)
            .Include(r => r.product)
            .OrderByDescending(r => r.review_date)
            .ToList();

        return View(reviews);
    }

    [AdminAuthorize]
    public IActionResult DeleteReview(int id)
    {
        var review = _context.tbl_review.Find(id);

        if (review == null)
        {
            TempData["ErrorMessage"] = "Review not found.";
            return RedirectToAction("FetchReviews");
        }

        _context.tbl_review.Remove(review);
        _context.SaveChanges();

        TempData["SuccessMessage"] = "Review deleted successfully.";
        return RedirectToAction("FetchReviews");
    }
    [AdminAuthorize]

    [HttpGet]
    public IActionResult GlobalSearch(string q)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Length < 2)
            return Json(new { results = new object[] { } });

        q = q.ToLower().Trim();

        // ── Products ──
        var products = _context.tbl_product
            .Include(p => p.category)
            .Where(p => p.product_name.ToLower().Contains(q) ||
                        (p.category != null && p.category.cat_name.ToLower().Contains(q)))
            .Take(4)
            .ToList()  // ← must ToList() first so Convert works in memory
            .Select(p => new
            {
                type = "Product",
                icon = "fa-box",
                color = "#6366f1",
                title = p.product_name,
                sub = (p.category != null ? p.category.cat_name : "") + " · Rs " + p.product_price,
                url = "/Admin/productDetails?id=" + p.product_id,
                image = p.product_image != null ? "/product_image/" + p.product_image : "",
                badge = Convert.ToDecimal(p.product_dis_price) > 0 ? "SALE" : ""
            }).ToList<object>();

        // ── Customers ──
        var customers = _context.tbl_customer
            .Where(c => c.cust_name.ToLower().Contains(q) ||
                        c.cust_email.ToLower().Contains(q))
            .Take(3)
            .Select(c => new
            {
                type = "Customer",
                icon = "fa-user",
                color = "#0891b2",
                title = c.cust_name,
                sub = c.cust_email,
                url = "/Admin/CustomerDetails?id=" + c.cust_id,
                image = c.customer_image != null ? "/customer_image/" + c.customer_image : "",
                badge = ""
            }).ToList<object>();

        // ── Orders ──
        var orders = _context.tbl_order
            .Include(o => o.customer)
            .Where(o => o.order_id.ToString().Contains(q) ||
                        (o.customer != null && o.customer.cust_name.ToLower().Contains(q)))
            .OrderByDescending(o => o.order_date)
            .Take(3)
            .Select(o => new
            {
                type = "Order",
                icon = "fa-receipt",
                color = "#f59e0b",
                title = "Order #" + o.order_id,
                sub = (o.customer != null ? o.customer.cust_name : "Unknown") + " · Rs " + o.total_amount,
                url = "/Admin/OrderDetails?id=" + o.order_id,
                image = "",
                badge = o.payment_status
            }).ToList<object>();

        // ── Categories ──
        var categories = _context.tbl_Category
            .Where(c => c.cat_name.ToLower().Contains(q))
            .Take(2)
            .Select(c => new
            {
                type = "Category",
                icon = "fa-tags",
                color = "#059669",
                title = c.cat_name,
                sub = "View products in this category",
                url = "/Admin/fetchCategory",
                image = "",
                badge = ""
            }).ToList<object>();

        var all = products
            .Concat(customers)
            .Concat(orders)
            .Concat(categories)
            .ToList();

        return Json(new { results = all, query = q });
    }
    public async Task<IActionResult> GetNotifications()
    {
        var notifications = new List<object>();

        // ── Orders (last 10) ──
        var recentOrders = await _context.tbl_order
            .Include(o => o.customer)
            .OrderByDescending(o => o.order_date)
            .Take(10)
            .ToListAsync();

        foreach (var o in recentOrders)
        {
            notifications.Add(new
            {
                type = "order",
                icon = "🧾",
                color = "#6366f1",
                title = "New Order #" + o.order_id,
                subtitle = (o.customer != null ? o.customer.cust_name : "Customer") +
                           " · Rs " + o.total_amount.ToString("N0"),
                time = o.order_date,
                timeAgo = TimeAgo(o.order_date),
                url = "/Admin/OrderDetails?id=" + o.order_id,
                status = o.payment_status
            });
        }

        // ── Customers (last 5) ──
        var recentCustomers = await _context.tbl_customer
            .OrderByDescending(c => c.cust_id)
            .Take(5)
            .ToListAsync();

        foreach (var c in recentCustomers)
        {
            notifications.Add(new
            {
                type = "customer",
                icon = "👤",
                color = "#10b981",
                title = "New Customer",
                subtitle = c.cust_name + " · " + c.cust_email,
                time = DateTime.Now,
                timeAgo = "Recently",
                url = "/Admin/CustomerDetails?id=" + c.cust_id,
                status = ""
            });
        }

        // ── Reviews (last 5) ──
        var recentReviews = await _context.tbl_review
            .Include(r => r.customer)
            .Include(r => r.product)
            .OrderByDescending(r => r.review_date)
            .Take(5)
            .ToListAsync();

        foreach (var r in recentReviews)
        {
            var stars = new string('★', r.rating) + new string('☆', 5 - r.rating);
            notifications.Add(new
            {
                type = "review",
                icon = "⭐",
                color = "#f59e0b",
                title = "New Review " + stars,
                subtitle = (r.customer?.cust_name ?? "Customer") +
                           " on " + (r.product?.product_name ?? "Product"),
                time = r.review_date,
                timeAgo = TimeAgo(r.review_date),
                url = "/Admin/FetchReviews",
                status = ""
            });
        }

        // Sort by time, take 15
        var sorted = notifications
            .OrderByDescending(n => ((dynamic)n).time)
            .Take(15)
            .ToList();

        int unreadCount = await _context.tbl_order
            .CountAsync(o => o.order_date >= DateTime.Now.AddHours(-24));

        return Json(new { notifications = sorted, unreadCount = unreadCount });
    }

    private string TimeAgo(DateTime dt)
    {
        var diff = DateTime.Now - dt;
        if (diff.TotalMinutes < 1) return "Just now";
        if (diff.TotalMinutes < 60) return (int)diff.TotalMinutes + "m ago";
        if (diff.TotalHours < 24) return (int)diff.TotalHours + "h ago";
        if (diff.TotalDays < 7) return (int)diff.TotalDays + "d ago";
        return dt.ToString("MMM dd");
    }
}


