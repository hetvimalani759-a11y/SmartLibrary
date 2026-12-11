using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;
using SmartLibrary.Filters;
using SmartLibrary.Models;
using SmartLibrary.Services;

namespace SmartLibrary.Areas.Admin.Controllers
{
    [Area("Admin")]
    [ServiceFilter(typeof(AdminAuthorizeFilter))]
    public class IssueController : Controller
    {
        private readonly LibraryDbContext _context;
        private readonly BookInventoryService _inventoryService;
    public IssueController(
        LibraryDbContext context,
        BookInventoryService inventoryService)
        {
            _context = context;
            _inventoryService = inventoryService;
        }

        // =========================================================
        // ACTIVE ISSUED BOOKS
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var issues = await _context.Issues
                .AsNoTracking()
                .Include(i => i.Book)
                .Include(i => i.LibraryUser)
                .Where(i =>
                    i.ReturnDate == null &&
                    i.Status == "Issued")
                .OrderByDescending(i => i.IssueDate)
                .ToListAsync();

            return View(issues);
        }

        // =========================================================
        // RETURN BOOKS LIST
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> ReturnList()
        {
            var issues = await _context.Issues
                .AsNoTracking()
                .Include(i => i.Book)
                .Include(i => i.LibraryUser)
                .Where(i =>
                    i.ReturnDate == null &&
                    i.Status == "Issued")
                .OrderByDescending(i => i.IssueDate)
                .ToListAsync();

            return View(issues);
        }

        // =========================================================
        // ISSUE DETAILS
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (id <= 0)
            {
                TempData["Error"] = "Invalid issue selected.";
                return RedirectToAction(nameof(Index));
            }

            var issue = await _context.Issues
                .AsNoTracking()
                .Include(i => i.Book)
                .Include(i => i.LibraryUser)
                .FirstOrDefaultAsync(i => i.IssueId == id);

            if (issue == null)
            {
                TempData["Error"] = "Issue record not found.";
                return RedirectToAction(nameof(Index));
            }

            return View(issue);
        }

        // =========================================================
        // OVERDUE BOOKS
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Due()
        {
            var today = DateTime.Today;

            var issues = await _context.Issues
                .AsNoTracking()
                .Include(i => i.Book)
                .Include(i => i.LibraryUser)
                .Where(i =>
                    i.ReturnDate == null &&
                    i.Status == "Issued" &&
                    i.DueDate < today)
                .OrderBy(i => i.DueDate)
                .ToListAsync();

            return View(issues);
        }

        // =========================================================
        // OVERDUE HISTORY
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> OverdueHistory()
        {
            var today = DateTime.Today;

            var issues = await _context.Issues
                .AsNoTracking()
                .Include(i => i.Book)
                .Include(i => i.LibraryUser)
                .Where(i =>
                    (i.ReturnDate == null &&
                     i.Status == "Issued" &&
                     i.DueDate.Date < today)
                    ||
                    (i.ReturnDate != null &&
                     i.OverdueFine > 0))
                .OrderByDescending(i => i.DueDate)
                .ToListAsync();

            return View(issues);
        }

        // =========================================================
        // PENDING FINE PAYMENTS AT LIBRARY
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> FinePayments()
        {
            var issues = await _context.Issues
                .AsNoTracking()
                .Include(i => i.Book)
                .Include(i => i.LibraryUser)
                .Where(i =>
                    i.ReturnDate != null &&
                    i.Status == "Returned" &&
                    i.OverdueFine > 0 &&
                    i.FinePaymentStatus == "PayAtLibrary" &&
                    i.FinePaymentMethod == "Library")
                .OrderByDescending(i => i.ReturnDate)
                .ToListAsync();

            return View(issues);
        }

        // =========================================================
        // CONFIRM FINE RECEIVED AT LIBRARY COUNTER
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmFinePaid(int issueId)
        {
            var issue = await _context.Issues
                .FirstOrDefaultAsync(i =>
                    i.IssueId == issueId &&
                    i.ReturnDate != null &&
                    i.Status == "Returned" &&
                    i.OverdueFine > 0 &&
                    i.FinePaymentStatus == "PayAtLibrary" &&
                    i.FinePaymentMethod == "Library" &&
                    i.FineRazorpayPaymentId == null);

            if (issue == null)
            {
                TempData["Error"] = "Pending library fine payment mali nathi.";
                return RedirectToAction(nameof(FinePayments));
            }

            issue.FinePaymentStatus = "Paid";
            issue.FinePaymentMethod = "Library";

            await _context.SaveChangesAsync();

            TempData["Success"] = "Fine payment successfully confirmed.";
            return RedirectToAction(nameof(FinePayments));
        }

        // =========================================================
        // CREATE ISSUE - GET
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadCreateDropdowns();

            var issue = new Issue
            {
                IssueDate = DateTime.Today,
                DueDate = DateTime.Today.AddDays(14),
                Status = "Issued"
            };

            return View(issue);
        }

        // =========================================================
        // CREATE ISSUE - POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Issue issue)
        {
            if (issue.IssueDate == default)
            {
                issue.IssueDate = DateTime.Today;
            }

            if (issue.DueDate == default)
            {
                issue.DueDate = issue.IssueDate.AddDays(14);
            }

            if (issue.DueDate.Date < issue.IssueDate.Date)
            {
                ModelState.AddModelError(
                    nameof(issue.DueDate),
                    "Due date cannot be before the issue date.");
            }

            ModelState.Remove(nameof(issue.Book));
            ModelState.Remove(nameof(issue.LibraryUser));
            ModelState.Remove(nameof(issue.ReturnDate));
            ModelState.Remove(nameof(issue.Status));

            if (!ModelState.IsValid)
            {
                await LoadCreateDropdowns();
                return View(issue);
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var member = await _context.LibraryUsers
                    .FirstOrDefaultAsync(u =>
                        u.Id == issue.LibraryUserId);

                if (member == null)
                {
                    ModelState.AddModelError(
                        nameof(issue.LibraryUserId),
                        "Selected member was not found.");

                    await transaction.RollbackAsync();
                    await LoadCreateDropdowns();

                    return View(issue);
                }

                var book = await _context.Books
                    .FirstOrDefaultAsync(b =>
                        b.BookId == issue.BookId &&
                        b.IsActive);

                if (book == null)
                {
                    ModelState.AddModelError(
                        nameof(issue.BookId),
                        "Selected book was not found or is inactive.");

                    await transaction.RollbackAsync();
                    await LoadCreateDropdowns();

                    return View(issue);
                }

                var today = DateTime.Today;

                var hasActiveMembership =
                    await _context.LibraryMemberships.AnyAsync(m =>
                        m.LibraryUserId == issue.LibraryUserId &&
                        m.PaymentStatus == "Paid" &&
                        m.MembershipStatus == "Active" &&
                        m.StartDate != null &&
                        m.StartDate.Value.Date <= today &&
                        m.ExpiryDate != null &&
                        m.ExpiryDate.Value.Date >= today);

                if (!hasActiveMembership)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "An active paid membership is required for direct issue. Please purchase or renew the annual membership for ₹100.");

                    await transaction.RollbackAsync();
                    await LoadCreateDropdowns();

                    return View(issue);
                }

                var activeIssueExists =
                    await _context.Issues.AnyAsync(i =>
                        i.LibraryUserId == issue.LibraryUserId &&
                        i.ReturnDate == null &&
                        i.Status == "Issued");

                if (activeIssueExists)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "This member already has an active book. The current book must be returned before another can be issued.");

                    await transaction.RollbackAsync();
                    await LoadCreateDropdowns();

                    return View(issue);
                }

                if (book.AvailableCopies <= 0)
                {
                    ModelState.AddModelError(
                        nameof(issue.BookId),
                        "This book is currently unavailable.");

                    await transaction.RollbackAsync();
                    await LoadCreateDropdowns();

                    return View(issue);
                }

                var alreadyIssued =
                    await _context.Issues.AnyAsync(i =>
                        i.BookId == issue.BookId &&
                        i.LibraryUserId == issue.LibraryUserId &&
                        i.ReturnDate == null &&
                        i.Status == "Issued");

                if (alreadyIssued)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "This member already has an active issue for this book.");

                    await transaction.RollbackAsync();
                    await LoadCreateDropdowns();

                    return View(issue);
                }

                book.AvailableCopies--;

                issue.IssueDate = issue.IssueDate.Date;
                issue.DueDate = issue.DueDate.Date;
                issue.ReturnDate = null;
                issue.Status = "Issued";

                _context.Issues.Add(issue);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Success"] =
                    "Book issued successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                    string.Empty,
                    "Unable to issue this book. Please verify the book availability and member status, then try again.");

                await LoadCreateDropdowns();

                return View(issue);
            }
        }

        // =========================================================
        // ADMIN RETURNS BOOK
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Return(int issueId)
        {
            if (issueId <= 0)
            {
                TempData["Error"] = "Invalid issue selected.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                await _inventoryService.ReturnAsync(
                    issueId,
                    userId: 0,
                    isAdmin: true);

                TempData["Success"] = "Book returned successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.GetBaseException().Message;
            }

            return RedirectToAction(nameof(Index));
        }
        // =========================================================
        // BOOK RETURN REQUESTS
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> ReturnRequests()
        {
            var issues = await _context.Issues
                .AsNoTracking()
                .Include(i => i.Book)
                .Include(i => i.LibraryUser)
                .Where(i =>
                    i.ReturnRequestedAt != null &&
                    i.ReturnDate == null &&
                    i.Status == "Issued")
                .OrderBy(i => i.ReturnRequestedAt)
                .ToListAsync();

            return View(issues);
        }

        // =========================================================
        // CONFIRM BOOK RECEIVED
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmReceived(int issueId)
        {
            if (issueId <= 0)
            {
                TempData["Error"] = "Invalid issue selected.";
                return RedirectToAction(nameof(ReturnRequests));
            }

            var issue = await _context.Issues
                .FirstOrDefaultAsync(i =>
                    i.IssueId == issueId &&
                    i.ReturnRequestedAt != null &&
                    i.ReturnDate == null &&
                    i.Status == "Issued");

            if (issue == null)
            {
                TempData["Error"] =
                    "Pending return request not found or the book has already been returned.";

                return RedirectToAction(nameof(ReturnRequests));
            }

            try
            {
                await _inventoryService.ReturnAsync(
                    issueId,
                    userId: 0,
                    isAdmin: true);

                TempData["Success"] =
                    "Book receipt confirmed. Return completed successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] =
                    ex.GetBaseException().Message;
            }

            return RedirectToAction(nameof(ReturnRequests));
        }

        // =========================================================
        // LOAD DROPDOWNS
        // =========================================================

        private async Task LoadCreateDropdowns()
        {
            var books = await _context.Books
                .AsNoTracking()
                .Where(b =>
                    b.IsActive &&
                    b.AvailableCopies > 0)
                .OrderBy(b => b.Title)
                .ToListAsync();

            ViewBag.BookId = new SelectList(
                books,
                "BookId",
                "Title");

            var members = await _context.LibraryUsers
                .AsNoTracking()
                .OrderBy(u => u.FullName)
                .ToListAsync();

            ViewBag.LibraryUserId = new SelectList(
                members,
                "Id",
                "FullName");
        }
    }


}
