using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
namespace SmartLibrary.Filters
{ 
    public class AdminAuthorizeFilter : IAsyncActionFilter 
    { 
        public async Task OnActionExecutionAsync(
            ActionExecutingContext context,
            ActionExecutionDelegate next) 
        { 
            var http = context.HttpContext; 
            var session = http.Session; 

            // Read the logged-in user's ID from session
            var userId = session.GetString("UserId"); 
            
            // Read the admin status from session
            var isAdmin = session.GetString("IsAdmin"); 
            
            // Redirect to Admin Login if not logged in or not an admin
            if (string.IsNullOrWhiteSpace(userId) || 
                !int.TryParse(userId, out _) || 
                isAdmin != "true") 
            { 
                context.Result = new RedirectToActionResult( 
                    "Login", 
                    "Account", 
                    new { area = "Admin" }); 
                return; 
            } 
            
            // Allow access to the requested action
            await next(); 
        } 
    } 
}