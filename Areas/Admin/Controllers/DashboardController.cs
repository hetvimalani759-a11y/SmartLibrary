using Microsoft.AspNetCore.Mvc;
using SmartLibrary.Filters;
using Microsoft.EntityFrameworkCore;

using SmartLibrary.Data;
using System.Linq;

namespace SmartLibrary.Areas.Admin.Controllers
{
    [Area("Admin")]
    [ServiceFilter(typeof(AdminAuthorizeFilter))]
    public class DashboardController : Controller
    {
        private readonly LibraryDbContext _context;

        public DashboardController(LibraryDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            ViewBag.TotalBooks = _context.Books.Count(b => b.IsActive);
            ViewBag.TotalCategories = _context.Categories.Count();
            ViewBag.TotalAuthors = _context.Authors.Count();
            ViewBag.TotalMembers = _context.LibraryUsers.Count();
            // Membership payment statistics
            ViewBag.PaidMemberships = _context.LibraryMemberships
            .Count(m => m.PaymentStatus == "Paid");

            ViewBag.PendingMemberships = _context.LibraryMemberships
            .Count(m => m.PaymentStatus == "Pending");

            ViewBag.TotalMembershipRevenue = _context.LibraryMemberships
            .Where(m => m.PaymentStatus == "Paid")
            .Sum(m => (decimal?)m.Amount) ?? 0m;

            ViewBag.RecentMemberships = _context.LibraryMemberships
            .Include(m => m.LibraryUser)
            .OrderByDescending(m => m.CreatedAt)
            .Take(10)
            .ToList();
            ViewBag.IssuedBooks = _context.Issues.Count(i => i.ReturnDate == null);
            ViewBag.ReturnedBooks = _context.Issues.Count(i => i.ReturnDate != null);

            // Contact Us unread messages notification
            ViewBag.UnreadMessages = _context.ContactMessages .Count(m => !m.IsRead);

            // Recent trends - last 30 days
            var from = DateTime.Now.Date.AddDays(-29);
            var toEx = DateTime.Now.Date.AddDays(1);

            var issuedSeries = _context.Issues
                .Where(i => i.IssueDate >= from && i.IssueDate < toEx)
                .AsEnumerable()
                .GroupBy(i => i.IssueDate.Date)
                .OrderBy(g => g.Key)
                .Select(g => new { Date = g.Key.ToString("yyyy-MM-dd"), Count = g.Count() })
                .ToList();

            var returnedSeries = _context.Issues
                .Where(i => i.ReturnDate != null && i.ReturnDate >= from && i.ReturnDate < toEx)
                .AsEnumerable()
                .GroupBy(i => i.ReturnDate!.Value.Date)
                .OrderBy(g => g.Key)
                .Select(g => new { Date = g.Key.ToString("yyyy-MM-dd"), Count = g.Count() })
                .ToList();

            // Top borrowed books
            var topBooks = _context.Issues
                .Where(i => i.IssueDate >= from && i.IssueDate < toEx)
                .Include(i => i.Book)
                .AsEnumerable()
                .GroupBy(i => i.Book?.Title ?? "Unknown")
                .Select(g => new { Title = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(5)
                .ToList();

            ViewBag.IssuedSeriesJson = System.Text.Json.JsonSerializer.Serialize(issuedSeries);
            ViewBag.ReturnedSeriesJson = System.Text.Json.JsonSerializer.Serialize(returnedSeries);
            ViewBag.TopBooksJson = System.Text.Json.JsonSerializer.Serialize(topBooks);

            return View();
        }
    }
}
