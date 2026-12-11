
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;
using SmartLibrary.Filters;
using SmartLibrary.Models;

namespace SmartLibrary.Areas.Admin.Controllers
{
    [Area("Admin")]
    [ServiceFilter(typeof(AdminAuthorizeFilter))]
    public class MemberController : Controller
    {
        private readonly LibraryDbContext _context;

        public MemberController(LibraryDbContext context)
        {
            _context = context;
        }

        // =========================
        // MEMBER LIST
        // =========================
        [HttpGet]
        public IActionResult Index()
        {
            var members = _context.LibraryUsers
                .OrderBy(u => u.FullName)
                .ToList();

            return View(members);
        }

        // =========================
        // CREATE - GET
        // =========================
        [HttpGet]
        public IActionResult Create()
        {
            return View(new LibraryUser
            {
                IsActive = true,
                CreatedAt = DateTime.Now
            });
        }

        // =========================
        // CREATE - POST
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(LibraryUser member)
        {
            try
            {
                member.FullName = member.FullName?.Trim() ?? "";
                member.Username = member.Username?.Trim() ?? "";
                member.Email = member.Email?.Trim() ?? "";
                member.Phone = member.Phone?.Trim() ?? "";

                // Password is required while creating a member.
                // PasswordHash must be populated by your registration/create form.

                if (!ModelState.IsValid)
                {
                    TempData["Error"] =
                        "Please correct the validation errors.";

                    return View(member);
                }

                // Check duplicate username
                bool usernameExists = _context.LibraryUsers.Any(u =>
                    u.Username.ToLower() == member.Username.ToLower());

                if (usernameExists)
                {
                    ModelState.AddModelError(
                        nameof(member.Username),
                        "This username already exists.");

                    return View(member);
                }

                // Check duplicate email
                bool emailExists = _context.LibraryUsers.Any(u =>
                    u.Email.ToLower() == member.Email.ToLower());

                if (emailExists)
                {
                    ModelState.AddModelError(
                        nameof(member.Email),
                        "This email already exists.");

                    return View(member);
                }

                member.CreatedAt = DateTime.Now;
                member.IsActive = true;

                _context.LibraryUsers.Add(member);

                int result = _context.SaveChanges();

                if (result > 0)
                {
                    TempData["Success"] =
                        "Member added successfully.";
                }
                else
                {
                    TempData["Error"] =
                        "Member was not saved.";
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(
                    "",
                    "Unable to create member. " + ex.Message);

                return View(member);
            }
        }

        // =========================
        // EDIT - GET
        // =========================
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var member = _context.LibraryUsers
                .FirstOrDefault(u => u.Id == id);

            if (member == null)
            {
                TempData["Error"] = "Member not found.";
                return RedirectToAction(nameof(Index));
            }

            // Existing values and IsActive are passed to the Edit view.
            return View(member);
        }

        // =========================
        // EDIT - POST
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(
            int Id,
            string FullName,
            string Username,
            string Email,
            string Phone,
            bool IsActive)
        {
            FullName = FullName?.Trim() ?? string.Empty;
            Username = Username?.Trim() ?? string.Empty;
            Email = Email?.Trim() ?? string.Empty;
            Phone = Phone?.Trim() ?? string.Empty;

            // =========================
            // FIND MEMBER
            // =========================
            var existingMember = _context.LibraryUsers
                .FirstOrDefault(u => u.Id == Id);

            if (existingMember == null)
            {
                TempData["Error"] = "Member not found.";
                return RedirectToAction(nameof(Index));
            }

            // =========================
            // VALIDATION
            // =========================
            if (string.IsNullOrWhiteSpace(FullName))
            {
                ModelState.AddModelError(
                    nameof(FullName),
                    "Please enter full name.");
            }
            else if (FullName.Length < 2 || FullName.Length > 100)
            {
                ModelState.AddModelError(
                    nameof(FullName),
                    "Full name must be between 2 and 100 characters.");
            }
            else if (!System.Text.RegularExpressions.Regex.IsMatch(
                         FullName, @"^[A-Za-z ]+$"))
            {
                ModelState.AddModelError(
                    nameof(FullName),
                    "Name can contain only English letters and spaces.");
            }

            if (string.IsNullOrWhiteSpace(Username))
            {
                ModelState.AddModelError(
                    nameof(Username),
                    "Please enter username.");
            }
            else if (Username.Length < 4 || Username.Length > 50)
            {
                ModelState.AddModelError(
                    nameof(Username),
                    "Username must be between 4 and 50 characters.");
            }
            else if (!System.Text.RegularExpressions.Regex.IsMatch(
                         Username, @"^[a-zA-Z0-9_]+$"))
            {
                ModelState.AddModelError(
                    nameof(Username),
                    "Username can contain only letters, numbers and underscore.");
            }

            if (string.IsNullOrWhiteSpace(Email))
            {
                ModelState.AddModelError(
                    nameof(Email),
                    "Please enter email.");
            }
            else if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute()
                         .IsValid(Email))
            {
                ModelState.AddModelError(
                    nameof(Email),
                    "Please enter a valid email address.");
            }
            else if (Email.Length > 150)
            {
                ModelState.AddModelError(
                    nameof(Email),
                    "Email cannot exceed 150 characters.");
            }

            if (string.IsNullOrWhiteSpace(Phone))
            {
                ModelState.AddModelError(
                    nameof(Phone),
                    "Please enter mobile number.");
            }
            else if (!System.Text.RegularExpressions.Regex.IsMatch(
                         Phone, @"^[0-9]{10}$"))
            {
                ModelState.AddModelError(
                    nameof(Phone),
                    "Mobile number must be exactly 10 digits.");
            }

            // =========================
            // DUPLICATE USERNAME CHECK
            // =========================
            bool duplicateUsername = _context.LibraryUsers.Any(u =>
                u.Id != Id &&
                u.Username.ToLower() == Username.ToLower());

            if (duplicateUsername)
            {
                ModelState.AddModelError(
                    nameof(Username),
                    "Another member already uses this username.");
            }

            // =========================
            // DUPLICATE EMAIL CHECK
            // =========================
            bool duplicateEmail = _context.LibraryUsers.Any(u =>
                u.Id != Id &&
                u.Email.ToLower() == Email.ToLower());

            if (duplicateEmail)
            {
                ModelState.AddModelError(
                    nameof(Email),
                    "Another member already uses this email.");
            }

            // =========================
            // VALIDATION FAILED
            // =========================
            if (!ModelState.IsValid)
            {
                var model = new LibraryUser
                {
                    Id = Id,
                    FullName = FullName,
                    Username = Username,
                    Email = Email,
                    Phone = Phone,
                    IsActive = IsActive,
                    CreatedAt = existingMember.CreatedAt,
                    PasswordHash = existingMember.PasswordHash
                };

                return View(model);
            }

            // =========================
            // UPDATE MEMBER
            // =========================
            try
            {
                existingMember.FullName = FullName;
                existingMember.Username = Username;
                existingMember.Email = Email;
                existingMember.Phone = Phone;
                existingMember.IsActive = IsActive;

                // Keep the existing password and creation date unchanged.
                _context.SaveChanges();

                TempData["Success"] =
                    "Member updated successfully.";

                // Open Details after saving, like AuthorController.
                return RedirectToAction(
                    nameof(Details),
                    new { id = existingMember.Id });
            }
            catch (Exception ex)
            {
                var model = new LibraryUser
                {
                    Id = Id,
                    FullName = FullName,
                    Username = Username,
                    Email = Email,
                    Phone = Phone,
                    IsActive = IsActive,
                    CreatedAt = existingMember.CreatedAt,
                    PasswordHash = existingMember.PasswordHash
                };

                ModelState.AddModelError(
                    "",
                    "Unable to update member. " + ex.Message);

                return View(model);
            }
        }

        // =========================
        // DETAILS
        // =========================
        [HttpGet]
        public IActionResult Details(int id)
        {
            var member = _context.LibraryUsers
                .FirstOrDefault(u => u.Id == id);

            if (member == null)
            {
                TempData["Error"] = "Member not found.";
                return RedirectToAction(nameof(Index));
            }

            return View(member);
        }

        // =========================
        // DELETE - SOFT DELETE
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var member = _context.LibraryUsers
                .FirstOrDefault(u => u.Id == id);

            if (member == null)
            {
                TempData["Error"] = "Member not found.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                // Do not deactivate a member who still has an issued book.
                bool hasActiveIssues = _context.Issues.Any(i =>
                    i.LibraryUserId == id &&
                    i.ReturnDate == null &&
                    i.Status == "Issued");

                if (hasActiveIssues)
                {
                    TempData["Error"] =
                        "This member has issued books. Please return them before deactivating the member.";

                    return RedirectToAction(nameof(Index));
                }

                member.IsActive = false;

                _context.SaveChanges();

                TempData["Success"] =
                    "Member deactivated successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] =
                    "Unable to deactivate member. " + ex.Message;

                return RedirectToAction(nameof(Index));
            }
        }
    }
}
