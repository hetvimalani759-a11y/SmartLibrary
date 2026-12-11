
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;
using SmartLibrary.Filters;
using SmartLibrary.Models;
using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SmartLibrary.Areas.Admin.Controllers
{
    [Area("Admin")]
    [ServiceFilter(typeof(AdminAuthorizeFilter))]
    public class DeliveryPersonController : Controller
    {
        private readonly LibraryDbContext _context;
        private readonly PasswordHasher<DeliveryPerson> _passwordHasher;

        public DeliveryPersonController(
            LibraryDbContext context,
            PasswordHasher<DeliveryPerson> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var deliveryPersons = await _context.DeliveryPeople
                .AsNoTracking()
                .OrderByDescending(d => d.CreatedAt)
                .ToListAsync();

            return View(deliveryPersons);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            string? fullName,
            string? email,
            string? phone,
            string? password,
            string? confirmPassword)
        {
            fullName = (fullName ?? string.Empty).Trim();
            email = (email ?? string.Empty).Trim().ToLowerInvariant();
            phone = (phone ?? string.Empty).Trim();
            password ??= string.Empty;
            confirmPassword ??= string.Empty;

            if (string.IsNullOrWhiteSpace(fullName))
            {
                ViewBag.Error = "Full name is required.";
                return View();
            }

            if (fullName.Length < 2 ||
                fullName.Length > 100 ||
                !Regex.IsMatch(fullName, @"^[A-Za-z ]+$"))
            {
                ViewBag.Error =
                    "Full name must contain only English letters and spaces and be between 2 and 100 characters.";
                return View();
            }

            if (string.IsNullOrWhiteSpace(email) ||
                email.Length > 150 ||
                !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                ViewBag.Error = "Please enter a valid email address.";
                return View();
            }

            if (string.IsNullOrWhiteSpace(phone) ||
                phone.Length < 7 ||
                phone.Length > 20 ||
                !Regex.IsMatch(phone, @"^[0-9+\-\s()]+$") ||
                !Regex.IsMatch(phone, @"[0-9]{7,}"))
            {
                ViewBag.Error =
                    "Enter a valid phone number containing at least 7 digits.";
                return View();
            }

            if (password.Length < 8 || password.Length > 100)
            {
                ViewBag.Error =
                    "Password must be between 8 and 100 characters.";
                return View();
            }

            if (password != confirmPassword)
            {
                ViewBag.Error =
                    "Password and confirm password do not match.";
                return View();
            }

            bool emailExists = await _context.DeliveryPeople
                .AnyAsync(d => d.Email.ToLower() == email);

            if (emailExists)
            {
                ViewBag.Error =
                    "A delivery person with this email already exists.";
                return View();
            }

            var deliveryPerson = new DeliveryPerson
            {
                FullName = fullName,
                Email = email,
                Phone = phone,
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            deliveryPerson.PasswordHash =
                _passwordHasher.HashPassword(deliveryPerson, password);

            _context.DeliveryPeople.Add(deliveryPerson);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                _context.Entry(deliveryPerson).State = EntityState.Detached;

                bool duplicateEmail = await _context.DeliveryPeople
                    .AnyAsync(d => d.Email.ToLower() == email);

                ViewBag.Error = duplicateEmail
                    ? "A delivery person with this email already exists."
                    : "Unable to create the delivery person. Please try again.";

                return View();
            }

            TempData["Success"] =
                "Delivery person created successfully.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            if (id <= 0)
            {
                TempData["Error"] = "Invalid delivery person ID.";
                return RedirectToAction(nameof(Index));
            }

            var deliveryPerson = await _context.DeliveryPeople
                .FirstOrDefaultAsync(d => d.DeliveryPersonId == id);

            if (deliveryPerson == null)
            {
                TempData["Error"] = "Delivery person not found.";
                return RedirectToAction(nameof(Index));
            }

            deliveryPerson.IsActive = !deliveryPerson.IsActive;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "Unable to update delivery person status.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = deliveryPerson.IsActive
                ? "Delivery person activated successfully."
                : "Delivery person deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
