using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Razorpay.Api;
using System;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Threading.Tasks;
using SmartLibrary.Data;
using SmartLibrary.Models;
using SmartLibrary.Services;

namespace SmartLibrary.Controllers
{
    public class LibraryController : Controller
    {
        private readonly LibraryDbContext _context;
        private readonly BookInventoryService _inventoryService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<LibraryController> _logger;

        private const decimal BorrowingFee = 20m;
        private const int MaximumActiveBooks = 1;

        public LibraryController(
            LibraryDbContext context,
            BookInventoryService inventoryService,
            IConfiguration configuration,
            ILogger<LibraryController> logger)
        {
            _context = context;
            _inventoryService = inventoryService;
            _configuration = configuration;
            _logger = logger;
        }

        // =========================================================
        // ISSUED BOOKS
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Issued()
        {
            var userId = HttpContext.Session.GetInt32("UserId");


            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var issues = await _context.Issues
                .AsNoTracking()
                .Include(i => i.Book)
                    .ThenInclude(b => b!.Author)
                .Include(i => i.Book)
                    .ThenInclude(b => b!.Category)
                .Where(i =>
                    i.LibraryUserId == userId.Value &&
                    i.ReturnDate == null &&
                    i.Status == "Issued")
                .OrderByDescending(i => i.IssueDate)
                .ToListAsync();

            ViewBag.RenewalRequests = await _context.RenewalRequests
                .AsNoTracking()
                .Where(r => r.LibraryUserId == userId.Value)
                .OrderByDescending(r => r.RequestDate)
                .ToListAsync();

            return View(issues);

}


        // =========================================================
        // BORROW HISTORY
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> History()
        {
            var userId = GetLoggedInUserId();

            if (userId == null)
                return RedirectToAction("Login", "Account");

            var issues = await _context.Issues
                .AsNoTracking()
                .Include(i => i.Book)
                    .ThenInclude(b => b!.Author)
                .Include(i => i.Book)
                    .ThenInclude(b => b!.Category)
                .Where(i => i.LibraryUserId == userId.Value)
                .OrderByDescending(i => i.IssueDate)
                .ToListAsync();

            return View(issues);
        }

        // =========================================================
        // MY BORROW REQUESTS
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> MyBorrowRequests()
        {
            var userId = GetLoggedInUserId();

            if (userId == null)
                return RedirectToAction("Login", "Account");

            var requests = await _context.BorrowRequests
                .AsNoTracking()
                .Include(r => r.Book)
                    .ThenInclude(b => b!.Author)
                .Include(r => r.Book)
                    .ThenInclude(b => b!.Category)
                .Include(r => r.DeliveryArea)
                .Where(r => r.LibraryUserId == userId.Value)
                .OrderByDescending(r => r.RequestDate)
                .ToListAsync();

            return View(requests);
        }

        // =========================================================
        // TRACK DELIVERY
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> TrackDelivery(int id)
        {
            var userId = GetLoggedInUserId();

            if (userId == null)
                return RedirectToAction("Login", "Account");

            if (id <= 0)
                return BadRequest("Invalid borrow request ID.");

            var request = await _context.BorrowRequests
                .AsNoTracking()
                .Include(r => r.Book)
                    .ThenInclude(b => b!.Author)
                .Include(r => r.DeliveryArea)
                .FirstOrDefaultAsync(r =>
                    r.BorrowRequestId == id &&
                    r.LibraryUserId == userId.Value);

            if (request == null)
                return NotFound();

            if (request.DeliveryOption != "HomeDelivery")
            {
                TempData["Error"] =
                    "Delivery tracking is available only for home delivery requests.";

                return RedirectToAction(nameof(MyBorrowRequests));
            }

            var delivery = await _context.Deliveries
                .AsNoTracking()
                .Include(d => d.DeliveryPerson)
                .FirstOrDefaultAsync(d =>
                    d.BorrowRequestId == request.BorrowRequestId);

            ViewBag.Delivery = delivery;

            return View(request);
        }
      
        // =========================================================
        // LIBRARY CARD
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> MyLibraryCard()
        {
            var userId = GetLoggedInUserId();

            if (userId == null)
                return RedirectToAction("Login", "Account");

            var user = await _context.LibraryUsers
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId.Value);

            if (user == null || !user.IsActive)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login", "Account");
            }

            return View(user);
        }

        // =========================================================
        // OVERDUE BOOKS
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Due()
        {
            var userId = GetLoggedInUserId();

            if (userId == null)
                return RedirectToAction("Login", "Account");

            var today = DateTime.Now;

            var issues = await _context.Issues
                .AsNoTracking()
                .Include(i => i.Book)
                    .ThenInclude(b => b!.Author)
                .Include(i => i.Book)
                    .ThenInclude(b => b!.Category)
                .Where(i =>
                    i.LibraryUserId == userId.Value &&
                    i.ReturnDate == null &&
                    i.Status == "Issued" &&
                    i.DueDate <= today)
                .OrderBy(i => i.DueDate)
                .ToListAsync();

            return View(issues);
        }

        // =========================================================
        // GET BORROW PAGE
        // Books -> Borrow
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Borrow(int id)
        {
            var userId = GetLoggedInUserId();

            if (userId == null)
                return RedirectToAction("Login", "Account");

            if (id <= 0)
                return BadRequest("Invalid book ID.");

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

            var book = await _context.Books
                .AsNoTracking()
                .Include(b => b.Author)
                .Include(b => b.Category)
                .FirstOrDefaultAsync(b =>
                    b.BookId == id &&
                    b.IsActive);

            if (book == null)
                return NotFound();

            if (book.AvailableCopies <= 0)
            {
                TempData["Error"] = "This book is currently unavailable.";

                return RedirectToAction("Details", "Book", new { id });
            }

            var activeBookCount = await GetActiveBookCount(userId.Value);

            if (activeBookCount >= MaximumActiveBooks)
            {
                TempData["Error"] =
                    "Return your currently issued book before borrowing another book.";

                return RedirectToAction(nameof(Issued));
            }

            // An unfinished payment must be resolved first.
            var unfinishedPayment = await _context.BorrowRequests
                .AsNoTracking()
                .AnyAsync(r =>
                    r.LibraryUserId == userId.Value &&
                    r.Status == "PaymentPending");

            if (unfinishedPayment)
            {
                TempData["Error"] =
                    "You already have an unfinished payment. Open My Borrow Requests to resolve it.";

                return RedirectToAction(nameof(MyBorrowRequests));
            }

            // Do not block GET because of an ordinary Pending request.
            // This allows the Borrow page to open.
            // POST still prevents duplicate requests.

            var activeMembership = await HasActiveMembership(userId.Value);

            await PopulateBorrowViewData(
                user.FullName,
                activeMembership,
                "LibraryPickup",
                null,
                null,
                0m,
                activeMembership ? 0m : BorrowingFee);

            ViewBag.PaymentRequired = false;

            return View("Borrow", book);
        }

        // =========================================================
        // POST BORROW
        // Create request -> create Razorpay order -> show Pay button
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Borrow(
            int bookId,
            string? returnUrl,
            string? DeliveryOption,
            int? DeliveryAreaId,
            string? DeliveryAddress)
        {
            var userId = GetLoggedInUserId();

            if (userId == null)
                return RedirectToAction("Login", "Account");

            if (bookId <= 0)
            {
                TempData["Error"] = "Invalid book selected.";
                return RedirectToAction("Index", "Book");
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

            var book = await _context.Books
                .Include(b => b.Author)
                .Include(b => b.Category)
                .FirstOrDefaultAsync(b =>
                    b.BookId == bookId &&
                    b.IsActive);

            if (book == null)
            {
                TempData["Error"] = "Book not found or inactive.";
                return RedirectToAction("Index", "Book");
            }

            if (book.AvailableCopies <= 0)
            {
                TempData["Error"] = "This book is currently unavailable.";

                return RedirectToAction("Details", "Book", new { id = bookId });
            }

            var activeBookCount = await GetActiveBookCount(userId.Value);

            if (activeBookCount >= MaximumActiveBooks)
            {
                TempData["Error"] =
                    "Return your currently issued book before borrowing another book.";

                return RedirectToAction(nameof(Issued));
            }

            // Prevent duplicate requests.
            // Block duplicate requests only for the SAME book.
            // Allow borrowing a different book when no other rule blocks it.
            var hasBlockingRequest = await _context.BorrowRequests
                .AnyAsync(r =>
                    r.LibraryUserId == userId.Value &&
                    r.BookId == bookId &&
                    (r.Status == "Pending" ||
                     r.Status == "PaymentPending" ||
                     r.Status == "Approved"));

            if (hasBlockingRequest)
            {
                // Allow retrying if an earlier payment failed.
                var failedRequest = await _context.BorrowRequests
                    .Where(r =>
                        r.LibraryUserId == userId.Value &&
                        r.BookId == bookId &&
                        (r.Status == "PaymentFailed" ||
                         r.PaymentStatus == "Failed"))
                    .OrderByDescending(r => r.RequestDate)
                    .FirstOrDefaultAsync();

                if (failedRequest == null)
                {
                    TempData["Error"] =
                        "You already have a request for this book. Check My Borrow Requests.";

                    return RedirectToAction(nameof(MyBorrowRequests));
                }
            }

            if (DeliveryOption != "LibraryPickup" &&
                DeliveryOption != "HomeDelivery")
            {
                TempData["Error"] = "Please select a valid delivery option.";

                return RedirectToAction(nameof(Borrow), new { id = bookId });
            }

            DeliveryArea? deliveryArea = null;
            string? normalizedAddress = null;
            decimal deliveryCharge = 0m;

            if (DeliveryOption == "HomeDelivery")
            {
                normalizedAddress = DeliveryAddress?.Trim();

                if (!DeliveryAreaId.HasValue ||
                    string.IsNullOrWhiteSpace(normalizedAddress) ||
                    normalizedAddress.Length > 250)
                {
                    TempData["Error"] =
                        "Select your delivery area and enter your complete address.";

                    return RedirectToAction(nameof(Borrow), new { id = bookId });
                }

                deliveryArea = await _context.DeliveryAreas
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a =>
                        a.DeliveryAreaId == DeliveryAreaId.Value &&
                        a.IsActive);

                if (deliveryArea == null || deliveryArea.DeliveryCharge < 0)
                {
                    TempData["Error"] =
                        "The selected delivery area is invalid or inactive.";

                    return RedirectToAction(nameof(Borrow), new { id = bookId });
                }

                deliveryCharge = deliveryArea.DeliveryCharge;
            }

            var activeMembership = await HasActiveMembership(userId.Value);

            var borrowingCharge = activeMembership ? 0m : BorrowingFee;
            var totalCharge = borrowingCharge + deliveryCharge;

            if (totalCharge < 0)
            {
                TempData["Error"] = "Invalid payment amount.";

                return RedirectToAction(nameof(Borrow), new { id = bookId });
            }

            // ₹0 request does not need payment.
            var request = new BorrowRequest
            {
                BookId = bookId,
                LibraryUserId = userId.Value,
                RequestDate = DateTime.Now,

                Status = totalCharge == 0m
                    ? "Pending"
                    : "PaymentPending",

                BorrowingCharge = borrowingCharge,

                PaymentStatus = totalCharge == 0m
                    ? "NotRequired"
                    : "Pending",

                PaymentReference = null,

                DeliveryOption = DeliveryOption,
                DeliveryAddress = normalizedAddress,
                DeliveryAreaId = deliveryArea?.DeliveryAreaId,
                DeliveryCharge = deliveryCharge
            };

            _context.BorrowRequests.Add(request);
            await _context.SaveChangesAsync();

            if (totalCharge == 0m)
            {
                TempData["Success"] =
                    "Your borrow request has been submitted for admin approval.";

                return RedirectToAction(nameof(MyBorrowRequests));
            }

            // -----------------------------------------------------
            // Razorpay configuration
            // -----------------------------------------------------

            var keyId = _configuration["Razorpay:KeyId"]?.Trim();
            var keySecret = _configuration["Razorpay:KeySecret"]?.Trim();

            if (string.IsNullOrWhiteSpace(keyId) ||
                string.IsNullOrWhiteSpace(keySecret))
            {
                request.Status = "PaymentFailed";
                request.PaymentStatus = "Failed";

                await _context.SaveChangesAsync();

                _logger.LogError(
                    "Razorpay KeyId or KeySecret is missing from configuration.");

                TempData["Error"] =
                    "Razorpay configuration is missing. Please check appsettings.json.";

                return RedirectToAction(nameof(MyBorrowRequests));
            }

            try
            {
                // Razorpay amount must be in paise.
                var amountInPaise = checked((int)Math.Round(
                    totalCharge * 100m,
                    MidpointRounding.AwayFromZero));

                if (amountInPaise <= 0)
                {
                    throw new InvalidOperationException(
                        "Razorpay order amount must be greater than zero.");
                }
                _logger.LogInformation(
                     "Razorpay KeyId loaded: {KeyId}. Secret length: {Length}",
                     keyId,
                     keySecret.Length);
                var fingerprint = Convert.ToHexString(
                    SHA256.HashData(Encoding.UTF8.GetBytes(keySecret)));

                _logger.LogInformation(
                    "Razorpay Secret Fingerprint: {Fingerprint}",
                    fingerprint);
                var client = new RazorpayClient(keyId, keySecret);
                    

                var options = new Dictionary<string, object>
                {
                    { "amount", amountInPaise },
                    { "currency", "INR" },
                    { "receipt", $"SLB{request.BorrowRequestId}" },
                    {
                        "notes",
                        new Dictionary<string, string>
                        {
                            {
                                "borrowRequestId",
                                request.BorrowRequestId.ToString()
                            },
                            {
                                "userId",
                                userId.Value.ToString()
                            },
                            {
                                "bookId",
                                bookId.ToString()
                            }
                        }
                    }
                };

                // Create the Razorpay order.
                Order order = client.Order.Create(options);

                var orderId = order["id"]?.ToString();

                if (string.IsNullOrWhiteSpace(orderId))
                {
                    throw new InvalidOperationException(
                        "Razorpay returned an empty order ID.");
                }

                // Save order ID, not payment ID.
                request.PaymentReference = orderId;

                await _context.SaveChangesAsync();

                // Populate the SAME Borrow page in payment mode.
                await PopulateBorrowViewData(
                    user.FullName,
                    activeMembership,
                    DeliveryOption,
                    deliveryArea?.DeliveryAreaId,
                    normalizedAddress,
                    deliveryCharge,
                    totalCharge);

                ViewBag.PaymentRequired = true;
                ViewBag.RazorpayKeyId = keyId;
                ViewBag.RazorpayOrderId = orderId;
                ViewBag.BorrowRequestId = request.BorrowRequestId;
                ViewBag.TotalCharge = totalCharge;
                ViewBag.TotalAmountInPaise = amountInPaise;

                // The view must run Razorpay Checkout JavaScript.
                return View("Borrow", book);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unable to create Razorpay order for borrow request {RequestId}.",
                    request.BorrowRequestId);

                request.Status = "PaymentFailed";
                request.PaymentStatus = "Failed";

                await _context.SaveChangesAsync();

                TempData["Error"] =
                    $"Razorpay Error: {ex.Message}";

                return RedirectToAction(nameof(Borrow), new { id = bookId });
            }
        }

        // =========================================================
        // VERIFY RAZORPAY PAYMENT
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyBorrowPayment(
            int borrowRequestId,
            string? razorpay_payment_id,
            string? razorpay_order_id,
            string? razorpay_signature)
        {
            var userId = GetLoggedInUserId();

            if (userId == null)
                return RedirectToAction("Login", "Account");

            if (borrowRequestId <= 0 ||
                string.IsNullOrWhiteSpace(razorpay_payment_id) ||
                string.IsNullOrWhiteSpace(razorpay_order_id) ||
                string.IsNullOrWhiteSpace(razorpay_signature))
            {
                TempData["Error"] =
                    "Payment verification details are incomplete.";

                return RedirectToAction(nameof(MyBorrowRequests));
            }

            var request = await _context.BorrowRequests
                .FirstOrDefaultAsync(r =>
                    r.BorrowRequestId == borrowRequestId &&
                    r.LibraryUserId == userId.Value);

            if (request == null)
            {
                TempData["Error"] = "Borrow request not found.";

                return RedirectToAction(nameof(MyBorrowRequests));
            }

            // Idempotent verification: don't process a successful payment twice.
            if (request.Status == "Pending" &&
                request.PaymentStatus == "Paid" &&
                string.Equals(
                    request.PaymentReference,
                    razorpay_payment_id,
                    StringComparison.Ordinal))
            {
                TempData["Success"] =
                    "This payment has already been verified.";

                return RedirectToAction(nameof(MyBorrowRequests));
            }

            if (request.Status != "PaymentPending" ||
                request.PaymentStatus != "Pending")
            {
                TempData["Error"] =
                    "This request is no longer awaiting payment verification.";

                return RedirectToAction(nameof(MyBorrowRequests));
            }

            if (!string.Equals(
                request.PaymentReference,
                razorpay_order_id,
                StringComparison.Ordinal))
            {
                TempData["Error"] =
                    "The payment order does not match this request.";

                return RedirectToAction(nameof(MyBorrowRequests));
            }
            var keyId = _configuration["Razorpay:KeyId"]?.Trim();
            var keySecret = _configuration["Razorpay:KeySecret"]?.Trim();


            if (string.IsNullOrWhiteSpace(keyId) ||
                string.IsNullOrWhiteSpace(keySecret))
            {
                TempData["Error"] = "Payment configuration is missing.";

                return RedirectToAction(nameof(MyBorrowRequests));
            }

            try
            {
                // Verify Razorpay signature.
                var payload =
                    $"{razorpay_order_id}|{razorpay_payment_id}";

                using var hmac = new HMACSHA256(
                    Encoding.UTF8.GetBytes(keySecret));

                var hash = hmac.ComputeHash(
                    Encoding.UTF8.GetBytes(payload));

                var expectedSignature =
                    Convert.ToHexString(hash).ToLowerInvariant();

                var suppliedSignature =
                    razorpay_signature.Trim().ToLowerInvariant();

                var expectedBytes =
                    Encoding.UTF8.GetBytes(expectedSignature);

                var suppliedBytes =
                    Encoding.UTF8.GetBytes(suppliedSignature);

                if (expectedBytes.Length != suppliedBytes.Length ||
                    !CryptographicOperations.FixedTimeEquals(
                        expectedBytes,
                        suppliedBytes))
                {
                    TempData["Error"] =
                        "Payment signature verification failed.";

                    return RedirectToAction(nameof(MyBorrowRequests));
                }

                // Fetch payment details directly from Razorpay.
                var client = new RazorpayClient(keyId, keySecret);

                var payment = client.Payment.Fetch(razorpay_payment_id);

                var fetchedOrderId = payment["order_id"]?.ToString();
                var paymentStatus = payment["status"]?.ToString();

                var amountInPaise = Convert.ToInt64(payment["amount"]);

                var expectedAmountInPaise = checked((long)Math.Round(
                    (request.BorrowingCharge + request.DeliveryCharge) * 100m,
                    MidpointRounding.AwayFromZero));

                if (!string.Equals(
                        fetchedOrderId,
                        razorpay_order_id,
                        StringComparison.Ordinal) ||
                    amountInPaise != expectedAmountInPaise ||
                    !string.Equals(
                        paymentStatus,
                        "captured",
                        StringComparison.OrdinalIgnoreCase))
                {
                    TempData["Error"] =
                        "Payment amount or status does not match this borrow request.";

                    return RedirectToAction(nameof(MyBorrowRequests));
                }

                if (request.DeliveryOption == "HomeDelivery")
                {
                    var areaIsValid =
                        request.DeliveryAreaId.HasValue &&
                        await _context.DeliveryAreas.AnyAsync(a =>
                            a.DeliveryAreaId == request.DeliveryAreaId.Value &&
                            a.IsActive);

                    if (!areaIsValid ||
                        string.IsNullOrWhiteSpace(request.DeliveryAddress))
                    {
                        TempData["Error"] =
                            "Delivery details are no longer valid. Please contact the administrator.";

                        return RedirectToAction(nameof(MyBorrowRequests));
                    }
                }

                // Payment is verified: now mark the request Pending/Paid.
                request.Status = "Pending";
                request.PaymentStatus = "Paid";
                request.PaymentReference = razorpay_payment_id;

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    $"Payment of ₹{expectedAmountInPaise / 100m:0.00} verified. Your request is awaiting admin approval.";

                return RedirectToAction(nameof(MyBorrowRequests));
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Payment verification failed for borrow request {RequestId}.",
                    borrowRequestId);

                TempData["Error"] =
                    "Payment verification could not be completed. Check the Razorpay dashboard before retrying.";

                return RedirectToAction(nameof(MyBorrowRequests));
            }
        }

        // =========================================================
        // RETURN BOOK
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Return(int issueId)
        {
            var userId = GetLoggedInUserId();

            if (userId == null)
                return RedirectToAction("Login", "Account");

            if (issueId <= 0)
            {
                TempData["Error"] = "Invalid issue selected.";

                return RedirectToAction(nameof(Issued));
            }

            var issue = await _context.Issues
                .Include(i => i.Book)
                .FirstOrDefaultAsync(i =>
                    i.IssueId == issueId &&
                    i.LibraryUserId == userId.Value &&
                    i.ReturnDate == null &&
                    i.Status == "Issued");

            if (issue == null)
            {
                TempData["Error"] =
                    "The active book issue could not be found.";

                return RedirectToAction(nameof(Issued));
            }

            var borrowRequest = await _context.BorrowRequests
                .AsNoTracking()
                .Where(r =>
                    r.LibraryUserId == userId.Value &&
                    r.BookId == issue.BookId &&
                    r.Status == "Approved")
                .OrderByDescending(r => r.ReviewedDate)
                .FirstOrDefaultAsync();

            if (borrowRequest != null)
            {
                var delivery = await _context.Deliveries
                    .AsNoTracking()
                    .FirstOrDefaultAsync(d =>
                        d.BorrowRequestId ==
                        borrowRequest.BorrowRequestId);

                if (delivery == null ||
                    delivery.DeliveryStatus != "Delivered")
                {
                    TempData["Error"] =
                        borrowRequest.DeliveryOption == "HomeDelivery"
                            ? "You can return this book only after delivery is marked Delivered."
                            : "Library pickup must be confirmed before returning this book.";

                    return RedirectToAction(nameof(Issued));
                }
            }

            try
            {
                await _inventoryService.ReturnAsync(
                    issueId,
                    userId.Value,
                    isAdmin: false);

                TempData["Success"] = "Book returned successfully.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Return failed for issue {IssueId}.",
                    issueId);

                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Issued));
        }

        // =========================================================
        // ISSUE DETAILS
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var userId = GetLoggedInUserId();

            if (userId == null)
                return RedirectToAction("Login", "Account");

            if (id <= 0)
                return BadRequest();

            var issue = await _context.Issues
                .AsNoTracking()
                .Include(i => i.Book)
                    .ThenInclude(b => b!.Author)
                .Include(i => i.Book)
                    .ThenInclude(b => b!.Category)
                .Include(i => i.LibraryUser)
                .FirstOrDefaultAsync(i =>
                    i.IssueId == id &&
                    i.LibraryUserId == userId.Value);

            if (issue == null)
                return NotFound();

            return View(issue);
        }

        // =========================================================
        // BORROW PAGE VIEW DATA
        // =========================================================

        private async Task PopulateBorrowViewData(
            string userName,
            bool hasActiveMembership,
            string selectedDeliveryOption,
            int? selectedDeliveryAreaId,
            string? selectedDeliveryAddress,
            decimal deliveryCharge,
            decimal totalCharge)
        {
            ViewBag.UserName = userName;

            ViewBag.HasActiveMembership = hasActiveMembership;

            ViewBag.BorrowingCharge =
                hasActiveMembership ? 0m : BorrowingFee;

            ViewBag.DeliveryCharge = deliveryCharge;
            ViewBag.TotalCharge = totalCharge;

            ViewBag.DeliveryAreas = await _context.DeliveryAreas
                .AsNoTracking()
                .Where(a => a.IsActive)
                .OrderBy(a => a.AreaName)
                .ToListAsync();

            ViewBag.SelectedDeliveryOption = selectedDeliveryOption;
            ViewBag.SelectedDeliveryAreaId = selectedDeliveryAreaId;
            ViewBag.SelectedDeliveryAddress = selectedDeliveryAddress;
        }

        // =========================================================
        // MEMBERSHIP CHECK
        // =========================================================

        private async Task<bool> HasActiveMembership(int userId)
        {
            return await _context.LibraryMemberships
                .AsNoTracking()
                .AnyAsync(m =>
                    m.LibraryUserId == userId &&
                    m.PaymentStatus == "Paid" &&
                    m.MembershipStatus == "Active" &&
                    m.ExpiryDate != null &&
                    m.ExpiryDate >= DateTime.Today);
        }

        // =========================================================
        // ACTIVE ISSUED BOOK COUNT
        // =========================================================

        private async Task<int> GetActiveBookCount(int userId)
        {
            return await _context.Issues
                .AsNoTracking()
                .CountAsync(i =>
                    i.LibraryUserId == userId &&
                    i.ReturnDate == null &&
                    i.Status == "Issued");
        }

        // =========================================================
        // DUPLICATE REQUEST CHECK
        // =========================================================

        private bool HasBlockingBorrowRequest(int userId) { return _context.BorrowRequests.Any(r => r.LibraryUserId == userId && (r.Status == "Pending" || r.Status == "PaymentPending" || r.Status == "Approved")); }

        // =========================================================
        // SESSION USER ID
        // =========================================================

        private int? GetLoggedInUserId()
        {
            return HttpContext.Session.GetInt32("UserId");
        }
     
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> PayFineAtLibrary(int issueId)
        {
            var userId = GetLoggedInUserId();

            if (userId == null)
                return RedirectToAction("Login", "Account");

            var issue = await _context.Issues.FirstOrDefaultAsync(i =>
                i.IssueId == issueId &&
                i.LibraryUserId == userId.Value &&
                i.ReturnDate != null &&
                i.Status == "Returned");

            if (issue == null)
            {
                TempData["Error"] = "Returned book record not found.";
                return RedirectToAction(nameof(History));
            }

            if (issue.OverdueFine <= 0)
            {
                TempData["Error"] = "No overdue fine is payable for this book.";
                return RedirectToAction(nameof(History));
            }

            if (issue.FinePaymentStatus == "Paid")
            {
                TempData["Success"] = "This fine has already been paid.";
                return RedirectToAction(nameof(History));
            }

            if (!string.IsNullOrWhiteSpace(issue.FineRazorpayPaymentId))
            {
                TempData["Error"] = "An online payment has already been recorded for this fine. Please contact the library before changing the payment method.";
                return RedirectToAction(nameof(History));
            }

            issue.FinePaymentMethod = "Library";
            issue.FinePaymentStatus = "PayAtLibrary";

            await _context.SaveChangesAsync();

            TempData["Success"] = "Pay at Library selected. Please pay the fine at the library counter.";

            return RedirectToAction(nameof(History));
        }
     
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> VerifyFinePayment(
    int issueId,
    string razorpay_payment_id,
    string razorpay_order_id,
    string razorpay_signature)
        {
            var userId = GetLoggedInUserId();

            if (userId == null)
                return RedirectToAction("Login", "Account");

            var issue = await _context.Issues.FirstOrDefaultAsync(i =>
                i.IssueId == issueId &&
                i.LibraryUserId == userId.Value &&
                i.ReturnDate != null &&
                i.Status == "Returned");

            if (issue == null)
            {
                TempData["Error"] = "Fine record not found.";
                return RedirectToAction(nameof(History));
            }

            if (issue.FinePaymentStatus == "Paid")
            {
                TempData["Success"] = "This fine has already been paid.";
                return RedirectToAction(nameof(History));
            }

            if (issue.OverdueFine <= 0 ||
                string.IsNullOrWhiteSpace(issue.FineRazorpayOrderId) ||
                issue.FineRazorpayOrderId != razorpay_order_id ||
                string.IsNullOrWhiteSpace(razorpay_payment_id) ||
                string.IsNullOrWhiteSpace(razorpay_signature))
            {
                TempData["Error"] = "Invalid payment details.";
                return RedirectToAction(nameof(History));
            }

            try
            {
                var keySecret = _configuration["Razorpay:KeySecret"];

                if (string.IsNullOrWhiteSpace(keySecret))
                {
                    TempData["Error"] = "Payment verification is not configured.";
                    return RedirectToAction(nameof(History));
                }

                var attributes = new Dictionary<string, string>
        {
            { "razorpay_order_id", razorpay_order_id },
            { "razorpay_payment_id", razorpay_payment_id },
            { "razorpay_signature", razorpay_signature }
        };

                Razorpay.Api.Utils.verifyPaymentSignature(attributes);
                var client = new Razorpay.Api.RazorpayClient(
                    _configuration["Razorpay:KeyId"],
                    keySecret);
                var payment = client.Payment.Fetch(razorpay_payment_id);

                var paymentOrderId = payment["order_id"]?.ToString();
                var paymentStatus = payment["status"]?.ToString();
                var paymentAmount = Convert.ToInt32(payment["amount"].ToString());

                if (paymentOrderId != razorpay_order_id ||
                    paymentStatus != "captured" ||
                    paymentAmount != (int)(issue.OverdueFine * 100m))
                {
                    TempData["Error"] = "Payment could not be verified as captured.";
                    return RedirectToAction(nameof(History));
                }

                issue.FinePaymentStatus = "Paid";
                issue.FinePaymentMethod = "Online";
                issue.FineRazorpayPaymentId = razorpay_payment_id;

                await _context.SaveChangesAsync();

                TempData["Success"] = "Overdue fine paid successfully.";
            }
            catch (Exception)
            {
                TempData["Error"] = "Payment verification failed. If money was deducted, contact the library before trying again.";
            }

            return RedirectToAction(nameof(History));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RenewBook(int issueId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var issue = await _context.Issues
                .FirstOrDefaultAsync(i =>
                    i.IssueId == issueId &&
                    i.LibraryUserId == userId.Value &&
                    i.ReturnDate == null &&
                    i.Status == "Issued");

            if (issue == null)
            {
                TempData["Error"] = "Active issued book not found.";
                return RedirectToAction(nameof(Issued));
            }

            if (issue.DueDate.Date < DateTime.Today)
            {
                TempData["Error"] =
                    "Overdue books cannot be renewed. Please contact the library admin.";
                return RedirectToAction(nameof(Issued));
            }

            if (issue.RenewalCount >= 2)
            {
                TempData["Error"] =
                    "Maximum 2 renewals have already been used. Please return the book.";
                return RedirectToAction(nameof(Issued));
            }

            bool pendingRequestExists =
                await _context.RenewalRequests.AnyAsync(r =>
                    r.IssueId == issue.IssueId &&
                    r.LibraryUserId == userId.Value &&
                    r.Status == "Pending");

            if (pendingRequestExists)
            {
                TempData["Error"] =
                    "You already have a pending renewal request for this book.";
                return RedirectToAction(nameof(Issued));
            }

            var request = new RenewalRequest
            {
                IssueId = issue.IssueId,
                LibraryUserId = userId.Value,
                RequestDate = DateTime.Now,
                Status = "Pending"
            };

            _context.RenewalRequests.Add(request);
            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Renewal request submitted successfully. Please wait for admin approval.";

            return RedirectToAction(nameof(Issued));

        }

        // =========================================================
        // REQUEST BOOK RETURN
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestReturn(int issueId)
        {
            var userId = GetLoggedInUserId();

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (issueId <= 0)
            {
                TempData["Error"] = "Invalid issue selected.";
                return RedirectToAction(nameof(Issued));
            }

            var issue = await _context.Issues
                .FirstOrDefaultAsync(i =>
                    i.IssueId == issueId &&
                    i.LibraryUserId == userId.Value &&
                    i.ReturnDate == null &&
                    i.Status == "Issued");

            if (issue == null)
            {
                TempData["Error"] =
                    "Active issued book not found. It may already have been returned.";

                return RedirectToAction(nameof(Issued));
            }

            if (issue.ReturnRequestedAt.HasValue)
            {
                TempData["Success"] =
                    "Your return request has already been submitted. Please give the book to the librarian.";

                return RedirectToAction(nameof(Issued));
            }

            issue.ReturnRequestedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Return request submitted successfully. Please physically return the book to the librarian. Your return will be completed after admin confirmation.";

            return RedirectToAction(nameof(Issued));
        }


        [HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> PayFineOnline(int issueId)
        {
            var userId = GetLoggedInUserId();

            if (userId == null)
                return RedirectToAction("Login", "Account");

            var issue = await _context.Issues.FirstOrDefaultAsync(i =>
                i.IssueId == issueId &&
                i.LibraryUserId == userId.Value &&
                i.ReturnDate != null &&
                i.Status == "Returned");

            if (issue == null)
            {
                TempData["Error"] = "Returned book record not found.";
                return RedirectToAction(nameof(History));
            }

            if (issue.OverdueFine <= 0)
            {
                TempData["Error"] = "No overdue fine is payable.";
                return RedirectToAction(nameof(History));
            }

            if (issue.FinePaymentStatus == "Paid")
            {
                TempData["Success"] = "This fine has already been paid.";
                return RedirectToAction(nameof(History));
            }

            if (issue.FinePaymentStatus == "PayAtLibrary")
            {
                TempData["Error"] = "You have selected Pay at Library. Please contact the library to change the payment method.";
                return RedirectToAction(nameof(History));
            }

            try
            {
                var key = _configuration["Razorpay:KeyId"]?.Trim();
                var secret = _configuration["Razorpay:KeySecret"]?.Trim();

                if (string.IsNullOrWhiteSpace(key) ||
                    string.IsNullOrWhiteSpace(secret))
                {
                    TempData["Error"] = "Online payment is not configured.";
                    return RedirectToAction(nameof(History));
                }

                var client = new Razorpay.Api.RazorpayClient(key, secret);

                var amountInPaise = (int)(issue.OverdueFine * 100m);

                var options = new Dictionary<string, object>
        {
            { "amount", amountInPaise },
            { "currency", "INR" },
            { "receipt", $"fine_{issue.IssueId}_{Guid.NewGuid():N}" }
        };

                var order = client.Order.Create(options);
                var orderId = order["id"].ToString();

                issue.FineRazorpayOrderId = orderId;
                issue.FinePaymentMethod = "Online";
                issue.FinePaymentStatus = "Pending";

                await _context.SaveChangesAsync();

                ViewBag.RazorpayKey = key;
                ViewBag.OrderId = orderId;
                ViewBag.Amount = amountInPaise;
                ViewBag.IssueId = issue.IssueId;
                ViewBag.BookTitle = issue.BookId;
                ViewBag.MemberName = User.Identity?.Name ?? "Library Member";

                return View("PayFineOnline", issue);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Razorpay fine payment failed.");

                TempData["Error"] =
                    "Unable to start online payment. Check application logs.";

                return RedirectToAction(nameof(History));
            }
        }

    }
}