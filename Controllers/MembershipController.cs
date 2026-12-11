using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;
using SmartLibrary.Models;
using Microsoft.Extensions.Configuration;

namespace SmartLibrary.Controllers
{
    public class MembershipController : Controller
    {
        private readonly LibraryDbContext _context;
        private readonly IConfiguration _configuration;

        public MembershipController(
            LibraryDbContext context,
            IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var membership = await _context.LibraryMemberships
                .Where(m => m.LibraryUserId == userId.Value)
                .OrderByDescending(m => m.CreatedAt)
                .FirstOrDefaultAsync();

            return View(membership);
        }

        [HttpGet]
        public async Task<IActionResult> Payment()
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var keyId = _configuration["Razorpay:KeyId"];
            var keySecret = _configuration["Razorpay:KeySecret"];

            if (string.IsNullOrWhiteSpace(keyId) ||
                string.IsNullOrWhiteSpace(keySecret))
            {
                return StatusCode(500,
                    "Razorpay API keys missing. Please configure User Secrets.");
            }

            var membership = await _context.LibraryMemberships
                .Where(m => m.LibraryUserId == userId.Value)
                .OrderByDescending(m => m.CreatedAt)
                .FirstOrDefaultAsync();

            if (membership == null ||
                membership.PaymentStatus == "Paid")
            {
                membership = new LibraryMembership
                {
                    LibraryUserId = userId.Value,
                    Amount = 500m,
                    PaymentStatus = "Pending",
                    MembershipStatus = "Pending",
                    CreatedAt = DateTime.Now
                };

                _context.LibraryMemberships.Add(membership);
                await _context.SaveChangesAsync();
            }

            try
            {
                var client = new Razorpay.Api.RazorpayClient(
                    keyId,
                    keySecret);

                var orderOptions = new Dictionary<string, object>
    {
        { "amount", 50000 },
        { "currency", "INR" },
        { "receipt", $"SLM{membership.MembershipId}" }
    };

                var order = client.Order.Create(orderOptions);
                var orderId = order["id"]?.ToString();

                if (string.IsNullOrWhiteSpace(orderId))
                {
                    return StatusCode(500,
                        "Razorpay did not return an Order ID.");
                }

                membership.Amount = 500m;
                membership.PaymentReference = orderId;

                await _context.SaveChangesAsync();

                ViewBag.KeyId = keyId;
                ViewBag.OrderId = orderId;

                return View(membership);
            }
            catch (Exception ex)
            {
                return StatusCode(500,
                $"Razorpay order creation failed: {ex.Message}");
            }

        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyPayment(
 int membershipId,
 string razorpay_payment_id,
 string razorpay_order_id,
 string razorpay_signature)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (string.IsNullOrWhiteSpace(razorpay_payment_id) ||
                string.IsNullOrWhiteSpace(razorpay_order_id) ||
                string.IsNullOrWhiteSpace(razorpay_signature))
            {
                TempData["PaymentError"] = "Payment details missing. Please try again.";
                return RedirectToAction("Payment");
            }

            var membership = await _context.LibraryMemberships
                .FirstOrDefaultAsync(m =>
                    m.MembershipId == membershipId &&
                    m.LibraryUserId == userId.Value);

            if (membership == null)
            {
                return NotFound();
            }

            var keySecret = _configuration["Razorpay:KeySecret"];

            if (string.IsNullOrWhiteSpace(keySecret))
            {
                return StatusCode(500, "Razorpay Secret Key is not configured.");
            }

            if (membership.PaymentReference != razorpay_order_id)
            {
                TempData["PaymentError"] = "Order ID mismatch. Please try again.";
                return RedirectToAction("Payment");
            }

            try
            {
                using var hmac = new System.Security.Cryptography.HMACSHA256(
                    System.Text.Encoding.UTF8.GetBytes(keySecret));

                var payload = $"{razorpay_order_id}|{razorpay_payment_id}";

                var hashBytes = hmac.ComputeHash(
                    System.Text.Encoding.UTF8.GetBytes(payload));

                var expectedSignature = Convert.ToHexString(hashBytes)
                    .ToLowerInvariant();

                var receivedSignature = razorpay_signature.ToLowerInvariant();

                var expectedBytes = System.Text.Encoding.UTF8.GetBytes(expectedSignature);
                var receivedBytes = System.Text.Encoding.UTF8.GetBytes(receivedSignature);

                if (expectedBytes.Length != receivedBytes.Length ||
                    !System.Security.Cryptography.CryptographicOperations
                        .FixedTimeEquals(expectedBytes, receivedBytes))
                {
                    TempData["PaymentError"] = "Payment signature verification failed.";
                    return RedirectToAction("Payment");
                }

                var client = new Razorpay.Api.RazorpayClient(
                    _configuration["Razorpay:KeyId"],
                    keySecret);

                var payment = client.Payment.Fetch(razorpay_payment_id);

                var paymentOrderId = payment["order_id"]?.ToString();
                var paymentStatus = payment["status"]?.ToString();
                var paymentAmount = Convert.ToInt64(payment["amount"]);

                if (paymentOrderId != razorpay_order_id ||
                    paymentAmount != 50000 ||
                    paymentStatus != "captured")
                {
                    TempData["PaymentError"] =
                        "Payment is not captured or payment details do not match.";

                    return RedirectToAction("Payment");
                }

                var today = DateTime.Today;

                membership.Amount = 500m;
                membership.PaymentStatus = "Paid";
                membership.PaymentReference = razorpay_payment_id;
                membership.StartDate = today;
                membership.ExpiryDate = today.AddYears(1);
                membership.MembershipStatus = "Active";

                await _context.SaveChangesAsync();

                return RedirectToAction(
                    "Success",
                    new { id = membership.MembershipId });
            }
            catch (Exception)
            {
                TempData["PaymentError"] =
                    "Payment verification failed. Please check your payment status before retrying.";

                return RedirectToAction("Payment");
            }

        }
        [HttpPost][ValidateAntiForgeryToken] public async Task<IActionResult> Pay(int membershipId) { var userId = HttpContext.Session.GetInt32("UserId"); if (userId == null) { return RedirectToAction("Login", "Account"); } var membership = await _context.LibraryMemberships.FirstOrDefaultAsync(m => m.MembershipId == membershipId && m.LibraryUserId == userId.Value); if (membership == null) { return NotFound(); } if (membership.PaymentStatus == "Paid") { return RedirectToAction("Success", new { id = membership.MembershipId }); } var today = DateTime.Today; membership.PaymentStatus = "Paid"; membership.PaymentReference = "DEMO-" + Guid.NewGuid().ToString("N")[..12].ToUpper(); membership.StartDate = today; membership.ExpiryDate = today.AddYears(1); membership.MembershipStatus = "Active"; await _context.SaveChangesAsync(); return RedirectToAction("Success", new { id = membership.MembershipId }); }

        [HttpGet] public async Task<IActionResult> Success(int id) { var userId = HttpContext.Session.GetInt32("UserId"); if (userId == null) { return RedirectToAction("Login", "Account"); } var membership = await _context.LibraryMemberships.FirstOrDefaultAsync(m => m.MembershipId == id && m.LibraryUserId == userId.Value); if (membership == null || membership.PaymentStatus != "Paid") { return NotFound(); } return View(membership); }
    } }