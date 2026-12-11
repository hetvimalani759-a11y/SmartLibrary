
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;
using SmartLibrary.Filters;
using SmartLibrary.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SmartLibrary.Areas.Admin.Controllers
{
    [Area("Admin")]
    [ServiceFilter(typeof(AdminAuthorizeFilter))]
    public class DeliveryAreaController : Controller
    {
        private readonly LibraryDbContext _context;

        public DeliveryAreaController(LibraryDbContext context)
        {
            _context = context;
        }

        // GET: Admin/DeliveryArea
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var areas = await _context.DeliveryAreas
                .AsNoTracking()
                .OrderBy(a => a.AreaName)
                .ToListAsync();

            return View(areas);
        }

        // GET: Admin/DeliveryArea/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // POST: Admin/DeliveryArea/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            string? areaName,
            decimal? deliveryCharge)
        {
            areaName = (areaName ?? string.Empty).Trim();

            ViewBag.AreaName = areaName;
            ViewBag.DeliveryCharge = deliveryCharge;

            if (string.IsNullOrWhiteSpace(areaName))
            {
                ViewBag.Error = "Area name is required.";
                return View();
            }

            if (areaName.Length < 2 || areaName.Length > 100)
            {
                ViewBag.Error =
                    "Area name must be between 2 and 100 characters.";
                return View();
            }

            if (!deliveryCharge.HasValue)
            {
                ViewBag.Error = "Delivery charge is required.";
                return View();
            }

            decimal charge = deliveryCharge.Value;

            if (charge < 0 || charge > 100000)
            {
                ViewBag.Error =
                    "Delivery charge must be between ₹0 and ₹1,00,000.";
                return View();
            }

            if (decimal.Round(charge, 2) != charge)
            {
                ViewBag.Error =
                    "Delivery charge can have a maximum of 2 decimal places.";
                return View();
            }

            bool areaExists = await _context.DeliveryAreas
                .AnyAsync(a => a.AreaName.ToLower() == areaName.ToLower());

            if (areaExists)
            {
                ViewBag.Error =
                    "This delivery area already exists. Please use a different name.";
                return View();
            }

            var area = new DeliveryArea
            {
                AreaName = areaName,
                DeliveryCharge = charge,
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            _context.DeliveryAreas.Add(area);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                _context.Entry(area).State = EntityState.Detached;

                ViewBag.Error =
                    "Unable to save the delivery area. Please try again.";

                return View();
            }

            TempData["Success"] = "Delivery area added successfully.";

            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/DeliveryArea/ToggleStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus([FromForm] int id)
        {
            if (id <= 0)
            {
                TempData["Error"] = "Invalid delivery area.";
                return RedirectToAction(nameof(Index));
            }

            var area = await _context.DeliveryAreas
                .FirstOrDefaultAsync(a => a.DeliveryAreaId == id);

            if (area == null)
            {
                TempData["Error"] = "Delivery area not found.";
                return RedirectToAction(nameof(Index));
            }

            area.IsActive = !area.IsActive;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] =
                    "Unable to update the delivery area's status.";

                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = area.IsActive
                ? "Delivery area activated successfully."
                : "Delivery area deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
