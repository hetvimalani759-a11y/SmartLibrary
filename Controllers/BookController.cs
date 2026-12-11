using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;
using SmartLibrary.Models;

namespace SmartLibrary.Controllers
{
    public class BookController : Controller
    {
        private readonly LibraryDbContext _context;

        public BookController(LibraryDbContext context)
        {
            _context = context;
        }

        // =========================================================
        // BOOK LIST
        // =========================================================

        public IActionResult Index(
            string? search,
            int? categoryId,
            int? authorId)
        {
            var books = _context.Books
                .Include(b => b.Category)
                .Include(b => b.Author)
                .Where(b => b.IsActive)
                .AsQueryable();

            // =====================================================
            // SEARCH
            // =====================================================

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                books = books.Where(b =>
                    b.Title.Contains(search) ||
                    b.ISBN.Contains(search) ||
                    b.Publisher.Contains(search) ||
                    (b.Author != null &&
                     b.Author.Name.Contains(search)) ||
                    (b.Category != null &&
                     b.Category.CategoryName.Contains(search))
                );
            }

            // =====================================================
            // CATEGORY FILTER
            // =====================================================

            if (categoryId.HasValue)
            {
                books = books.Where(b =>
                    b.CategoryId == categoryId.Value);
            }

            // =====================================================
            // AUTHOR FILTER
            // =====================================================

            if (authorId.HasValue)
            {
                books = books.Where(b =>
                    b.Author != null &&
                    b.Author.AuthorId == authorId.Value);
            }

            // =====================================================
            // VIEWBAG
            // =====================================================

            ViewBag.Search = search;
            ViewBag.CategoryId = categoryId;
            ViewBag.AuthorId = authorId;

            if (categoryId.HasValue)
            {
                ViewBag.CategoryName = _context.Categories
                    .Where(c =>
                        c.CategoryId == categoryId.Value &&
                        c.IsActive)
                    .Select(c => c.CategoryName)
                    .FirstOrDefault();
            }

            if (authorId.HasValue)
            {
                ViewBag.AuthorName = _context.Authors
                    .Where(a =>
                        a.AuthorId == authorId.Value &&
                        a.IsActive)
                    .Select(a => a.Name)
                    .FirstOrDefault();
            }

            // =====================================================
            // FINAL RESULT
            // =====================================================

            var result = books
                .OrderByDescending(b => b.BookId)
                .ToList();

            return View("~/Views/Books/Index.cshtml", result);
        }


        // =========================================================
        // BOOK DETAILS
        // =========================================================

        public IActionResult Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = _context.Books
                .Include(b => b.Category)
                .Include(b => b.Author)
                .FirstOrDefault(b =>
                    b.BookId == id &&
                    b.IsActive);

            if (book == null)
            {
                return NotFound();
            }

            return View("~/Views/Books/Details.cshtml", book);
        }


        // =========================================================
        // SAVE BOOK
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Save(int bookId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Account");
            }

            var book = _context.Books
                .FirstOrDefault(b =>
                    b.BookId == bookId &&
                    b.IsActive);

            if (book == null)
            {
                return NotFound();
            }

            var alreadySaved = _context.SavedBooks
                .Any(s =>
                    s.BookId == bookId &&
                    s.LibraryUserId == userId.Value);

            if (!alreadySaved)
            {
                var savedBook = new SavedBook
                {
                    BookId = bookId,
                    LibraryUserId = userId.Value,
                    SavedAt = DateTime.Now
                };

                _context.SavedBooks.Add(savedBook);
                _context.SaveChanges();

                TempData["Success"] = "Book saved successfully!";
            }
            else
            {
                TempData["Info"] = "Book is already saved.";
            }

            return RedirectToAction("Index", "Home");
        }


        // =========================================================
        // UNSAVE BOOK
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Unsave(int bookId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Account");
            }

            var savedBook = _context.SavedBooks
                .FirstOrDefault(s =>
                    s.BookId == bookId &&
                    s.LibraryUserId == userId.Value);

            if (savedBook != null)
            {
                _context.SavedBooks.Remove(savedBook);
                _context.SaveChanges();

                TempData["Success"] =
                    "Book removed from saved books.";
            }

            return RedirectToAction("Index", "Home");
        }


        // =========================================================
        // SAVED BOOKS
        // =========================================================

        public IActionResult SavedBooks()
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Account");
            }

            var savedBooks = _context.SavedBooks
                .Include(s => s.Book)
                    .ThenInclude(b => b.Category)

                .Include(s => s.Book)
                    .ThenInclude(b => b.Author)

                .Where(s => s.LibraryUserId == userId.Value)

                .Where(s =>
                    s.Book != null &&
                    s.Book.IsActive)

                .OrderByDescending(s => s.SavedAt)

                .Select(s => s.Book!)

                .ToList();

            return View(
                "~/Views/Books/SavedBooks.cshtml",
                savedBooks);
        }
    }
}