using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;
using SmartLibrary.Filters;
using SmartLibrary.Models;

namespace SmartLibrary.Areas.Admin.Controllers
{
    [Area("Admin")]
    [ServiceFilter(typeof(AdminAuthorizeFilter))]
    public class RenewalRequestController : Controller
    {
        private readonly LibraryDbContext _context;


    private const int RenewalDays = 14;
        private const int MaximumRenewals = 2;

        public RenewalRequestController(LibraryDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var requests = await _context.RenewalRequests
                .AsNoTracking()
                .Include(r => r.Issue)
                    .ThenInclude(i => i!.Book)
                .Include(r => r.LibraryUser)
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
                TempData["Error"] = "Invalid renewal request ID.";
                return RedirectToAction(nameof(Index));
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var request = await _context.RenewalRequests
                    .FirstOrDefaultAsync(r =>
                        r.RenewalRequestId == id);

                if (request == null)
                {
                    TempData["Error"] = "Renewal request not found.";
                    return RedirectToAction(nameof(Index));
                }

                if (request.Status != "Pending")
                {
                    TempData["Error"] =
                        "Only pending renewal requests can be approved.";
                    return RedirectToAction(nameof(Index));
                }

                var issue = await _context.Issues
                    .Include(i => i.Book)
                    .FirstOrDefaultAsync(i =>
                        i.IssueId == request.IssueId &&
                        i.LibraryUserId == request.LibraryUserId);

                if (issue == null ||
                    issue.ReturnDate != null ||
                    issue.Status != "Issued")
                {
                    request.Status = "Rejected";
                    request.ReviewedDate = DateTime.Now;
                    request.ReviewedBy =
                        HttpContext.Session.GetInt32("AdminId");
                    request.AdminRemark =
                        "Renewal rejected because the book is no longer actively issued.";

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    TempData["Error"] =
                        "The book is no longer actively issued. Renewal rejected.";

                    return RedirectToAction(nameof(Index));
                }

                if (issue.DueDate.Date < DateTime.Today)
                {
                    TempData["Error"] =
                        "This book is overdue. The renewal was not approved.";
                    return RedirectToAction(nameof(Index));
                }

                if (issue.RenewalCount >= MaximumRenewals)
                {
                    TempData["Error"] =
                        "This issue has already used its maximum of 2 renewals.";
                    return RedirectToAction(nameof(Index));
                }

                var now = DateTime.Now;

                issue.DueDate = issue.DueDate.AddDays(RenewalDays);
                issue.RenewalCount++;

                request.Status = "Approved";
                request.ReviewedDate = now;
                request.ReviewedBy =
                    HttpContext.Session.GetInt32("AdminId");
                request.AdminRemark =
                    $"Approved. Due date extended by {RenewalDays} days.";

                _context.Notifications.Add(new Notification
                {
                    RecipientUserId = request.LibraryUserId,
                    Title = "Book Renewal Approved",
                    Message =
                        $"Your renewal for '{issue.Book?.Title}' has been approved. " +
                        $"New due date: {issue.DueDate:yyyy-MM-dd}. " +
                        $"Successful renewals: {issue.RenewalCount}/{MaximumRenewals}.",
                    Type = "Borrow",
                    RelatedId = issue.IssueId,
                    CreatedAt = now
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Success"] =
                    $"Renewal approved. New due date: {issue.DueDate:yyyy-MM-dd}.";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                TempData["Error"] =
                    "Unable to approve renewal: " +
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
                TempData["Error"] = "Invalid renewal request ID.";
                return RedirectToAction(nameof(Index));
            }

            var request = await _context.RenewalRequests
                .FirstOrDefaultAsync(r =>
                    r.RenewalRequestId == id);

            if (request == null)
            {
                TempData["Error"] = "Renewal request not found.";
                return RedirectToAction(nameof(Index));
            }

            if (request.Status != "Pending")
            {
                TempData["Error"] =
                    "Only pending renewal requests can be rejected.";
                return RedirectToAction(nameof(Index));
            }

            request.Status = "Rejected";
            request.ReviewedDate = DateTime.Now;
            request.ReviewedBy =
                HttpContext.Session.GetInt32("AdminId");
            request.AdminRemark =
                string.IsNullOrWhiteSpace(remark)
                    ? "Renewal rejected by admin."
                    : remark.Trim();

            await _context.SaveChangesAsync();

            TempData["Success"] = "Renewal request rejected.";

            return RedirectToAction(nameof(Index));
        }
    }

}
