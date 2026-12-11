using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;
using SmartLibrary.Filters;

namespace SmartLibrary.Areas.Delivery.Controllers
{
    [Area("Delivery")]
    [ServiceFilter(typeof(DeliveryAuthorizeFilter))]
    public class DeliveriesController : Controller
    {
        private readonly LibraryDbContext _context;


    public DeliveriesController(LibraryDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(
            int id,
            string status)
        {
            int? deliveryPersonId =
                HttpContext.Session.GetInt32("DeliveryPersonId");

            if (!deliveryPersonId.HasValue || deliveryPersonId.Value <= 0)
            {
                return RedirectToAction(
                    "Login",
                    "Account",
                    new { area = "Delivery" });
            }

            var delivery = await _context.Deliveries
                .Include(d => d.BorrowRequest)
                .FirstOrDefaultAsync(d =>
                    d.DeliveryId == id &&
                    d.DeliveryPersonId == deliveryPersonId.Value);

            if (delivery == null)
            {
                TempData["Error"] =
                    "Delivery not found or it is not assigned to you.";

                return RedirectToAction(
                    "Index",
                    "Dashboard",
                    new { area = "Delivery" });
            }

            if (delivery.DeliveryOption != "HomeDelivery")
            {
                TempData["Error"] =
                    "Status updates through the delivery panel are only available for home deliveries.";

                return RedirectToAction(
                    "Index",
                    "Dashboard",
                    new { area = "Delivery" });
            }

            if (delivery.BorrowRequest == null ||
                delivery.BorrowRequest.Status != "Approved")
            {
                TempData["Error"] =
                    "Only deliveries for approved borrow requests can be updated.";

                return RedirectToAction(
                    "Index",
                    "Dashboard",
                    new { area = "Delivery" });
            }

            if (status == "PickedUp")
            {
                if (delivery.DeliveryStatus != "Pending")
                {
                    TempData["Error"] =
                        "Only pending deliveries can be marked as picked up.";

                    return RedirectToAction(
                        "Index",
                        "Dashboard",
                        new { area = "Delivery" });
                }

                delivery.DeliveryStatus = "PickedUp";
                delivery.PickedUpAt = DateTime.Now;
            }
            else if (status == "Delivered")
            {
                if (delivery.DeliveryStatus != "PickedUp")
                {
                    TempData["Error"] =
                        "Pick up the book before marking it as delivered.";

                    return RedirectToAction(
                        "Index",
                        "Dashboard",
                        new { area = "Delivery" });
                }

                delivery.DeliveryStatus = "Delivered";
                delivery.DeliveredAt = DateTime.Now;
            }
            else
            {
                TempData["Error"] = "Invalid delivery status.";

                return RedirectToAction(
                    "Index",
                    "Dashboard",
                    new { area = "Delivery" });
            }

            await _context.SaveChangesAsync();

            TempData["Success"] =
                status == "Delivered"
                    ? "Delivery marked as completed successfully."
                    : "Book marked as picked up successfully.";

            return RedirectToAction(
                "Index",
                "Dashboard",
                new { area = "Delivery" });
        }
    }


}
