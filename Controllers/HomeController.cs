using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;

namespace SmartLibrary.Controllers
{
    public class HomeController : Controller
    {
        private readonly LibraryDbContext _context;

        public HomeController(LibraryDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            // =========================
            // ACTIVE CATEGORIES
            // =========================

            var categories = _context.Categories
                .Where(c => c.IsActive)
                .OrderBy(c => c.CategoryName)
                .ToList();

            ViewBag.Categories = categories;


            // =========================
            // BOOK COUNT PER CATEGORY
            // =========================

            var categoryBookCounts = _context.Books
                .Where(b => b.IsActive)
                .GroupBy(b => b.CategoryId)
                .Select(g => new
                {
                    CategoryId = g.Key,
                    Count = g.Count()
                })
                .ToDictionary(
                    x => x.CategoryId,
                    x => x.Count
                );

            ViewBag.CategoryBookCounts = categoryBookCounts;


            // =========================
            // POPULAR BOOKS
            // =========================

            var popularBooks = _context.Books
                .Include(b => b.Category)
                .Include(b => b.Author)
                .Where(b => b.IsActive)
                .OrderByDescending(b => b.BookId)
                .Take(4)
                .ToList();

            ViewBag.PopularBooks = popularBooks;
            var userId = HttpContext.Session.GetInt32("UserId");

            var savedBookIds = new List<int>();

            if (userId.HasValue)
            {
                savedBookIds = _context.SavedBooks
                    .Where(s => s.LibraryUserId == userId.Value)
                    .Select(s => s.BookId)
                    .ToList();
            }

            ViewBag.SavedBookIds = savedBookIds;

            // =========================
            // STATISTICS
            // =========================

            ViewBag.TotalBooks = _context.Books
                .Count(b => b.IsActive);

            ViewBag.TotalMembers = _context.LibraryUsers
                .Count();

            ViewBag.TotalAuthors = _context.Books
                .Where(b => b.IsActive && b.Author != null)
                .Select(b => b.Author.AuthorId)
                .Distinct()
                .Count();

            ViewBag.TotalCategories = _context.Categories
                .Count(c => c.IsActive);


            return View();
        }
    }
}