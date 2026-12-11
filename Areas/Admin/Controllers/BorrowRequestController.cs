
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;
using SmartLibrary.Filters;
using SmartLibrary.Models;
using Microsoft.Extensions.Configuration;
using Razorpay.Api;
using System.Collections.Generic;

namespace SmartLibrary.Areas.Admin.Controllers
{
    [Area("Admin")]
    [ServiceFilter(typeof(AdminAuthorizeFilter))]
    public class BorrowRequestController : Controller
    {
        private readonly LibraryDbContext _context;
        private readonly IConfiguration _configuration;

        private const int MaximumActiveBooks = 2;

        public BorrowRequestController(
            LibraryDbContext context,
            IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var requests = await _context.BorrowRequests
                .AsNoTracking()
                .Include(r => r.Book)
                .Include(r => r.LibraryUser)
                .Include(r => r.DeliveryArea)
                .OrderByDescending(r => r.RequestDate)
                .ToListAsync();

            return View(requests);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            if (id <= 0)
            {
                TempData["Error"] = "Invalid borrow request ID.";
                return RedirectToAction(nameof(Index));
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var request = await _context.BorrowRequests
                    .Include(r => r.Book)
                    .Include(r => r.LibraryUser)
                    .Include(r => r.DeliveryArea)
                    .FirstOrDefaultAsync(r => r.BorrowRequestId == id);

                if (request == null)
                {
                    await transaction.RollbackAsync();
                    TempData["Error"] = "Borrow request not found.";
                    return RedirectToAction(nameof(Index));
                }

                if (request.Status != "Pending")
                {
                    await transaction.RollbackAsync();
                    TempData["Error"] =
                        "Only pending requests can be approved.";
                    return RedirectToAction(nameof(Index));
                }

                var book = await _context.Books
                    .FirstOrDefaultAsync(b =>
                        b.BookId == request.BookId && b.IsActive);

                var user = await _context.LibraryUsers
                    .FirstOrDefaultAsync(u =>
                        u.Id == request.LibraryUserId && u.IsActive);

                if (book == null || user == null)
                {
                    await transaction.RollbackAsync();
                    TempData["Error"] =
                        "The selected book or member is unavailable.";
                    return RedirectToAction(nameof(Index));
                }

                // Validate delivery option.
                if (request.DeliveryOption != "HomeDelivery" &&
                    request.DeliveryOption != "LibraryPickup")
                {
                    await transaction.RollbackAsync();
                    TempData["Error"] = "Invalid delivery option.";
                    return RedirectToAction(nameof(Index));
                }

                // Validate membership and borrowing payment.
                bool hasActiveMembership =
                    await _context.LibraryMemberships.AnyAsync(m =>
                        m.LibraryUserId == request.LibraryUserId &&
                        m.PaymentStatus == "Paid" &&
                        m.MembershipStatus == "Active" &&
                        m.ExpiryDate != null &&
                        m.ExpiryDate >= DateTime.Today);

                if (hasActiveMembership)
                {
                    if (request.BorrowingCharge != 0m ||
                        (request.PaymentStatus != "NotRequired" &&
                         request.PaymentStatus != "Paid"))
                    {
                        await transaction.RollbackAsync();
                        TempData["Error"] =
                            "Invalid borrowing charge or payment status for this member.";
                        return RedirectToAction(nameof(Index));
                    }
                }
                else
                {
                    if (request.BorrowingCharge != 20m ||
                        request.PaymentStatus != "Paid" ||
                        string.IsNullOrWhiteSpace(
                            request.PaymentReference))
                    {
                        await transaction.RollbackAsync();
                        TempData["Error"] =
                            "Approval requires a verified ₹20 borrowing payment.";
                        return RedirectToAction(nameof(Index));
                    }
                }

                // Validate HomeDelivery address and area.
                DeliveryArea? area = null;

                if (request.DeliveryOption == "HomeDelivery")
                {
                    if (request.DeliveryAreaId == null ||
                        string.IsNullOrWhiteSpace(
                            request.DeliveryAddress))
                    {
                        await transaction.RollbackAsync();
                        TempData["Error"] =
                            "Home delivery address and delivery area are required.";
                        return RedirectToAction(nameof(Index));
                    }

                    area = await _context.DeliveryAreas
                        .FirstOrDefaultAsync(a =>
                            a.DeliveryAreaId ==
                                request.DeliveryAreaId.Value &&
                            a.IsActive);

                    if (area == null)
                    {
                        await transaction.RollbackAsync();
                        TempData["Error"] =
                            "The selected delivery area is no longer active.";
                        return RedirectToAction(nameof(Index));
                    }
                }

                // Prevent duplicate delivery records.
                bool deliveryExists = await _context.Deliveries
                    .AnyAsync(d =>
                        d.BorrowRequestId == request.BorrowRequestId);

                if (deliveryExists)
                {
                    await transaction.RollbackAsync();
                    TempData["Error"] =
                        "A delivery record already exists for this request.";
                    return RedirectToAction(nameof(Index));
                }

                if (book.AvailableCopies <= 0)
                {
                    await transaction.RollbackAsync();
                    TempData["Error"] =
                        "No copies are available. The request remains pending.";
                    return RedirectToAction(nameof(Index));
                }

                int activeBookCount = await _context.Issues.CountAsync(i =>
                    i.LibraryUserId == request.LibraryUserId &&
                    i.ReturnDate == null &&
                    i.Status == "Issued");

                if (activeBookCount >= MaximumActiveBooks)
                {
                    await transaction.RollbackAsync();
                    TempData["Error"] =
                        "This member already has the maximum of 2 active books.";
                    return RedirectToAction(nameof(Index));
                }

                bool alreadyIssued = await _context.Issues.AnyAsync(i =>
                    i.BookId == request.BookId &&
                    i.LibraryUserId == request.LibraryUserId &&
                    i.ReturnDate == null &&
                    i.Status == "Issued");

                if (alreadyIssued)
                {
                    await transaction.RollbackAsync();
                    TempData["Error"] =
                        "This member already has an active issue for this book.";
                    return RedirectToAction(nameof(Index));
                }

                var now = DateTime.Now;

                // Create the issue record.
                var issue = new Issue
                {
                    BookId = request.BookId,
                    LibraryUserId = request.LibraryUserId,
                    IssueDate = now,
                    DueDate = now.AddDays(14),
                    Status = "Issued",
                    ReturnDate = null,
                    BorrowingCharge = request.BorrowingCharge,
                    PaymentStatus = request.BorrowingCharge > 0m
                        ? "Paid"
                        : "NotRequired"
                };

                book.AvailableCopies--;

                request.Status = "Approved";
                request.ReviewedDate = now;
                request.ReviewedBy =
                    HttpContext.Session.GetInt32("AdminId");
                request.AdminRemark = "Request approved.";

                _context.Issues.Add(issue);

                // Create a delivery record only for HomeDelivery.
                if (request.DeliveryOption == "HomeDelivery")
                {
                    var delivery = new SmartLibrary.Models.Delivery
                    {
                        BorrowRequestId = request.BorrowRequestId,
                        DeliveryPersonId = null,
                        DeliveryOption = "HomeDelivery",
                        DeliveryAddress =
                            request.DeliveryAddress!.Trim(),
                        DeliveryArea = area!.AreaName,
                        DeliveryCharge = request.DeliveryCharge,
                        DeliveryStatus = "Pending",
                        AssignedAt = null,
                        PickedUpAt = null,
                        DeliveredAt = null,
                        CreatedAt = now,
                        AdminRemark = null
                    };

                    _context.Deliveries.Add(delivery);
                }

                // Save issue and delivery before creating notification.
                await _context.SaveChangesAsync();

                _context.Notifications.Add(new Notification
                {
                    RecipientUserId = request.LibraryUserId,
                    Title = "Borrow Request Approved",
                    Message =
                        $"Your request for '{book.Title}' has been approved. " +
                        $"Due date: {issue.DueDate:yyyy-MM-dd}.",
                    Type = "Borrow",
                    RelatedId = issue.IssueId,
                    CreatedAt = now
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Success"] =
                    request.DeliveryOption == "HomeDelivery"
                        ? "Request approved, book issued, and delivery created. Assign a delivery person from Delivery Management."
                        : "Request approved and book issued successfully. No delivery person is required for library pickup.";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                TempData["Error"] =
                    "Unable to approve request: " +
                    ex.GetBaseException().Message;
            }

            return RedirectToAction(nameof(Index));
        }

   
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Reject(int id, string? remark)
        {
            if (id <= 0)
            {
                TempData["Error"] = "Invalid borrow request ID.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var request = await _context.BorrowRequests
                    .FirstOrDefaultAsync(r => r.BorrowRequestId == id);

                if (request == null)
                {
                    TempData["Error"] = "Borrow request not found.";
                    return RedirectToAction(nameof(Index));
                }

                if (request.Status != "Pending")
                {
                    TempData["Error"] =
                        "This request has already been reviewed.";
                    return RedirectToAction(nameof(Index));
                }

                var now = DateTime.Now;

                string rejectionRemark =
                    string.IsNullOrWhiteSpace(remark)
                        ? "Request rejected by admin."
                        : remark.Trim();

                decimal refundAmount =
                    request.BorrowingCharge + request.DeliveryCharge;

                bool refundRequired =
                    request.PaymentStatus == "Paid" &&
                    refundAmount > 0m;

                if (refundRequired)
                {
                    string? keyId = _configuration["Razorpay:KeyId"];
                    string? keySecret = _configuration["Razorpay:KeySecret"];

                    if (string.IsNullOrWhiteSpace(keyId) ||
                        string.IsNullOrWhiteSpace(keySecret))
                    {
                        TempData["Error"] =
                            "Razorpay configuration is missing. " +
                            "The request was not rejected.";

                        return RedirectToAction(nameof(Index));
                    }

                    string? paymentId = request.PaymentReference;

                    if (string.IsNullOrWhiteSpace(paymentId) ||
                        !paymentId.StartsWith(
                            "pay_",
                            StringComparison.Ordinal))
                    {
                        TempData["Error"] =
                            "A valid Razorpay payment ID was not found. " +
                            "The request was not rejected.";

                        return RedirectToAction(nameof(Index));
                    }

                    try
                    {
                        var client = new RazorpayClient(keyId, keySecret);

                        Razorpay.Api.Payment payment =
                            client.Payment.Fetch(paymentId);

                        string? gatewayPaymentStatus =
                            payment["status"]?.ToString();

                        long gatewayAmount =
                            Convert.ToInt64(payment["amount"]);

                        long expectedAmount = checked(
                            (long)Math.Round(
                                refundAmount * 100m,
                                MidpointRounding.AwayFromZero));

                        if (!string.Equals(
                                gatewayPaymentStatus,
                                "captured",
                                StringComparison.OrdinalIgnoreCase))
                        {
                            TempData["Error"] =
                                "The Razorpay payment is not captured. " +
                                "The request was not rejected.";

                            return RedirectToAction(nameof(Index));
                        }

                        if (gatewayAmount != expectedAmount)
                        {
                            TempData["Error"] =
                                "The Razorpay payment amount does not match " +
                                "the borrow request. Please verify the payment.";

                            return RedirectToAction(nameof(Index));
                        }

                        var refundOptions = new Dictionary<string, object>
                {
                    { "amount", expectedAmount },
                    {
                        "notes",
                        new Dictionary<string, string>
                        {
                            {
                                "borrow_request_id",
                                request.BorrowRequestId.ToString()
                            },
                            {
                                "reason",
                                rejectionRemark
                            }
                        }
                    }
                };

                        Razorpay.Api.Refund refund =
                            payment.Refund(refundOptions);

                        string? razorpayRefundId =
                            refund["id"]?.ToString();

                        string? gatewayRefundStatus =
                            refund["status"]?.ToString();

                        if (string.IsNullOrWhiteSpace(razorpayRefundId))
                        {
                            TempData["Error"] =
                                "Razorpay did not return a refund ID. " +
                                "Check the Razorpay Dashboard before retrying.";

                            return RedirectToAction(nameof(Index));
                        }

                        string refundStatus =
                            string.Equals(
                                gatewayRefundStatus,
                                "processed",
                                StringComparison.OrdinalIgnoreCase)
                                    ? "Processed"
                                    : string.Equals(
                                        gatewayRefundStatus,
                                        "failed",
                                        StringComparison.OrdinalIgnoreCase)
                                        ? "Failed"
                                        : "Pending";

                        var refundRecord = new SmartLibrary.Models.Refund
                        {
                            BorrowRequestId = request.BorrowRequestId,
                            PaymentId = paymentId,
                            RazorpayRefundId = razorpayRefundId,
                            Amount = refundAmount,
                            Status = refundStatus,
                            Reason = rejectionRemark,
                            CreatedAt = now,
                            UpdatedAt = now
                        };

                        request.Status = "Rejected";
                        request.ReviewedDate = now;
                        request.ReviewedBy =
                            HttpContext.Session.GetInt32("AdminId");

                        request.AdminRemark =
                            rejectionRemark +
                            $" Refund ID: {razorpayRefundId}.";

                        request.PaymentStatus =
                            refundStatus == "Processed"
                                ? "Refunded"
                                : refundStatus == "Failed"
                                    ? "RefundFailed"
                                    : "RefundPending";

                        _context.Refunds.Add(refundRecord);

                        await _context.SaveChangesAsync();

                        TempData["Success"] =
                            refundStatus == "Processed"
                                ? $"Request rejected. Refund of ₹{refundAmount:F2} " +
                                  $"has been processed. Refund ID: {razorpayRefundId}."
                                : refundStatus == "Failed"
                                    ? $"Request rejected, but the refund failed. " +
                                      $"Refund ID: {razorpayRefundId}. Please investigate."
                                    : $"Request rejected. Refund of ₹{refundAmount:F2} " +
                                      $"has been initiated and is awaiting confirmation. " +
                                      $"Refund ID: {razorpayRefundId}.";

                        return RedirectToAction(nameof(Index));
                    }
                    catch (Exception ex)
                    {
                        TempData["Error"] =
                            "Refund operation error: " +
                            ex.GetBaseException().Message;

                        return RedirectToAction(nameof(Index));
                    }
                }

                request.Status = "Rejected";
                request.ReviewedDate = now;
                request.ReviewedBy =
                    HttpContext.Session.GetInt32("AdminId");

                request.AdminRemark = rejectionRemark;

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Borrow request rejected successfully. " +
                    "No refund was required because no payment was recorded.";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] =
                    "Unable to reject request: " +
                    ex.GetBaseException().Message;

                return RedirectToAction(nameof(Index));
            }
        }

    }
}