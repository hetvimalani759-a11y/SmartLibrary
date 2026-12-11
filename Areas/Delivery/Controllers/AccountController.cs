using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;
using SmartLibrary.Models;

namespace SmartLibrary.Areas.Delivery.Controllers
{
    [Area("Delivery")]
    public class AccountController : Controller
    {
        private readonly LibraryDbContext _context;
        private readonly PasswordHasher<DeliveryPerson> _passwordHasher;

    public AccountController(LibraryDbContext context)
        {
            _context = context;
            _passwordHasher = new PasswordHasher<DeliveryPerson>();
        }

        // GET: /Delivery/Account/Login
        [HttpGet]
        public IActionResult Login()
        {
            if (HttpContext.Session.GetInt32("DeliveryPersonId").HasValue)
            {
                return RedirectToAction(
                    "Index",
                    "Dashboard",
                    new { area = "Delivery" });
            }

            return View();
        }

        // POST: /Delivery/Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            string email,
            string password)
        {
            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Please enter your email and password.";
                return View();
            }

            email = email.Trim();

            var deliveryPerson = await _context.DeliveryPeople
                .FirstOrDefaultAsync(d => d.Email == email);

            if (deliveryPerson == null || !deliveryPerson.IsActive)
            {
                ViewBag.Error = "Invalid email or password.";
                return View();
            }

            var result = _passwordHasher.VerifyHashedPassword(
                deliveryPerson,
                deliveryPerson.PasswordHash,
                password);

            if (result == PasswordVerificationResult.Failed)
            {
                ViewBag.Error = "Invalid email or password.";
                return View();
            }

            // Keep Delivery Person session separate from User/Admin sessions.
            HttpContext.Session.Remove("UserId");
            HttpContext.Session.Remove("UserName");
            HttpContext.Session.Remove("IsAdmin");

            HttpContext.Session.SetInt32(
                "DeliveryPersonId",
                deliveryPerson.DeliveryPersonId);

            HttpContext.Session.SetString(
                "DeliveryPersonName",
                deliveryPerson.FullName);

            return RedirectToAction(
                "Index",
                "Dashboard",
                new { area = "Delivery" });
        }

        // POST: /Delivery/Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            HttpContext.Session.Remove("DeliveryPersonId");
            HttpContext.Session.Remove("DeliveryPersonName");

            return RedirectToAction(
                nameof(Login),
                "Account",
                new { area = "Delivery" });
        }
    }


}
