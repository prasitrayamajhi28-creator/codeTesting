using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace testingCode.Filters
{
    public class CustomerAuthorizeAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            // Get the customer ID from session
            int? customerSession = context.HttpContext.Session.GetInt32("CustomerId");

            // If customer is not logged in, redirect to Login page
            if (!customerSession.HasValue)
            {
                context.Result = new RedirectToActionResult("Login", "Home", null);
            }

            base.OnActionExecuting(context);
        }
    }
}