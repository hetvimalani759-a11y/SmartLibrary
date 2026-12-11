
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;
using SmartLibrary.Models;
using SmartLibrary.Services;

namespace SmartLibrary.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AccountController : Controller
    {
        private readonly LibraryDbContext _context;
        private readonly PasswordHasher<LibraryUser> _passwordHasher;
        private readonly IConfiguration _config;
        private readonly IDataProtector _protector;
        private readonly IEmailService _emailService;

        private const string OtpEmailKey = "AdminForgotOtpEmail";
        private const string OtpHashKey = "AdminForgotOtpHash";
        private const string OtpExpiryKey = "AdminForgotOtpExpiry";
        private const string OtpAttemptsKey = "AdminForgotOtpAttempts";
        private const string OtpVerifiedKey = "AdminForgotOtpVerified";
        private const string OtpVerifiedEmailKey = "AdminForgotOtpVerifiedEmail";

        public AccountController(
            LibraryDbContext context,
            PasswordHasher<LibraryUser> passwordHasher,
            IConfiguration config,
            IDataProtectionProvider dataProtection,
            IEmailService emailService)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _config = config;
            _protector = dataProtection.CreateProtector("SmartLibrary.AuthCookie");
            _emailService = emailService;
        }

        // ---------------- REGISTER ----------------

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            string name,
            string email,
            string password,
            string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Please fill all required fields.";
                return View();
            }

            if (password != confirmPassword)
            {
                ViewBag.Error = "Passwords do not match.";
                return View();
            }

            email = email.Trim();

            bool exists = await _context.LibraryUsers
                .AnyAsync(u => u.Email == email);

            if (exists)
            {
                ViewBag.Error = "Email is already registered.";
                return View();
            }

            var user = new LibraryUser
            {
                FullName = name.Trim(),
                Email = email,
                Phone = "",
                Username = email,
                PasswordHash = ""
            };

            user.PasswordHash = _passwordHasher.HashPassword(user, password);

            _context.LibraryUsers.Add(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Registration successful. Please login.";

            return RedirectToAction(nameof(Login));
        }

        // ---------------- LOGIN - GET ----------------

        [HttpGet]
        public async Task<IActionResult> Login()
        {
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("UserId")) &&
                Request.Cookies.TryGetValue("SmartLibAuth", out string? cookieValue))
            {
                try
                {
                    string userId = _protector.Unprotect(cookieValue);

                    if (int.TryParse(userId, out int id))
                    {
                        var user = await _context.LibraryUsers
                            .FirstOrDefaultAsync(u => u.Id == id);

                        if (user != null && IsUserActive(user))
                        {
                            SetUserSession(user);
                            SetAdminSession(user.Email);

                            return RedirectAfterLogin(user.Email);
                        }
                    }

                    Response.Cookies.Delete("SmartLibAuth");
                }
                catch
                {
                    Response.Cookies.Delete("SmartLibAuth");
                }
            }

            return View();
        }

        // ---------------- LOGIN - POST ----------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            string email,
            string password,
            bool remember = false)
        {
            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Please enter your email and password.";
                return View();
            }

            email = email.Trim();

            var user = await _context.LibraryUsers
                .FirstOrDefaultAsync(u => u.Email == email);

            if (user == null || !IsUserActive(user))
            {
                ViewBag.Error = "Invalid email or password.";
                return View();
            }

            if (string.IsNullOrWhiteSpace(user.PasswordHash))
            {
                ViewBag.Error = "Invalid email or password.";
                return View();
            }

            PasswordVerificationResult result;

            try
            {
                result = _passwordHasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    password);
            }
            catch (FormatException)
            {
                ViewBag.Error = "Unable to verify the password. Please contact the administrator.";
                return View();
            }

            if (result == PasswordVerificationResult.Failed)
            {
                ViewBag.Error = "Invalid email or password.";
                return View();
            }

            SetUserSession(user);
            SetAdminSession(user.Email);

            if (remember)
            {
                var protectedUserId = _protector.Protect(user.Id.ToString());

                Response.Cookies.Append(
                    "SmartLibAuth",
                    protectedUserId,
                    new CookieOptions
                    {
                        HttpOnly = true,
                        Secure = true,
                        SameSite = SameSiteMode.Lax,
                        Expires = DateTimeOffset.UtcNow.AddDays(30),
                        IsEssential = true
                    });
            }
            else
            {
                Response.Cookies.Delete("SmartLibAuth");
            }

            return RedirectAfterLogin(user.Email);
        }

        // ---------------- FORGOT PASSWORD - GET ----------------

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            ClearForgotPasswordSession();
            return View();
        }

        // ---------------- FORGOT PASSWORD - POST ----------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            ClearForgotPasswordSession();

            if (string.IsNullOrWhiteSpace(email))
            {
                ViewBag.Error = "Please enter your email address.";
                return View();
            }

            email = email.Trim();

            if (!IsConfiguredAdmin(email))
            {
                ViewBag.Error = "If this email belongs to an eligible admin account, an OTP can be sent.";
                return View();
            }

            var user = await _context.LibraryUsers
                .FirstOrDefaultAsync(u => u.Email == email);

            if (user == null || !IsUserActive(user))
            {
                ViewBag.Message = "If this email belongs to an eligible admin account, an OTP can be sent.";
                return View();
            }

            string otp = RandomNumberGenerator
                .GetInt32(100000, 1000000)
                .ToString();

            HttpContext.Session.SetString(OtpEmailKey, email);
            HttpContext.Session.SetString(OtpHashKey, HashOtp(otp));

            HttpContext.Session.SetString(
                OtpExpiryKey,
                DateTimeOffset.UtcNow.AddMinutes(5).ToString("O"));

            HttpContext.Session.SetInt32(OtpAttemptsKey, 0);
            HttpContext.Session.Remove(OtpVerifiedKey);
            HttpContext.Session.Remove(OtpVerifiedEmailKey);

            try
            {
                await _emailService.SendOtpEmailAsync(email, otp);
            }
            catch
            {
                ClearForgotPasswordSession();

                ViewBag.Error = "Unable to send OTP right now. Please check email configuration and try again.";
                return View();
            }

            TempData["OtpMessage"] = "If this email belongs to an eligible admin account, an OTP has been sent.";

            return RedirectToAction(nameof(VerifyOtp));
        }

        // ---------------- VERIFY OTP - GET ----------------

        [HttpGet]
        public IActionResult VerifyOtp()
        {
            if (string.IsNullOrEmpty(HttpContext.Session.GetString(OtpEmailKey)))
            {
                TempData["Error"] = "Please request a new OTP.";
                return RedirectToAction(nameof(ForgotPassword));
            }

            return View();
        }

        // ---------------- VERIFY OTP - POST ----------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult VerifyOtp(string otp)
        {
            string? email = HttpContext.Session.GetString(OtpEmailKey);
            string? storedHash = HttpContext.Session.GetString(OtpHashKey);
            string? expiryValue = HttpContext.Session.GetString(OtpExpiryKey);

            if (string.IsNullOrEmpty(email) ||
                string.IsNullOrEmpty(storedHash) ||
                string.IsNullOrEmpty(expiryValue))
            {
                ClearForgotPasswordSession();

                ViewBag.Error = "OTP session expired. Please request a new OTP.";
                return View();
            }

            if (!DateTimeOffset.TryParse(expiryValue, out var expiry) ||
                DateTimeOffset.UtcNow >= expiry)
            {
                ClearForgotPasswordSession();

                ViewBag.Error = "OTP has expired. Please request a new OTP.";
                return View();
            }

            int attempts = HttpContext.Session.GetInt32(OtpAttemptsKey) ?? 0;

            if (attempts >= 5)
            {
                ClearForgotPasswordSession();

                ViewBag.Error = "Too many incorrect attempts. Please request a new OTP.";
                return View();
            }

            string submittedHash = HashOtp(otp?.Trim() ?? "");

            if (!CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(submittedHash),
                    Encoding.UTF8.GetBytes(storedHash)))
            {
                attempts++;

                HttpContext.Session.SetInt32(OtpAttemptsKey, attempts);

                ViewBag.Error = attempts >= 5
                    ? "Too many incorrect attempts. Please request a new OTP."
                    : $"Invalid OTP. Attempts remaining: {5 - attempts}.";

                if (attempts >= 5)
                {
                    ClearForgotPasswordSession();
                }

                return View();
            }

            HttpContext.Session.SetString(OtpVerifiedKey, "true");
            HttpContext.Session.SetString(OtpVerifiedEmailKey, email);

            HttpContext.Session.Remove(OtpHashKey);
            HttpContext.Session.Remove(OtpExpiryKey);
            HttpContext.Session.Remove(OtpAttemptsKey);

            return RedirectToAction(nameof(ResetPassword));
        }

        // ---------------- RESET PASSWORD - GET ----------------

        [HttpGet]
        public IActionResult ResetPassword()
        {
            if (!IsOtpVerified())
            {
                TempData["Error"] = "Please verify your OTP first.";
                return RedirectToAction(nameof(ForgotPassword));
            }

            return View();
        }

        // ---------------- RESET PASSWORD - POST ----------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(
            string newPassword,
            string confirmPassword)
        {
            if (!IsOtpVerified())
            {
                ClearForgotPasswordSession();

                TempData["Error"] = "Your reset session has expired. Please request a new OTP.";
                return RedirectToAction(nameof(ForgotPassword));
            }

            if (string.IsNullOrWhiteSpace(newPassword) ||
                string.IsNullOrWhiteSpace(confirmPassword))
            {
                ViewBag.Error = "Please enter and confirm your new password.";
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ViewBag.Error = "Passwords do not match.";
                return View();
            }

            if (newPassword.Length < 8)
            {
                ViewBag.Error = "Password must be at least 8 characters long.";
                return View();
            }

            string? email = HttpContext.Session.GetString(OtpVerifiedEmailKey);

            if (string.IsNullOrWhiteSpace(email) ||
                !string.Equals(
                    email,
                    HttpContext.Session.GetString(OtpEmailKey),
                    StringComparison.OrdinalIgnoreCase) ||
                !IsConfiguredAdmin(email))
            {
                ClearForgotPasswordSession();

                TempData["Error"] = "Your reset session is invalid. Please try again.";
                return RedirectToAction(nameof(ForgotPassword));
            }

            var user = await _context.LibraryUsers
                .FirstOrDefaultAsync(u => u.Email == email);

            if (user == null || !IsUserActive(user))
            {
                ClearForgotPasswordSession();

                TempData["Error"] = "Unable to reset this account. Please try again.";
                return RedirectToAction(nameof(ForgotPassword));
            }

            user.PasswordHash = _passwordHasher.HashPassword(user, newPassword);

            await _context.SaveChangesAsync();

            ClearForgotPasswordSession();

            Response.Cookies.Delete("SmartLibAuth");

            TempData["Success"] = "Password reset successfully. Please login with your new password.";

            return RedirectToAction(nameof(Login));
        }

        // ---------------- PROFILE - GET ----------------

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            string? userId = HttpContext.Session.GetString("UserId");

            if (string.IsNullOrEmpty(userId) ||
                !int.TryParse(userId, out int id))
            {
                return RedirectToAction(nameof(Login));
            }

            var user = await _context.LibraryUsers.FindAsync(id);

            if (user == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction(nameof(Login));
            }

            return View(user);
        }

        // ---------------- EDIT PROFILE - GET ----------------

        [HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            string? userId = HttpContext.Session.GetString("UserId");

            if (string.IsNullOrEmpty(userId) ||
                !int.TryParse(userId, out int id))
            {
                return RedirectToAction(nameof(Login));
            }

            var user = await _context.LibraryUsers.FindAsync(id);

            if (user == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction(nameof(Login));
            }

            return View(user);
        }

        // ---------------- EDIT PROFILE - POST ----------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(LibraryUser model)
        {
            string? userId = HttpContext.Session.GetString("UserId");

            if (string.IsNullOrEmpty(userId) ||
                !int.TryParse(userId, out int id))
            {
                return RedirectToAction(nameof(Login));
            }

            var user = await _context.LibraryUsers.FindAsync(id);

            if (user == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction(nameof(Login));
            }

            if (string.IsNullOrWhiteSpace(model.FullName))
            {
                ModelState.AddModelError(nameof(model.FullName), "Name is required.");
                return View(user);
            }

            user.FullName = model.FullName.Trim();

            await _context.SaveChangesAsync();

            TempData["Success"] = "Profile updated successfully.";

            return RedirectToAction(nameof(Profile));
        }

        // ---------------- CHANGE PASSWORD - GET ----------------

        [HttpGet]
        public IActionResult ChangePassword()
        {
            string? userId = HttpContext.Session.GetString("UserId");

            if (string.IsNullOrWhiteSpace(userId))
            {
                return RedirectToAction(nameof(Login));
            }

            return View(new ChangePasswordViewModel());
        }

        // ---------------- CHANGE PASSWORD - POST ----------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            string? userId = HttpContext.Session.GetString("UserId");

            if (string.IsNullOrWhiteSpace(userId) ||
                !int.TryParse(userId, out int id))
            {
                return RedirectToAction(nameof(Login));
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (string.IsNullOrWhiteSpace(model.CurrentPassword))
            {
                ModelState.AddModelError(
                    nameof(model.CurrentPassword),
                    "Please enter your current password.");

                return View(model);
            }

            if (string.IsNullOrWhiteSpace(model.NewPassword) ||
                model.NewPassword.Length < 8)
            {
                ModelState.AddModelError(
                    nameof(model.NewPassword),
                    "New password must be at least 8 characters long.");

                return View(model);
            }

            if (string.IsNullOrWhiteSpace(model.ConfirmPassword))
            {
                ModelState.AddModelError(
                    nameof(model.ConfirmPassword),
                    "Please confirm your new password.");

                return View(model);
            }

            if (model.NewPassword != model.ConfirmPassword)
            {
                ModelState.AddModelError(
                    nameof(model.ConfirmPassword),
                    "New passwords do not match.");

                return View(model);
            }

            var user = await _context.LibraryUsers.FindAsync(id);

            if (user == null || !IsUserActive(user))
            {
                HttpContext.Session.Clear();
                Response.Cookies.Delete("SmartLibAuth");

                return RedirectToAction(nameof(Login));
            }

            if (string.IsNullOrWhiteSpace(user.PasswordHash))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Your current password cannot be verified. Please contact the administrator.");

                return View(model);
            }

            PasswordVerificationResult result;

            try
            {
                result = _passwordHasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    model.CurrentPassword);
            }
            catch (FormatException)
            {
                ModelState.AddModelError(
                    nameof(model.CurrentPassword),
                    "Unable to verify the current password. Please contact the administrator.");

                return View(model);
            }

            if (result == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(
                    nameof(model.CurrentPassword),
                    "Current password is incorrect.");

                return View(model);
            }

            user.PasswordHash = _passwordHasher.HashPassword(
                user,
                model.NewPassword);

            await _context.SaveChangesAsync();

            Response.Cookies.Delete("SmartLibAuth");

            TempData["Success"] = "Password changed successfully. Please log in again.";

            HttpContext.Session.Clear();

            return RedirectToAction(nameof(Login));
        }

        // ---------------- LOGOUT ----------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            Response.Cookies.Delete("SmartLibAuth");

            return RedirectToAction(nameof(Login));
        }

        // ---------------- PRIVATE HELPERS ----------------

        private bool IsConfiguredAdmin(string email)
        {
            var adminEmails = _config.GetSection("AdminEmails").Get<string[]>()
                              ?? Array.Empty<string>();

            return adminEmails.Any(adminEmail =>
                string.Equals(
                    adminEmail?.Trim(),
                    email.Trim(),
                    StringComparison.OrdinalIgnoreCase));
        }

        private bool IsUserActive(LibraryUser user)
        {
            return user.IsActive;
        }

        private void SetUserSession(LibraryUser user)
        {
            HttpContext.Session.SetString("UserId", user.Id.ToString());
            HttpContext.Session.SetString("UserName", user.FullName ?? string.Empty);
        }

        private void SetAdminSession(string email)
        {
            HttpContext.Session.SetString(
                "IsAdmin",
                IsConfiguredAdmin(email) ? "true" : "false");
        }

        private IActionResult RedirectAfterLogin(string email)
        {
            if (IsConfiguredAdmin(email))
            {
                return RedirectToAction(
                    "Index",
                    "Dashboard",
                    new { area = "Admin" });
            }

            return RedirectToAction(
                "Index",
                "Home",
                new { area = "" });
        }

        private string HashOtp(string otp)
        {
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(otp));
            return Convert.ToHexString(hash);
        }

        private bool IsOtpVerified()
        {
            return HttpContext.Session.GetString(OtpVerifiedKey) == "true" &&
                   !string.IsNullOrWhiteSpace(
                       HttpContext.Session.GetString(OtpVerifiedEmailKey));
        }

        private void ClearForgotPasswordSession()
        {
            HttpContext.Session.Remove(OtpEmailKey);
            HttpContext.Session.Remove(OtpHashKey);
            HttpContext.Session.Remove(OtpExpiryKey);
            HttpContext.Session.Remove(OtpAttemptsKey);
            HttpContext.Session.Remove(OtpVerifiedKey);
            HttpContext.Session.Remove(OtpVerifiedEmailKey);
        }
    }
}
