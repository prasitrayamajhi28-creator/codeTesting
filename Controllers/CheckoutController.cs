using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;
using testingCode.Models;

namespace testingCode.Controllers
{
    public class CheckoutController : BaseController
    {
        private readonly ApplicationDbContext _db;
        private readonly IHttpClientFactory _httpClientFactory;

        // ── Khalti Keys ──
       
        private const string KhaltiSecretKey = "live_secret_key_c1d07f2926e64d19933b5025f66cb294";
        private const string KhaltiPublicKey = "live_public_key_6185c3adf77b43d5b3356743da156a36";

        // Khalti sandbox URL (use https://khalti.com/api/v2/ for live)
        private const string KhaltiInitiateUrl = "https://a.khalti.com/api/v2/epayment/initiate/";
        private const string KhaltiVerifyUrl = "https://a.khalti.com/api/v2/epayment/lookup/";

        public CheckoutController(ApplicationDbContext db, IHttpClientFactory httpClientFactory):base(db)
        {
            _db = db;
            _httpClientFactory = httpClientFactory;
        }

        // ─────────────────────────────────────────────────────
        // Helper — get logged in customer ID from session
        // ─────────────────────────────────────────────────────
        private int? LoggedInCustomerId =>
            HttpContext.Session.GetInt32("CustomerId");

        // =====================================================
        // GET  /Checkout/Index
        // Shows the checkout page with cart summary + address form
        // =====================================================
        [HttpGet]
        public IActionResult Index()
        {
            var customerId = HttpContext.Session.GetInt32("CustomerId");
            if (customerId == null) return RedirectToAction("Login", "Home");

            var customer = _db.tbl_customer.Find(customerId.Value);

            List<Cart> cartItems;

            // ── Check if this is a Buy Now ──
            var buyNowProductId = HttpContext.Session.GetInt32("BuyNowProductId");
            var buyNowQuantity = HttpContext.Session.GetInt32("BuyNowQuantity");

            if (buyNowProductId.HasValue)
            {
                // Build a temporary cart item — NOT saved to DB
                var product = _db.tbl_product
                    .Include(p => p.category)
                    .FirstOrDefault(p => p.product_id == buyNowProductId.Value);

                if (product != null)
                {
                    cartItems = new List<Cart>
            {
                new Cart
                {
                    prod_id          = product.product_id,
                    product_quantity = buyNowQuantity ?? 1,
                    cart_status      = 0,
                    products         = product
                }
            };
                }
                else
                {
                    cartItems = new List<Cart>();
                }
            }
            else
            {
                // Normal cart flow
                cartItems = _db.tbl_cart
                    .Include(c => c.products).ThenInclude(p => p.category)
                    .Where(c => c.cust_id == customerId.Value && c.cart_status == 0)
                    .ToList();
            }

            // Calculate totals
            decimal subtotal = 0;

            foreach (var item in cartItems)
            {
                decimal price = (Convert.ToDecimal(item.products.product_dis_price) > 0)
                    ? Convert.ToDecimal(item.products.product_dis_price)
                    : Convert.ToDecimal(item.products.product_price);

                subtotal += price * item.product_quantity;
            }
            decimal shipping = subtotal >= 2000 ? 0 : 150;
            decimal grandTotal = subtotal + shipping;

            ViewBag.CartItems = cartItems;
            ViewBag.Subtotal = subtotal;
            ViewBag.Shipping = shipping;
            ViewBag.GrandTotal = grandTotal;
            ViewBag.Customer = customer;
            ViewBag.IsBuyNow = buyNowProductId.HasValue;  // view can use this if needed

            return View();
        }
        // =====================================================
        // POST  /Checkout/PlaceOrderCOD
        // Cash on Delivery — saves order directly with status Pending
        // =====================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrderCOD(
            string delivery_name,
            string delivery_phone,
            string delivery_address,
            string delivery_city,
            string delivery_country)
        {
            if (LoggedInCustomerId == null)
                return RedirectToAction("Login", "Customer");

            // Server-side validation
            if (string.IsNullOrWhiteSpace(delivery_name) ||
                string.IsNullOrWhiteSpace(delivery_phone) ||
                string.IsNullOrWhiteSpace(delivery_address) ||
                string.IsNullOrWhiteSpace(delivery_city) ||
                string.IsNullOrWhiteSpace(delivery_country))
            {
                TempData["ErrorMessage"] = "Please fill in all delivery details.";
                return RedirectToAction("Index");
            }

            // Load cart items
            // Load cart — handle BuyNow session
            var buyNowProductId = HttpContext.Session.GetInt32("BuyNowProductId");
            var buyNowQuantity = HttpContext.Session.GetInt32("BuyNowQuantity");

            List<Cart> cartItems;

            if (buyNowProductId.HasValue)
            {
                var product = await _db.tbl_product.FindAsync(buyNowProductId.Value);
                if (product == null)
                {
                    TempData["ErrorMessage"] = "Product not found.";
                    return RedirectToAction("Index");
                }
                cartItems = new List<Cart>
    {
        new Cart
        {
            prod_id          = product.product_id,
            product_quantity = buyNowQuantity ?? 1,
            cart_status      = 0,
            products         = product
        }
    };
            }
            else
            {
                cartItems = await _db.tbl_cart
                    .Include(c => c.products)
                    .Where(c => c.cust_id == LoggedInCustomerId && c.cart_status == 0)
                    .ToListAsync();
            }

            if (!cartItems.Any())
            {
                TempData["ErrorMessage"] = "Your cart is empty.";
                return RedirectToAction("Index", "Cart");
            }
            // Calculate grand total
            decimal grandTotal = cartItems.Sum(item =>
            {
                decimal price = (Convert.ToDecimal(item.products.product_dis_price)> 0)
                    ? Convert.ToDecimal(item.products.product_dis_price)
                    : Convert.ToDecimal(item.products.product_price);
                return price * item.product_quantity;
            });

            decimal shipping = grandTotal >= 5000 ? 0 : 150;
            grandTotal += shipping;

            // Save the order to database
            int orderId = await SaveOrder(
                customerId: LoggedInCustomerId.Value,
                cartItems: cartItems,
                grandTotal: grandTotal,
                paymentStatus: "Pending",   // COD — not paid yet
                paymentMethod: "COD",
                deliveryName: delivery_name,
                deliveryPhone: delivery_phone,
                deliveryAddress: delivery_address,
                deliveryCity: delivery_city,
                deliveryCountry: delivery_country
            );

            // Mark cart items as ordered (cart_status = 1)
            foreach (var item in cartItems)
            {
                item.cart_status = 1;
                _db.tbl_cart.Update(item);
            }
            // Add this line in BOTH PlaceOrderCOD and KhaltiCallback
            // after SaveChanges(), before the redirect:

       
            await _db.SaveChangesAsync();
            HttpContext.Session.Remove("BuyNowProductId");
            HttpContext.Session.Remove("BuyNowQuantity");
            TempData["SuccessMessage"] = "Order placed successfully! Your order #" + orderId + " is confirmed.";
            return RedirectToAction("OrderConfirmation", new { orderId });
        }

        // =====================================================
        // POST  /Checkout/InitiateKhalti
        // Step 1 of Khalti — sends request to Khalti API,
        // gets back a payment URL, redirects customer to Khalti
        // =====================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> InitiateKhalti(
            string delivery_name,
            string delivery_phone,
            string delivery_address,
            string delivery_city,
            string delivery_country)
        {
            if (LoggedInCustomerId == null)
                return RedirectToAction("Login", "Customer");

            // Validate delivery details
            if (string.IsNullOrWhiteSpace(delivery_name) ||
                string.IsNullOrWhiteSpace(delivery_phone) ||
                string.IsNullOrWhiteSpace(delivery_address) ||
                string.IsNullOrWhiteSpace(delivery_city) ||
                string.IsNullOrWhiteSpace(delivery_country))
            {
                TempData["ErrorMessage"] = "Please fill in all delivery details before paying.";
                return RedirectToAction("Index");
            }

            // Load cart — handle BuyNow session
            var buyNowProductId = HttpContext.Session.GetInt32("BuyNowProductId");
            var buyNowQuantity = HttpContext.Session.GetInt32("BuyNowQuantity");

            List<Cart> cartItems;

            if (buyNowProductId.HasValue)
            {
                var product = await _db.tbl_product.FindAsync(buyNowProductId.Value);
                if (product == null)
                {
                    TempData["ErrorMessage"] = "Product not found.";
                    return RedirectToAction("Index");
                }
                cartItems = new List<Cart>
    {
        new Cart
        {
            prod_id          = product.product_id,
            product_quantity = buyNowQuantity ?? 1,
            cart_status      = 0,
            products         = product
        }
    };
            }
            else
            {
                cartItems = await _db.tbl_cart
                    .Include(c => c.products)
                    .Where(c => c.cust_id == LoggedInCustomerId && c.cart_status == 0)
                    .ToListAsync();
            }

            if (!cartItems.Any())
            {
                TempData["ErrorMessage"] = "Your cart is empty.";
                return RedirectToAction("Index", "Cart");
            }

            // Calculate total (Khalti needs amount in PAISA = Rs × 100)
            decimal subtotal = cartItems.Sum(item =>
            {
                decimal price = (Convert.ToDecimal(item.products.product_dis_price) > 0)
                    ? Convert.ToDecimal(item.products.product_dis_price)
                    : Convert.ToDecimal(item.products.product_price);
                return price * item.product_quantity;
            });
            decimal shipping = subtotal >= 5000 ? 0 : 150;
            decimal grandTotal = subtotal + shipping;
            long amountPaisa = (long)(grandTotal * 100); // convert to paisa

            // Save delivery details in session so we can use them after payment
            HttpContext.Session.SetString("delivery_name", delivery_name);
            HttpContext.Session.SetString("delivery_phone", delivery_phone);
            HttpContext.Session.SetString("delivery_address", delivery_address);
            HttpContext.Session.SetString("delivery_city", delivery_city);
            HttpContext.Session.SetString("delivery_country", delivery_country);

            // Load customer info for Khalti
            var customer = await _db.tbl_customer.FindAsync(LoggedInCustomerId);

            // Return URL — Khalti redirects here after payment
            string returnUrl = $"{Request.Scheme}://{Request.Host}/Checkout/KhaltiCallback";

            // Build the request body for Khalti API
            var khaltiPayload = new
            {
                return_url = returnUrl,
                website_url = $"{Request.Scheme}://{Request.Host}",
                amount = amountPaisa,
                purchase_order_id = "ORDER_" + LoggedInCustomerId + "_" + DateTime.Now.Ticks,
                purchase_order_name = "My-Shop Order",
                customer_info = new
                {
                    name = customer?.cust_name ?? delivery_name,
                    email = customer?.cust_email ?? "",
                    phone = delivery_phone
                }
            };

            // Call Khalti API
            try
            {
                var client = _httpClientFactory.CreateClient();
                client.DefaultRequestHeaders.Add("Authorization", "Key " + KhaltiSecretKey);

                var jsonBody = JsonSerializer.Serialize(khaltiPayload);
                var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(KhaltiInitiateUrl, content);
                var respBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    TempData["ErrorMessage"] = $"Khalti Error {(int)response.StatusCode}: {respBody}";
                    return RedirectToAction("Index");
                }

                // Parse Khalti response — it gives us a payment_url to redirect to
                using var doc = JsonDocument.Parse(respBody);
                var paymentUrl = doc.RootElement.GetProperty("payment_url").GetString();
                var pidx = doc.RootElement.GetProperty("pidx").GetString();

                // Save pidx in session — we need it to verify payment after callback
                HttpContext.Session.SetString("khalti_pidx", pidx ?? "");

                // Redirect customer to Khalti payment page
                return Redirect(paymentUrl!);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Could not connect to Khalti. Please use Cash on Delivery.";
                return RedirectToAction("Index");
            }
        }

        // =====================================================
        // GET  /Checkout/KhaltiCallback
        // Step 2 — Khalti redirects here after customer pays
        // URL has ?pidx=...&status=Completed&...
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> KhaltiCallback(
            string pidx,
            string status,
            string purchase_order_id,
            decimal? total_amount)
        {
            if (LoggedInCustomerId == null)
                return RedirectToAction("Login", "Customer");

            // If payment was not completed, show error
            if (status != "Completed")
            {
                TempData["ErrorMessage"] = "Payment was not completed. Please try again.";
                return RedirectToAction("Index");
            }

            // Verify payment with Khalti API (never trust just the URL params)
            try
            {
                var client = _httpClientFactory.CreateClient();
                client.DefaultRequestHeaders.Add("Authorization", "Key " + KhaltiSecretKey);

                var verifyPayload = JsonSerializer.Serialize(new { pidx });
                var content = new StringContent(verifyPayload, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(KhaltiVerifyUrl, content);
                var respBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    TempData["ErrorMessage"] = "Payment verification failed. Contact support with your transaction ID.";
                    return RedirectToAction("Index");
                }

                using var doc = JsonDocument.Parse(respBody);
                var verifyStatus = doc.RootElement.GetProperty("status").GetString();

                if (verifyStatus != "Completed")
                {
                    TempData["ErrorMessage"] = "Payment not verified. Please contact support.";
                    return RedirectToAction("Index");
                }
            }
            catch
            {
                TempData["ErrorMessage"] = "Could not verify payment. Please contact support.";
                return RedirectToAction("Index");
            }

            // Payment verified — load cart and save order
            var cartItems = await _db.tbl_cart
                .Include(c => c.products)
                .Where(c => c.cust_id == LoggedInCustomerId && c.cart_status == 0)
                .ToListAsync();

            if (!cartItems.Any())
            {
                TempData["ErrorMessage"] = "Cart is empty or order already placed.";
                return RedirectToAction("Index", "Home");
            }

            // Recalculate total
            decimal subtotal = cartItems.Sum(item =>
            {
                decimal price = (Convert.ToDecimal(item.products.product_dis_price) > 0)
                    ? Convert.ToDecimal(item.products.product_dis_price)
                    : Convert.ToDecimal(item.products.product_price);
                return price * item.product_quantity;
            });

            decimal shipping = subtotal >= 5000 ? 0 : 150;
            decimal grandTotal = subtotal + shipping;

            // Get delivery details from session
            string deliveryName = HttpContext.Session.GetString("delivery_name") ?? "";
            string deliveryPhone = HttpContext.Session.GetString("delivery_phone") ?? "";
            string deliveryAddress = HttpContext.Session.GetString("delivery_address") ?? "";
            string deliveryCity = HttpContext.Session.GetString("delivery_city") ?? "";
            string deliveryCountry = HttpContext.Session.GetString("delivery_country") ?? "";

            // Save order with Paid status
            int orderId = await SaveOrder(
                customerId: LoggedInCustomerId.Value,
                cartItems: cartItems,
                grandTotal: grandTotal,
                paymentStatus: "Paid",
                paymentMethod: "Khalti",
                deliveryName: deliveryName,
                deliveryPhone: deliveryPhone,
                deliveryAddress: deliveryAddress,
                deliveryCity: deliveryCity,
                deliveryCountry: deliveryCountry,
                khaltiPidx: pidx
            );

            // Mark cart items as ordered
            foreach (var item in cartItems)
            {
                item.cart_status = 1;
                _db.tbl_cart.Update(item);
            }
            await _db.SaveChangesAsync();

            // Clear delivery session keys
            HttpContext.Session.Remove("delivery_name");
            HttpContext.Session.Remove("delivery_phone");
            HttpContext.Session.Remove("delivery_address");
            HttpContext.Session.Remove("delivery_city");
            HttpContext.Session.Remove("delivery_country");
            HttpContext.Session.Remove("khalti_pidx");
            HttpContext.Session.Remove("BuyNowProductId");
            HttpContext.Session.Remove("BuyNowQuantity");

            TempData["SuccessMessage"] = "Payment successful! Your order #" + orderId + " is confirmed.";
            return RedirectToAction("OrderConfirmation", new { orderId });
        }

        // =====================================================
        // GET  /Checkout/OrderConfirmation?orderId=5
        // Thank you page shown after successful order
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> OrderConfirmation(int orderId)
        {
            if (LoggedInCustomerId == null)
                return RedirectToAction("Login", "Customer");

            var order = await _db.tbl_order
                .Include(o => o.orderItems)
                    .ThenInclude(oi => oi.product)
                .Include(o => o.customer)
                .FirstOrDefaultAsync(o => o.order_id == orderId &&
                                          o.cust_id == LoggedInCustomerId);

            if (order == null)
            {
                TempData["ErrorMessage"] = "Order not found.";
                return RedirectToAction("Index", "Home");
            }

            return View(order);
        }

        // =====================================================
        // PRIVATE HELPER — SaveOrder
        // Creates Order + OrderItems in database
        // Called by both COD and Khalti flows
        // =====================================================
        private async Task<int> SaveOrder(
            int customerId,
            List<Cart> cartItems,
            decimal grandTotal,
            string paymentStatus,
            string paymentMethod,
            string deliveryName,
            string deliveryPhone,
            string deliveryAddress,
            string deliveryCity,
            string deliveryCountry,
            string? khaltiPidx = null)
        {
            // Create the Order record
            var order = new Order
            {
                cust_id = customerId,
                total_amount = grandTotal,
                payment_status = paymentStatus,
                order_date = DateTime.Now
            };

            _db.tbl_order.Add(order);
            await _db.SaveChangesAsync(); // Save first so we get order_id

            // Create an OrderItem record for each cart item
            foreach (var cartItem in cartItems)
            {
                decimal price = (Convert.ToDecimal(cartItem.products.product_dis_price)> 0)
                    ? Convert.ToDecimal(cartItem.products.product_dis_price)
                    : Convert.ToDecimal(cartItem.products.product_price);

                var orderItem = new OrderItem
                {
                    order_id = order.order_id,
                    product_id = cartItem.prod_id,
                    quantity = cartItem.product_quantity,
                    price = price
                };

                _db.tbl_orderitem.Add(orderItem);
            }

            await _db.SaveChangesAsync();
            return order.order_id;
        }
    }
}
