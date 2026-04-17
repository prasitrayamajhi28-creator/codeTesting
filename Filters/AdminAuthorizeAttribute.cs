using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace testingCode.Filters
{
    public class AdminAuthorizeAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            // Check if admin session exists
            var adminSession = context.HttpContext.Session.GetString("admin_session");

            if (string.IsNullOrEmpty(adminSession))
            {
                // If not logged in, redirect to Login page
                context.Result = new RedirectToActionResult("Login", "Admin", null);
            }

            base.OnActionExecuting(context);
        }
    }
}
