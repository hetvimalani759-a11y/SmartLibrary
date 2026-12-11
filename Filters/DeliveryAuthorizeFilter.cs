
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;

namespace SmartLibrary.Filters
{
    public class DeliveryAuthorizeFilter : IAsyncActionFilter
    {
        private readonly LibraryDbContext _context;

        public DeliveryAuthorizeFilter(LibraryDbContext context)
        {
            _context = context;
        }

        public async Task OnActionExecutionAsync(
            ActionExecutingContext context,
            ActionExecutionDelegate next)
        {
            var http = context.HttpContext;
            var session = http.Session;

            int? deliveryPersonId =
                session.GetInt32("DeliveryPersonId");

            if (!deliveryPersonId.HasValue ||
                deliveryPersonId.Value <= 0)
            {
                context.Result = new RedirectToActionResult(
                    "Login",
                    "Account",
                    new { area = "Delivery" });

                return;
            }

            bool isActive = await _context.DeliveryPeople
                .AsNoTracking()
                .AnyAsync(d =>
                    d.DeliveryPersonId == deliveryPersonId.Value &&
                    d.IsActive);

            if (!isActive)
            {
                session.Remove("DeliveryPersonId");
                session.Remove("DeliveryPersonName");

                context.Result = new RedirectToActionResult(
                    "Login",
                    "Account",
                    new { area = "Delivery" });

                return;
            }

            await next();
        }
    }
}