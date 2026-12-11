
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;
using SmartLibrary.Filters;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SmartLibrary.Areas.Delivery.Controllers
{
    [Area("Delivery")]
    [ServiceFilter(typeof(DeliveryAuthorizeFilter))]
    public class DashboardController : Controller
    {
        private readonly LibraryDbContext _context;

        public DashboardController(LibraryDbContext context)
        {
            _context = context;
        }

        // GET: /Delivery/Dashboard
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            int? deliveryPersonId =
                HttpContext.Session.GetInt32("DeliveryPersonId");

            if (!deliveryPersonId.HasValue ||
                deliveryPersonId.Value <= 0)
            {
                return RedirectToAction(
                    "Login",
                    "Account",
                    new { area = "Delivery" });
            }

            var deliveries = await _context.Deliveries
                .AsNoTracking()
                .Where(d => d.DeliveryPersonId == deliveryPersonId.Value)
                .Include(d => d.DeliveryPerson)
                .Include(d => d.BorrowRequest)
                    .ThenInclude(br => br!.Book)
                .Include(d => d.BorrowRequest)
                    .ThenInclude(br => br!.LibraryUser)
                .OrderByDescending(d => d.CreatedAt)
                .ToListAsync();

            // Dashboard statistics
            ViewBag.TotalDeliveries = deliveries.Count;

            ViewBag.PendingDeliveries = deliveries.Count(d =>
                d.DeliveryStatus == "Pending");

            ViewBag.AssignedDeliveries = deliveries.Count(d =>
                d.DeliveryStatus == "Assigned");

            ViewBag.InProgressDeliveries = deliveries.Count(d =>
                d.DeliveryStatus == "PickedUp");

            ViewBag.CompletedDeliveries = deliveries.Count(d =>
                d.DeliveryStatus == "Delivered");

            ViewBag.DeliveryPersonName =
                HttpContext.Session.GetString("DeliveryPersonName")
                ?? "Delivery Partner";

            return View(deliveries);
        }

        // POST: /Delivery/Dashboard/UpdateStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(
            int deliveryId,
            string status)
        {
            int? deliveryPersonId =
                HttpContext.Session.GetInt32("DeliveryPersonId");

            if (!deliveryPersonId.HasValue ||
                deliveryPersonId.Value <= 0)
            {
                return RedirectToAction(
                    "Login",
                    "Account",
                    new { area = "Delivery" });
            }

            if (deliveryId <= 0 ||
                string.IsNullOrWhiteSpace(status))
            {
                TempData["Error"] = "Invalid delivery details.";
                return RedirectToAction(nameof(Index));
            }

            // Only allow updating a delivery assigned to this partner
            var delivery = await _context.Deliveries
                .FirstOrDefaultAsync(d =>
                    d.DeliveryId == deliveryId &&
                    d.DeliveryPersonId == deliveryPersonId.Value);

            if (delivery == null)
            {
                TempData["Error"] =
                    "Delivery not found or not assigned to your account.";

                return RedirectToAction(nameof(Index));
            }

            // Validate and update the permitted status transition
            if (delivery.DeliveryOption != "HomeDelivery")
            {
                TempData["Error"] =
                    "Status updates are only available for home deliveries.";

                return RedirectToAction(nameof(Index));
            }

            if (delivery.DeliveryStatus == "Assigned" &&
                status == "PickedUp")
            {
                delivery.DeliveryStatus = "PickedUp";
                delivery.PickedUpAt = DateTime.Now;
            }
            else if (delivery.DeliveryStatus == "PickedUp" &&
                     status == "Delivered")
            {
                delivery.DeliveryStatus = "Delivered";
                delivery.DeliveredAt = DateTime.Now;
            }
            else
            {
                TempData["Error"] =
                    "Invalid status update. Refresh the page and try again.";

                return RedirectToAction(nameof(Index));
            }

            await _context.SaveChangesAsync();

            TempData["Success"] =
                $"Delivery #{delivery.DeliveryId} updated to {delivery.DeliveryStatus} successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
