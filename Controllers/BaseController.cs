using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using testingCode.Models;

public class BaseController : Controller
{
    protected readonly ApplicationDbContext _context;

    public BaseController(ApplicationDbContext context)
    {
        _context = context;
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        // Get customer ID from session
        int? custId = HttpContext.Session.GetInt32("CustomerId");
        ViewBag.customerSession = custId;
        // Count all products 
        ViewBag.ProductCount = _context.tbl_product.Count();
        ViewBag.ordercount = _context.tbl_order.Count();

        // Get admin image safely
        var admin = _context.tbl_admin.FirstOrDefault(); // or filter by admin_id
        ViewBag.AdminImage = admin?.admin_image;
        ViewBag.AdminName = admin?.admin_name;
        ViewBag.AdminEmail = admin?.admin_email;
        // Count cart items for this customer (active items only)
        ViewBag.Categories = _context.tbl_Category
      .Select(c => c.cat_name)
      .OrderBy(c => c)
      .ToList();
        if (custId != null)
        {
            ViewBag.WishlistCount = _context.tbl_wishlist.Count(w => w.cust_id == custId.Value);
        
        }
        base.OnActionExecuting(context);
    }
 
}