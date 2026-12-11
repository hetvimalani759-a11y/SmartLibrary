using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using SmartLibrary.Data;
using SmartLibrary.Models;

namespace SmartLibrary.Controllers
{
    public class ProfileController : Controller
    {
        private readonly LibraryDbContext _context;
        private readonly PasswordHasher<LibraryUser> _passwordHasher;

        public ProfileController(LibraryDbContext context)
        {
            _context = context;
            _passwordHasher = new PasswordHasher<LibraryUser>();
        }


        // =========================================================
        // GET: /Profile
        // My Profile
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = GetLoggedInUserId();

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var user = await _context.LibraryUsers
                .AsNoTracking()
                .FirstOrDefaultAsync(u =>
                    u.Id == userId.Value &&
                    u.IsActive);

            if (user == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login", "Account");
            }

            return View(user);
        }


        // =========================================================
        // GET: /Profile/Edit
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var userId = GetLoggedInUserId();

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var user = await _context.LibraryUsers
                .FirstOrDefaultAsync(u =>
                    u.Id == userId.Value &&
                    u.IsActive);

            if (user == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login", "Account");
            }

            return View(user);
        }


        // =========================================================
        // POST: /Profile/Edit
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(LibraryUser model)
        {
            var userId = GetLoggedInUserId();

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var user = await _context.LibraryUsers
                .FirstOrDefaultAsync(u =>
                    u.Id == userId.Value &&
                    u.IsActive);

            if (user == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login", "Account");
            }

            // Remove fields that should not be edited from this form
            ModelState.Remove(nameof(LibraryUser.PasswordHash));
            ModelState.Remove(nameof(LibraryUser.CreatedAt));
            ModelState.Remove(nameof(LibraryUser.IsActive));
            ModelState.Remove(nameof(LibraryUser.Username));

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Check duplicate email
            var emailExists = await _context.LibraryUsers
                .AnyAsync(u =>
                    u.Id != user.Id &&
                    u.Email == model.Email);

            if (emailExists)
            {
                ModelState.AddModelError(
                    nameof(LibraryUser.Email),
                    "This email is already registered.");

                return View(model);
            }

            // Check duplicate username
            var usernameExists = await _context.LibraryUsers
                .AnyAsync(u =>
                    u.Id != user.Id &&
                    u.Username == model.Username);

            if (usernameExists)
            {
                ModelState.AddModelError(
                    nameof(LibraryUser.Username),
                    "This username is already taken.");

                return View(model);
            }

            // Update allowed fields
            user.FullName = model.FullName;
            user.Email = model.Email;
            user.Phone = model.Phone;

            await _context.SaveChangesAsync();

            // Update session information
            HttpContext.Session.SetString(
                "UserName",
                user.FullName);

            HttpContext.Session.SetString(
                "UserEmail",
                user.Email);

            TempData["Success"] = "Profile updated successfully!";

            return RedirectToAction(nameof(Index));
        }


        // =========================================================
        // GET: /Profile/ChangePassword
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> ChangePassword()
        {
            var userId = GetLoggedInUserId();

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var user = await _context.LibraryUsers
                .AsNoTracking()
                .FirstOrDefaultAsync(u =>
                    u.Id == userId.Value &&
                    u.IsActive);

            if (user == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login", "Account");
            }

            return View();
        }


        // =========================================================
        // POST: /Profile/ChangePassword
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(
            string currentPassword,
            string newPassword,
            string confirmPassword)
        {
            var userId = GetLoggedInUserId();

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var user = await _context.LibraryUsers
                .FirstOrDefaultAsync(u =>
                    u.Id == userId.Value &&
                    u.IsActive);

            if (user == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login", "Account");
            }


            // Current password required
            if (string.IsNullOrWhiteSpace(currentPassword))
            {
                ModelState.AddModelError(
                    "currentPassword",
                    "Please enter your current password.");
            }


            // New password required
            if (string.IsNullOrWhiteSpace(newPassword))
            {
                ModelState.AddModelError(
                    "newPassword",
                    "Please enter a new password.");
            }
            else if (newPassword.Length < 6)
            {
                ModelState.AddModelError(
                    "newPassword",
                    "New password must be at least 6 characters.");
            }


            // Confirm password
            if (string.IsNullOrWhiteSpace(confirmPassword))
            {
                ModelState.AddModelError(
                    "confirmPassword",
                    "Please confirm your new password.");
            }
            else if (newPassword != confirmPassword)
            {
                ModelState.AddModelError(
                    "confirmPassword",
                    "Passwords do not match.");
            }


            if (!ModelState.IsValid)
            {
                return View();
            }


            // Verify current password
            var passwordResult =
                _passwordHasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    currentPassword);

            if (passwordResult ==
                PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(
                    "currentPassword",
                    "Current password is incorrect.");

                return View();
            }


            // Hash new password
            user.PasswordHash =
                _passwordHasher.HashPassword(
                    user,
                    newPassword);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Password changed successfully!";

            return RedirectToAction(nameof(Index));
        }


        // =========================================================
        // Helper
        // =========================================================
        private int? GetLoggedInUserId()
        {
            return HttpContext.Session.GetInt32("UserId");
        }
    }
}