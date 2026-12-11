using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;
using SmartLibrary.Models;
using SmartLibrary.Services;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

namespace SmartLibrary.Controllers
{
    public class AccountController : Controller
    {
        private readonly LibraryDbContext _context;
        private readonly PasswordHasher<LibraryUser> _passwordHasher;
        private readonly IEmailService _emailService;
        private readonly IDataProtector _protector;
        private readonly ILogger<AccountController> _logger;
        private const string ForgotOtpEmailKey = "UserForgotOtpEmail";
        private const string ForgotOtpHashKey = "UserForgotOtpHash";
        private const string ForgotOtpExpiryKey = "UserForgotOtpExpiry";
        private const string ForgotOtpAttemptsKey = "UserForgotOtpAttempts";
        private const string ForgotOtpVerifiedKey = "UserForgotOtpVerified";

        public AccountController(
            LibraryDbContext context,
            IEmailService emailService,
            IDataProtectionProvider dataProtection,
            ILogger<AccountController> logger)
        {
            _context = context;
            _passwordHasher = new PasswordHasher<LibraryUser>();
            _emailService = emailService;
            _protector = dataProtection.CreateProtector("SmartLibrary.PendingRegistration");
            _logger = logger;
        }


        // =====================================================
        // USER LOGIN - GET
        // =====================================================

        [HttpGet]
        public IActionResult Login()
        {
            // Already logged in
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId.HasValue)
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }


        // =====================================================
        // USER LOGIN - POST
        // =====================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            string email,
            string password,
            bool remember = false)
        {
            email = email?.Trim() ?? string.Empty;
            password ??= string.Empty;

            // EMAIL VALIDATION
            if (string.IsNullOrWhiteSpace(email))
            {
                ModelState.AddModelError(
                    "email",
                    "Email address is required."
                );
            }
            else if (email.Length > 254 ||
                     !System.Text.RegularExpressions.Regex.IsMatch(
                         email,
                         @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                ModelState.AddModelError(
                    "email",
                    "Please enter a valid email address."
                );
            }

            // PASSWORD VALIDATION
            if (string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError(
                    "password",
                    "Password is required."
                );
            }
            else if (password.Length > 128)
            {
                ModelState.AddModelError(
                    "password",
                    "Password cannot exceed 128 characters."
                );
            }

            if (!ModelState.IsValid)
            {
                return View();
            }

            // FIND USER
            var user = await _context.LibraryUsers
                .FirstOrDefaultAsync(x => x.Email == email);

            if (user == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid email or password."
                );

                return View();
            }

            // CHECK ACTIVE ACCOUNT
            if (!user.IsActive)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Your account is inactive. Please contact the library administrator."
                );

                return View();
            }

            // VERIFY PASSWORD
            var result = _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                password
            );

            if (result == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid email or password."
                );

                return View();
            }

            // LOGIN SUCCESS
            HttpContext.Session.SetInt32("UserId", user.Id);

            HttpContext.Session.SetString(
                "UserName",
                user.FullName
            );

            HttpContext.Session.SetString(
                "UserEmail",
                user.Email
            );

            HttpContext.Session.SetString(
                "IsAdmin",
                "false"
            );

            return RedirectToAction("Index", "Home");
        }

        // =====================================================
        // USER REGISTER - GET
        // =====================================================

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }


        // =====================================================
        // USER REGISTER - POST
        // =====================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            RegisterViewModel model)
        {
            // Model validation
            if (!ModelState.IsValid)
            {
                return View(model);
            }


            // =================================================
            // CHECK EMAIL
            // =================================================

            bool emailExists =
                await _context.LibraryUsers
                    .AnyAsync(x =>
                        x.Email == model.Email);


            if (emailExists)
            {
                ModelState.AddModelError(
                    "Email",
                    "This email is already registered."
                );

                return View(model);
            }


            // =================================================
            // CHECK USERNAME
            // =================================================

            bool usernameExists =
                await _context.LibraryUsers
                    .AnyAsync(x =>
                        x.Username == model.Username);


            if (usernameExists)
            {
                ModelState.AddModelError(
                    "Username",
                    "This username is already taken."
                );

                return View(model);
            }


            // Prepare pending registration (do not create account yet)
            var normalizedEmail = model.Email.Trim().ToLowerInvariant();
            var normalizedUsername = model.Username.Trim();

            // Double-check uniqueness before proceeding
            if (await _context.LibraryUsers.AnyAsync(u => u.Email.ToLower() == normalizedEmail))
            {
                ModelState.AddModelError("Email", "This email is already registered.");
                return View(model);
            }

            if (await _context.LibraryUsers.AnyAsync(u => u.Username == normalizedUsername))
            {
                ModelState.AddModelError("Username", "This username is already taken.");
                return View(model);
            }

            // Hash password now and keep in pending registration only
            var tempUser = new LibraryUser { FullName = model.FullName, Email = model.Email, Phone = model.Phone, Username = model.Username };
            var passwordHash = _passwordHasher.HashPassword(tempUser, model.Password);

            // Generate OTP
            string otp = GenerateSixDigitOtp();
            var now = DateTime.UtcNow;
            var pending = new PendingRegistration
            {
                FullName = model.FullName,
                Email = normalizedEmail,
                Phone = model.Phone,
                Username = normalizedUsername,
                PasswordHash = passwordHash,
                Otp = otp,
                OtpExpiryUtc = now.AddMinutes(5),
                Attempts = 0,
                ResendCount = 0,
                LastSentUtc = now
            };

            try
            {
                // Persist pending registration in protected session
                var json = JsonSerializer.Serialize(pending);
                var protectedValue = _protector.Protect(json);
                HttpContext.Session.SetString("PendingRegistration", protectedValue);

                // Send OTP email
                await _emailService.SendOtpEmailAsync(pending.Email, otp);

                TempData["Info"] = "OTP sent successfully! Please check your email.";
                return RedirectToAction(nameof(VerifyOtp));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while sending OTP to {Email}", model.Email);
                ModelState.AddModelError(string.Empty, "Unable to send OTP email. Please try again later.");
                return View(model);
            }
        }

        private static string GenerateSixDigitOtp()
        {
            Span<byte> bytes = stackalloc byte[4];
            RandomNumberGenerator.Fill(bytes);
            uint value = BitConverter.ToUInt32(bytes);
            var otp = (value % 1000000).ToString("D6");
            return otp;
        }

        // =====================================================
        // VERIFY OTP - GET
        // =====================================================

        [HttpGet]
        public IActionResult VerifyOtp()
        {
            var pending = GetPendingRegistration();
            if (pending == null)
            {
                return RedirectToAction(nameof(Register));
            }

            ViewBag.MaskedEmail = MaskEmail(pending.Email);
            var now = DateTime.UtcNow;
            var secondsSinceLast = (now - pending.LastSentUtc).TotalSeconds;
            var availableIn = Math.Max(0, 60 - (int)secondsSinceLast);
            ViewBag.ResendAvailableInSeconds = availableIn;
            ViewBag.CanResend = pending.ResendCount < 5;
            return View();
        }

        // =====================================================
        // VERIFY OTP - POST
        // =====================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyOtp(string otp)
        {
            var pending = GetPendingRegistration();
            if (pending == null)
            {
                ModelState.AddModelError(string.Empty, "No pending registration found. Please register again.");
                return RedirectToAction(nameof(Register));
            }

            var now = DateTime.UtcNow;
            if (now > pending.OtpExpiryUtc)
            {
                ClearPendingRegistration();
                ModelState.AddModelError(string.Empty, "OTP has expired. Please register again.");
                return RedirectToAction(nameof(Register));
            }

            if (pending.Attempts >= 5)
            {
                ClearPendingRegistration();
                ModelState.AddModelError(string.Empty, "Too many invalid attempts. Please register again.");
                return RedirectToAction(nameof(Register));
            }

            if (string.IsNullOrWhiteSpace(otp) || otp.Trim() != pending.Otp)
            {
                pending.Attempts++;
                SavePendingRegistration(pending);
                ModelState.AddModelError(string.Empty, "Invalid OTP.");
                ViewBag.MaskedEmail = MaskEmail(pending.Email);
                return View();
            }

            // Final uniqueness check
            if (await _context.LibraryUsers.AnyAsync(u => u.Email.ToLower() == pending.Email))
            {
                ClearPendingRegistration();
                ModelState.AddModelError(string.Empty, "Email already registered.");
                return RedirectToAction(nameof(Register));
            }

            if (await _context.LibraryUsers.AnyAsync(u => u.Username == pending.Username))
            {
                ClearPendingRegistration();
                ModelState.AddModelError(string.Empty, "Username already taken.");
                return RedirectToAction(nameof(Register));
            }

            // Create user
            var user = new LibraryUser
            {
                FullName = pending.FullName,
                Email = pending.Email,
                Phone = pending.Phone,
                Username = pending.Username,
                CreatedAt = DateTime.Now,
                IsActive = true,
                PasswordHash = pending.PasswordHash
            };

            _context.LibraryUsers.Add(user);
            await _context.SaveChangesAsync();

            ClearPendingRegistration();
            TempData["RegistrationSuccess"] = "Registration successful! Your email has been verified.";
            return RedirectToAction(nameof(Login));
        }

        // =====================================================
        // RESEND OTP - POST
        // =====================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendOtp()
        {
            var pending = GetPendingRegistration();
            if (pending == null)
            {
                return RedirectToAction(nameof(Register));
            }

            var now = DateTime.UtcNow;
            if ((now - pending.LastSentUtc).TotalSeconds < 60)
            {
                TempData["Error"] = "Please wait before requesting a new OTP.";
                return RedirectToAction(nameof(VerifyOtp));
            }

            if (pending.ResendCount >= 5)
            {
                ClearPendingRegistration();
                TempData["Error"] = "Maximum resend attempts exceeded. Please register again.";
                return RedirectToAction(nameof(Register));
            }

            pending.ResendCount++;
            pending.Attempts = 0;
            pending.Otp = GenerateSixDigitOtp();
            pending.OtpExpiryUtc = now.AddMinutes(5);
            pending.LastSentUtc = now;

            SavePendingRegistration(pending);

            try
            {
                await _emailService.SendOtpEmailAsync(pending.Email, pending.Otp);
                TempData["Info"] = "OTP resent successfully.";
                return RedirectToAction(nameof(VerifyOtp));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resending OTP to {Email}", pending.Email);
                TempData["Error"] = "Unable to resend OTP. Please try again later.";
                return RedirectToAction(nameof(VerifyOtp));
            }
        }

        private PendingRegistration? GetPendingRegistration()
        {
            var val = HttpContext.Session.GetString("PendingRegistration");
            if (string.IsNullOrEmpty(val)) return null;
            try
            {
                var json = _protector.Unprotect(val);
                return JsonSerializer.Deserialize<PendingRegistration>(json);
            }
            catch
            {
                return null;
            }
        }

        private void SavePendingRegistration(PendingRegistration pending)
        {
            var json = JsonSerializer.Serialize(pending);
            var prot = _protector.Protect(json);
            HttpContext.Session.SetString("PendingRegistration", prot);
        }

        private void ClearPendingRegistration()
        {
            HttpContext.Session.Remove("PendingRegistration");
        }

        private static string MaskEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return string.Empty;
            var parts = email.Split('@');
            if (parts.Length != 2) return email;
            var name = parts[0];
            if (name.Length <= 2) return "**@" + parts[1];
            return name[0] + new string('*', Math.Max(1, name.Length - 2)) + name[^1] + "@" + parts[1];
        }


        // =====================================================
        // USER LOGOUT
        // =====================================================

        //[HttpGet]
        //public IActionResult Logout()
        //{
        //    HttpContext.Session.Clear();

        //    return RedirectToAction(
        //        nameof(Login)
        //    );
        //}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();

            return RedirectToAction(nameof(Login));
        }

        // =====================================================
        // USER FORGOT PASSWORD - GET
        // =====================================================

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            ClearUserForgotPasswordSession();
            return View();
        }

        // =====================================================
        // USER FORGOT PASSWORD - POST
        // =====================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            ClearUserForgotPasswordSession();

            if (string.IsNullOrWhiteSpace(email))
            {
                ViewBag.Error = "Please enter your email address.";
                return View();
            }

            email = email.Trim();

            var user = await _context.LibraryUsers
                .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());

            if (user == null || !user.IsActive)
            {
                ViewBag.Error = "No active account found with this email address.";
                return View();
            }

            string otp = RandomNumberGenerator
                .GetInt32(100000, 1000000)
                .ToString();

            HttpContext.Session.SetString(ForgotOtpEmailKey, email);
            HttpContext.Session.SetString(ForgotOtpHashKey, HashUserForgotOtp(otp));

            HttpContext.Session.SetString(
                ForgotOtpExpiryKey,
                DateTimeOffset.UtcNow.AddMinutes(5).ToString("O"));

            HttpContext.Session.SetInt32(ForgotOtpAttemptsKey, 0);

            try
            {
                await _emailService.SendOtpEmailAsync(email, otp);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "User forgot password OTP email failed.");

                ClearUserForgotPasswordSession();

                ViewBag.Error = "Unable to send OTP. Please check email configuration and try again.";
                return View();
            }

            TempData["OtpMessage"] = "OTP has been sent to your registered email address.";

            return RedirectToAction(nameof(VerifyForgotPasswordOtp));
        }

        // =====================================================
        // VERIFY FORGOT PASSWORD OTP - GET
        // =====================================================

        [HttpGet]
        public IActionResult VerifyForgotPasswordOtp()
        {
            if (string.IsNullOrEmpty(
                HttpContext.Session.GetString(ForgotOtpEmailKey)))
            {
                TempData["Error"] = "Please request a new OTP.";
                return RedirectToAction(nameof(ForgotPassword));
            }

            return View();
        }

        // =====================================================
        // VERIFY FORGOT PASSWORD OTP - POST
        // =====================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult VerifyForgotPasswordOtp(string otp)
        {
            string? email = HttpContext.Session.GetString(ForgotOtpEmailKey);
            string? storedHash = HttpContext.Session.GetString(ForgotOtpHashKey);
            string? expiryValue = HttpContext.Session.GetString(ForgotOtpExpiryKey);

            if (string.IsNullOrEmpty(email) ||
                string.IsNullOrEmpty(storedHash) ||
                string.IsNullOrEmpty(expiryValue))
            {
                ClearUserForgotPasswordSession();

                ViewBag.Error = "OTP session expired. Please request a new OTP.";
                return View();
            }

            if (!DateTimeOffset.TryParse(expiryValue, out var expiry) ||
                DateTimeOffset.UtcNow >= expiry)
            {
                ClearUserForgotPasswordSession();

                ViewBag.Error = "OTP expired. Please request a new OTP.";
                return View();
            }

            int attempts = HttpContext.Session.GetInt32(
                ForgotOtpAttemptsKey) ?? 0;

            if (attempts >= 5)
            {
                ClearUserForgotPasswordSession();

                ViewBag.Error = "Too many incorrect attempts. Please request a new OTP.";
                return View();
            }

            string submittedHash = HashUserForgotOtp(otp?.Trim() ?? "");

            if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(submittedHash),
                Encoding.UTF8.GetBytes(storedHash)))
            {
                attempts++;

                HttpContext.Session.SetInt32(
                    ForgotOtpAttemptsKey, attempts);

                ViewBag.Error = attempts >= 5
                    ? "Too many incorrect attempts. Please request a new OTP."
                    : $"Invalid OTP. Attempts remaining: {5 - attempts}.";

                if (attempts >= 5)
                {
                    ClearUserForgotPasswordSession();
                }

                return View();
            }

            HttpContext.Session.SetString(
                ForgotOtpVerifiedKey, "true");

            HttpContext.Session.Remove(ForgotOtpHashKey);
            HttpContext.Session.Remove(ForgotOtpExpiryKey);
            HttpContext.Session.Remove(ForgotOtpAttemptsKey);

            return RedirectToAction(nameof(ResetForgotPassword));
        }

        // =====================================================
        // RESET PASSWORD - GET
        // =====================================================

        [HttpGet]
        public IActionResult ResetForgotPassword()
        {
            if (HttpContext.Session.GetString(ForgotOtpVerifiedKey) != "true")
            {
                TempData["Error"] = "Please verify your OTP first.";
                return RedirectToAction(nameof(ForgotPassword));
            }

            return View();
        }

        // =====================================================
        // RESET PASSWORD - POST
        // =====================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetForgotPassword(
            string newPassword,
            string confirmPassword)
        {
            if (HttpContext.Session.GetString(ForgotOtpVerifiedKey) != "true")
            {
                ClearUserForgotPasswordSession();

                TempData["Error"] = "Your reset session expired. Please try again.";
                return RedirectToAction(nameof(ForgotPassword));
            }

            if (string.IsNullOrWhiteSpace(newPassword) ||
                string.IsNullOrWhiteSpace(confirmPassword))
            {
                ViewBag.Error = "Please enter and confirm your password.";
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ViewBag.Error = "Passwords do not match.";
                return View();
            }

            if (newPassword.Length < 8)
            {
                ViewBag.Error = "Password must contain at least 8 characters.";
                return View();
            }

            string? email = HttpContext.Session.GetString(ForgotOtpEmailKey);

            if (string.IsNullOrWhiteSpace(email))
            {
                ClearUserForgotPasswordSession();

                return RedirectToAction(nameof(ForgotPassword));
            }

            var user = await _context.LibraryUsers
                .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());

            if (user == null || !user.IsActive)
            {
                ClearUserForgotPasswordSession();

                TempData["Error"] = "Unable to reset this account.";
                return RedirectToAction(nameof(ForgotPassword));
            }

            user.PasswordHash = _passwordHasher.HashPassword(
                user, newPassword);

            await _context.SaveChangesAsync();

            ClearUserForgotPasswordSession();

            TempData["Success"] =
                "Password reset successfully. Please login with your new password.";

            return RedirectToAction(nameof(Login));
        }

        // =====================================================
        // HELPER METHODS
        // =====================================================

        private string HashUserForgotOtp(string otp)
        {
            byte[] hash = SHA256.HashData(
                Encoding.UTF8.GetBytes(otp));

            return Convert.ToHexString(hash);
        }

        private void ClearUserForgotPasswordSession()
        {
            HttpContext.Session.Remove(ForgotOtpEmailKey);
            HttpContext.Session.Remove(ForgotOtpHashKey);
            HttpContext.Session.Remove(ForgotOtpExpiryKey);
            HttpContext.Session.Remove(ForgotOtpAttemptsKey);
            HttpContext.Session.Remove(ForgotOtpVerifiedKey);
        }

    }
}