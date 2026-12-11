
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;
using SmartLibrary.Models;
using SmartLibrary.Filters;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SmartLibrary.Areas.Admin.Controllers
{
    [Area("Admin")]
    [ServiceFilter(typeof(AdminAuthorizeFilter))]
    public class DeliveryManagementController : Controller
    {
        private readonly LibraryDbContext _context;

        public DeliveryManagementController(
            LibraryDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var requests = await _context.BorrowRequests
                .AsNoTracking()
                .Include(r => r.Book)
                .Include(r => r.LibraryUser)
                .Include(r => r.DeliveryArea)
                .OrderByDescending(r => r.RequestDate)
                .ToListAsync();

            ViewBag.DeliveryPeople = await _context.DeliveryPeople
                .AsNoTracking()
                .Where(d => d.IsActive)
                .OrderBy(d => d.FullName)
                .ToListAsync();

            ViewBag.Deliveries = await _context.Deliveries
                .AsNoTracking()
                .Include(d => d.DeliveryPerson)
                .Include(d => d.BorrowRequest)
                    .ThenInclude(r => r!.Book)
                .Include(d => d.BorrowRequest)
                    .ThenInclude(r => r!.LibraryUser)
                .OrderByDescending(d => d.CreatedAt)
                .ToListAsync();

            return View(requests);
        }

        // Assign an active delivery person to a pending home delivery.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignDeliveryPerson(
            int deliveryId,
            int deliveryPersonId)
        {
            if (deliveryId <= 0 || deliveryPersonId <= 0)
            {
                TempData["Error"] =
                    "Select a valid delivery and delivery person.";

                return RedirectToAction(nameof(Index));
            }

            var delivery = await _context.Deliveries
                .Include(d => d.BorrowRequest)
                .FirstOrDefaultAsync(d =>
                    d.DeliveryId == deliveryId);

            if (delivery == null)
            {
                TempData["Error"] = "Delivery record not found.";
                return RedirectToAction(nameof(Index));
            }

            if (delivery.DeliveryOption != "HomeDelivery")
            {
                TempData["Error"] =
                    "Delivery persons can only be assigned to home deliveries.";

                return RedirectToAction(nameof(Index));
            }

            if (delivery.BorrowRequest == null ||
                delivery.BorrowRequest.Status != "Approved")
            {
                TempData["Error"] =
                    "Only deliveries for approved requests can be assigned.";

                return RedirectToAction(nameof(Index));
            }

            if (delivery.DeliveryStatus != "Pending")
            {
                TempData["Error"] =
                    "Only pending deliveries can be assigned.";

                return RedirectToAction(nameof(Index));
            }

            var person = await _context.DeliveryPeople
                .FirstOrDefaultAsync(d =>
                    d.DeliveryPersonId == deliveryPersonId &&
                    d.IsActive);

            if (person == null)
            {
                TempData["Error"] =
                    "The selected delivery person is not active.";

                return RedirectToAction(nameof(Index));
            }

            delivery.DeliveryPersonId = person.DeliveryPersonId;
            delivery.AssignedAt = DateTime.Now;
            delivery.DeliveryStatus = "Assigned";

            await _context.SaveChangesAsync();

            TempData["Success"] =
                $"Delivery assigned successfully to {person.FullName}.";

            return RedirectToAction(nameof(Index));
        }

        // Confirm handing over a library-pickup book.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmLibraryPickup(
            int deliveryId,
            string? adminRemark)
        {
            if (deliveryId <= 0)
            {
                TempData["Error"] = "Invalid pickup record.";
                return RedirectToAction(nameof(Index));
            }

            var delivery = await _context.Deliveries
                .Include(d => d.BorrowRequest)
                .FirstOrDefaultAsync(d =>
                    d.DeliveryId == deliveryId);

            if (delivery == null)
            {
                TempData["Error"] = "Pickup record not found.";
                return RedirectToAction(nameof(Index));
            }

            if (delivery.DeliveryOption != "LibraryPickup")
            {
                TempData["Error"] =
                    "This record is not a library pickup.";

                return RedirectToAction(nameof(Index));
            }

            if (delivery.BorrowRequest == null ||
                delivery.BorrowRequest.Status != "Approved")
            {
                TempData["Error"] =
                    "Only approved requests can be confirmed for pickup.";

                return RedirectToAction(nameof(Index));
            }

            if (delivery.DeliveryStatus != "Pending")
            {
                TempData["Error"] =
                    "This pickup has already been processed.";

                return RedirectToAction(nameof(Index));
            }

            delivery.DeliveryStatus = "Delivered";
            delivery.PickedUpAt = DateTime.Now;
            delivery.DeliveredAt = DateTime.Now;

            delivery.AdminRemark =
                string.IsNullOrWhiteSpace(adminRemark)
                    ? "Library pickup confirmed by administrator."
                    : adminRemark.Trim();

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Library pickup confirmed successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
