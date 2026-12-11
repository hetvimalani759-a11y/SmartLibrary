using Microsoft.AspNetCore.Mvc;
using SmartLibrary.Filters;

namespace SmartLibrary.Areas.Admin.Controllers
{
    [Area("Admin")]
    [ServiceFilter(typeof(AdminAuthorizeFilter))]
    public class SettingsController : Controller
    {
        [HttpGet]
        public IActionResult Index()
        {
            var model = new SettingsViewModel
            {
                LibraryName = "SmartLibrary",
                LibraryEmail = "",
                LibraryPhone = "",
                IssuePeriod = 14,
                MaxBooksPerMember = 5,
                AllowRenewal = true,
                EnableNotifications = true
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(SettingsViewModel model)
        {
            model.LibraryName = model.LibraryName?.Trim() ?? "";
            model.LibraryEmail = model.LibraryEmail?.Trim() ?? "";
            model.LibraryPhone = model.LibraryPhone?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(model.LibraryName))
            {
                ModelState.AddModelError(
                    nameof(model.LibraryName),
                    "Library name is required."
                );
            }

            if (string.IsNullOrWhiteSpace(model.LibraryEmail))
            {
                ModelState.AddModelError(
                    nameof(model.LibraryEmail),
                    "Library email is required."
                );
            }
            else if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute()
                         .IsValid(model.LibraryEmail))
            {
                ModelState.AddModelError(
                    nameof(model.LibraryEmail),
                    "Please enter a valid email address."
                );
            }

            if (string.IsNullOrWhiteSpace(model.LibraryPhone))
            {
                ModelState.AddModelError(
                    nameof(model.LibraryPhone),
                    "Library phone number is required."
                );
            }
            else if (!System.Text.RegularExpressions.Regex.IsMatch(
                         model.LibraryPhone,
                         @"^\d{10}$"))
            {
                ModelState.AddModelError(
                    nameof(model.LibraryPhone),
                    "Phone number must contain exactly 10 digits."
                );
            }

            if (model.IssuePeriod < 1 || model.IssuePeriod > 365)
            {
                ModelState.AddModelError(
                    nameof(model.IssuePeriod),
                    "Issue period must be between 1 and 365 days."
                );
            }

            if (model.MaxBooksPerMember < 1 ||
                model.MaxBooksPerMember > 100)
            {
                ModelState.AddModelError(
                    nameof(model.MaxBooksPerMember),
                    "Maximum books must be between 1 and 100."
                );
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            TempData["Success"] =
                "Settings saved successfully.";

            return RedirectToAction(nameof(Index));
        }
    }

    public class SettingsViewModel
    {
        public string LibraryName { get; set; } = "";

        public string LibraryEmail { get; set; } = "";

        public string LibraryPhone { get; set; } = "";

        public int IssuePeriod { get; set; }

        public int MaxBooksPerMember { get; set; }

        public bool AllowRenewal { get; set; }

        public bool EnableNotifications { get; set; }
    }
}