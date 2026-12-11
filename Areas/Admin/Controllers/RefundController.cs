
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SmartLibrary.Data;
using SmartLibrary.Filters;
using Razorpay.Api;

namespace SmartLibrary.Areas.Admin.Controllers
{
    [Area("Admin")]
    [ServiceFilter(typeof(AdminAuthorizeFilter))]
    public class RefundController : Controller
    {
        private readonly LibraryDbContext _context;
        private readonly IConfiguration _configuration;

        public RefundController(
            LibraryDbContext context,
            IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? status,
            string? search,
            int page = 1)
        {
            const int pageSize = 10;

            if (page < 1)
            {
                page = 1;
            }

            var query = _context.Refunds
                .AsNoTracking()
                .Include(r => r.BorrowRequest)
                    .ThenInclude(b => b.Book)
                .Include(r => r.BorrowRequest)
                    .ThenInclude(b => b.LibraryUser)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status) &&
                status != "All")
            {
                query = query.Where(r => r.Status == status);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim();

                query = query.Where(r =>
                    (r.BorrowRequest.Book != null &&
                     r.BorrowRequest.Book.Title.Contains(term))
                    ||
                    (r.BorrowRequest.LibraryUser != null &&
                     (
                         r.BorrowRequest.LibraryUser.Username.Contains(term)
                         ||
                         r.BorrowRequest.LibraryUser.Email.Contains(term)
                     ))
                    ||
                    (r.RazorpayRefundId != null &&
                     r.RazorpayRefundId.Contains(term))
                    ||
                    (r.PaymentId != null &&
                     r.PaymentId.Contains(term))
                );
            }

            var summary = await query
                .GroupBy(r => 1)
                .Select(g => new
                {
                    Total = g.Count(),

                    Pending = g.Count(r =>
                        r.Status == "Pending" ||
                        r.Status == "RefundPending"),

                    Processed = g.Count(r =>
                        r.Status == "Processed" ||
                        r.Status == "Refunded"),

                    Failed = g.Count(r =>
                        r.Status == "Failed" ||
                        r.Status == "RefundFailed"),

                    TotalAmount = g.Sum(r => (decimal?)r.Amount) ?? 0m
                })
                .FirstOrDefaultAsync();

            int totalRecords = await query.CountAsync();

            var refunds = await query
                .OrderByDescending(r => r.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Status = status ?? "All";
            ViewBag.Search = search;
            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalRecords = totalRecords;

            ViewBag.TotalPages =
                (int)Math.Ceiling(totalRecords / (double)pageSize);

            ViewBag.TotalRefunds = summary?.Total ?? 0;
            ViewBag.PendingRefunds = summary?.Pending ?? 0;
            ViewBag.ProcessedRefunds = summary?.Processed ?? 0;
            ViewBag.FailedRefunds = summary?.Failed ?? 0;
            ViewBag.TotalAmount = summary?.TotalAmount ?? 0m;

            return View(refunds);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RefreshStatus(int id)
        {
            if (id <= 0)
            {
                TempData["Error"] = "Invalid refund ID.";
                return RedirectToAction(nameof(Index));
            }

            var refundRecord = await _context.Refunds
                .Include(r => r.BorrowRequest)
                .FirstOrDefaultAsync(r => r.RefundId == id);

            if (refundRecord == null)
            {
                TempData["Error"] = "Refund record not found.";
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrWhiteSpace(
                    refundRecord.RazorpayRefundId))
            {
                TempData["Error"] = "Razorpay refund ID not found.";
                return RedirectToAction(nameof(Index));
            }

            string? keyId = _configuration["Razorpay:KeyId"];
            string? keySecret = _configuration["Razorpay:KeySecret"];

            if (string.IsNullOrWhiteSpace(keyId) ||
                string.IsNullOrWhiteSpace(keySecret))
            {
                TempData["Error"] =
                    "Razorpay configuration is missing.";

                return RedirectToAction(nameof(Index));
            }

            try
            {
                var client = new RazorpayClient(keyId, keySecret);

                Razorpay.Api.Refund gatewayRefund =
                    client.Refund.Fetch(
                        refundRecord.RazorpayRefundId);

                string? gatewayStatus =
                    gatewayRefund["status"]?.ToString();

                if (string.Equals(
                        gatewayStatus,
                        "processed",
                        StringComparison.OrdinalIgnoreCase))
                {
                    refundRecord.Status = "Processed";
                    refundRecord.BorrowRequest!.PaymentStatus = "Refunded";
                }
                else if (string.Equals(
                             gatewayStatus,
                             "failed",
                             StringComparison.OrdinalIgnoreCase))
                {
                    refundRecord.Status = "Failed";
                    refundRecord.BorrowRequest!.PaymentStatus =
                        "RefundFailed";
                }
                else
                {
                    refundRecord.Status = "Pending";
                    refundRecord.BorrowRequest!.PaymentStatus =
                        "RefundPending";
                }

                refundRecord.UpdatedAt = DateTime.Now;

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Refund status updated: " + refundRecord.Status;
            }
            catch (Exception)
            {
                TempData["Error"] =
                    "Unable to refresh refund status. " +
                    "Please check the Razorpay Dashboard.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
