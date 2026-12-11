
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using SmartLibrary.Data;
using SmartLibrary.Filters;
using SmartLibrary.Models;

namespace SmartLibrary.Areas.Admin.Controllers
{
    [Area("Admin")]
    [ServiceFilter(typeof(AdminAuthorizeFilter))]
    public class BookController : Controller
    {
        private readonly LibraryDbContext _context;

        public BookController(LibraryDbContext context)
        {
            _context = context;
        }

        // INDEX
        [HttpGet]
        public IActionResult Index()
        {
            var books = _context.Books
                .Include(b => b.Author)
                .Include(b => b.Category)
                .Where(b => b.IsActive)
                .OrderByDescending(b => b.BookId)
                .ToList();

            return View(books);
        }

        // DETAILS
        [HttpGet]
        public IActionResult Details(int id)
        {
            var book = _context.Books
                .Include(b => b.Author)
                .Include(b => b.Category)
                .FirstOrDefault(b => b.BookId == id);

            if (book == null)
            {
                TempData["Error"] = "Book not found.";
                return RedirectToAction(nameof(Index));
            }

            return View(book);
        }

        // CREATE - GET
        [HttpGet]
        public IActionResult Create()
        {
            LoadDropdowns();

            var book = new Book
            {
                IsActive = true,
                TotalCopies = 1,
                AvailableCopies = 1,
                PublicationYear = DateTime.Now.Year
            };

            return View(book);
        }

        // CREATE - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Book book)
        {
            CleanBookText(book);

            ValidateBook(book);

            if (!ModelState.IsValid)
            {
                LoadDropdowns();
                return View(book);
            }

            try
            {
                book.IsActive = true;
                book.AvailableCopies = book.TotalCopies;

                _context.Books.Add(book);
                _context.SaveChanges();

                TempData["Success"] = "Book added successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                ModelState.AddModelError(
                    "",
                    "The book was modified by another user. Please try again.");
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(
                    "",
                    "Unable to save the book. Check the entered information and database constraints.");
            }
            catch (Exception)
            {
                ModelState.AddModelError(
                    "",
                    "An unexpected error occurred while saving the book.");
            }

            LoadDropdowns();
            return View(book);
        }

        // EDIT - GET
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var book = _context.Books
                .FirstOrDefault(b => b.BookId == id);

            if (book == null)
            {
                TempData["Error"] = "Book not found.";
                return RedirectToAction(nameof(Index));
            }

            LoadDropdowns();

            return View(book);
        }

        // EDIT - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, Book model)
        {
            if (id != model.BookId)
                return BadRequest();

            var book = _context.Books
                .FirstOrDefault(b => b.BookId == id);

            if (book == null)
            {
                TempData["Error"] = "Book not found.";
                return RedirectToAction(nameof(Index));
            }

            CleanBookText(model);

            ValidateBook(model, id);

            // Calculate currently issued copies.
            int currentlyIssued = book.TotalCopies - book.AvailableCopies;

            if (currentlyIssued < 0)
                currentlyIssued = 0;

            if (model.TotalCopies < currentlyIssued)
            {
                ModelState.AddModelError(
                    nameof(model.TotalCopies),
                    $"Total copies cannot be less than currently issued copies ({currentlyIssued}).");
            }

            if (!ModelState.IsValid)
            {
                LoadDropdowns();
                return View(model);
            }

            try
            {
                // Update book information.
                book.Title = model.Title;
                book.ISBN = model.ISBN;
                book.Publisher = model.Publisher;
                book.PublicationYear = model.PublicationYear;
                book.Language = model.Language;
                book.Description = model.Description;
                book.CoverImage = model.CoverImage;
                book.AuthorId = model.AuthorId;
                book.CategoryId = model.CategoryId;
                book.IsActive = model.IsActive;

                // Preserve the number of currently issued copies.
                int availableDelta = model.TotalCopies - book.TotalCopies;

                book.TotalCopies = model.TotalCopies;
                book.AvailableCopies += availableDelta;

                if (book.AvailableCopies < 0)
                    book.AvailableCopies = 0;

                if (book.AvailableCopies > book.TotalCopies)
                    book.AvailableCopies = book.TotalCopies;

                _context.SaveChanges();

                TempData["Success"] = "Book updated successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                ModelState.AddModelError(
                    "",
                    "The record was modified by another user. Reload the page and try again.");
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(
                    "",
                    "Unable to update the book. Check the information and database constraints.");
            }
            catch (Exception)
            {
                ModelState.AddModelError(
                    "",
                    "An unexpected error occurred while updating the book.");
            }

            LoadDropdowns();
            return View(model);
        }

        // DELETE - POST (SOFT DELETE)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var book = _context.Books
                .FirstOrDefault(b => b.BookId == id);

            if (book == null)
            {
                TempData["Error"] = "Book not found.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                // Preserve the book and its history.
                book.IsActive = false;

                _context.SaveChanges();

                TempData["Success"] = "Book removed successfully.";
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["Error"] =
                    "The book was modified by another user. Please try again.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] =
                    "Unable to remove this book because of a database constraint.";
            }
            catch (Exception)
            {
                TempData["Error"] =
                    "An unexpected error occurred while removing the book.";
            }

            return RedirectToAction(nameof(Index));
        }

        // CLEAN TEXT INPUTS
        private void CleanBookText(Book book)
        {
            book.Title = book.Title?.Trim() ?? string.Empty;

            book.ISBN = string.IsNullOrWhiteSpace(book.ISBN)
                ? null
                : book.ISBN.Trim();

            book.Publisher = string.IsNullOrWhiteSpace(book.Publisher)
                ? null
                : book.Publisher.Trim();

            book.Language = string.IsNullOrWhiteSpace(book.Language)
                ? null
                : book.Language.Trim();

            book.Description = string.IsNullOrWhiteSpace(book.Description)
                ? null
                : book.Description.Trim();

            book.CoverImage = string.IsNullOrWhiteSpace(book.CoverImage)
                ? null
                : book.CoverImage.Trim();
        }

        // CENTRAL BOOK VALIDATION
        private void ValidateBook(Book book, int? excludeBookId = null)
        {
            // Title validation
            if (string.IsNullOrWhiteSpace(book.Title))
            {
                ModelState.AddModelError(
                    nameof(book.Title),
                    "Please enter book title.");
            }
            else if (book.Title.Length < 2 || book.Title.Length > 200)
            {
                ModelState.AddModelError(
                    nameof(book.Title),
                    "Book title must contain between 2 and 200 characters.");
            }

            // ISBN validation
            ValidateIsbn(book.ISBN);

            // Duplicate ISBN validation
            if (!string.IsNullOrWhiteSpace(book.ISBN))
            {
                string normalizedIsbn = NormalizeIsbn(book.ISBN);

                bool duplicateIsbn = _context.Books
                    .AsEnumerable()
                    .Any(b =>
                        b.BookId != (excludeBookId ?? 0) &&
                        !string.IsNullOrWhiteSpace(b.ISBN) &&
                        NormalizeIsbn(b.ISBN) == normalizedIsbn);

                if (duplicateIsbn)
                {
                    ModelState.AddModelError(
                        nameof(book.ISBN),
                        "This ISBN is already registered for another book.");
                }
            }

            // Publisher validation
            if (book.Publisher?.Length > 100)
            {
                ModelState.AddModelError(
                    nameof(book.Publisher),
                    "Publisher cannot exceed 100 characters.");
            }

            // Language validation
            if (book.Language?.Length > 100)
            {
                ModelState.AddModelError(
                    nameof(book.Language),
                    "Language cannot exceed 100 characters.");
            }

          

        // Publication year validation
        string yearText = Request.Form["PublicationYear"].ToString();

            if (
                yearText.Length != 4 ||
                !yearText.All(char.IsDigit) ||
                book.PublicationYear < 1000 ||
                book.PublicationYear > DateTime.Now.Year
            )
            {
                ModelState.AddModelError(
                    nameof(book.PublicationYear),
                    $"Publication year must be exactly 4 digits and between 1000 and {DateTime.Now.Year}."
                );
            }



            // Total copies validation
            if (book.TotalCopies < 1 || book.TotalCopies > 10000)
            {
                ModelState.AddModelError(
                    nameof(book.TotalCopies),
                    "Total copies must be between 1 and 10000.");
            }

            // Description validation
            if (book.Description?.Length > 1000)
            {
                ModelState.AddModelError(
                    nameof(book.Description),
                    "Description cannot exceed 1000 characters.");
            }

            // Cover image validation
            if (book.CoverImage?.Length > 500)
            {
                ModelState.AddModelError(
                    nameof(book.CoverImage),
                    "Cover image URL cannot exceed 500 characters.");
            }
            else if (!IsValidCoverImageUrl(book.CoverImage))
            {
                ModelState.AddModelError(
                    nameof(book.CoverImage),
                    "Please enter a valid HTTP or HTTPS cover image URL.");
            }

            // Author validation
            bool authorExists = _context.Authors
                .Any(a => a.AuthorId == book.AuthorId && a.IsActive);

            if (!authorExists)
            {
                ModelState.AddModelError(
                    nameof(book.AuthorId),
                    "Please select an active author.");
            }

            // Category validation
            bool categoryExists = _context.Categories
                .Any(c => c.CategoryId == book.CategoryId && c.IsActive);

            if (!categoryExists)
            {
                ModelState.AddModelError(
                    nameof(book.CategoryId),
                    "Please select an active category.");
            }
        }

        // NORMALIZE ISBN
        private string NormalizeIsbn(string isbn)
        {
            return new string(
                isbn.Where(char.IsDigit).ToArray());
        }

        // ISBN VALIDATION
        private void ValidateIsbn(string? isbn)
        {
            if (string.IsNullOrWhiteSpace(isbn))
                return;

            string normalized = isbn
                .Replace("-", "")
                .Replace(" ", "");

            if (normalized.Length != 10 && normalized.Length != 13)
            {
                ModelState.AddModelError(
                    nameof(Book.ISBN),
                    "ISBN must contain exactly 10 or 13 digits. 12 digits are not allowed.");

                return;
            }

            // ISBN-10
            if (normalized.Length == 10)
            {
                int sum = 0;

                for (int i = 0; i < 9; i++)
                {
                    if (!char.IsDigit(normalized[i]))
                    {
                        ModelState.AddModelError(
                            nameof(Book.ISBN),
                            "ISBN-10 must contain digits, with X allowed only as the final character.");

                        return;
                    }

                    sum += (normalized[i] - '0') * (10 - i);
                }

                char last = char.ToUpperInvariant(normalized[9]);

                int lastValue;

                if (last == 'X')
                {
                    lastValue = 10;
                }
                else if (char.IsDigit(last))
                {
                    lastValue = last - '0';
                }
                else
                {
                    ModelState.AddModelError(
                        nameof(Book.ISBN),
                        "Invalid ISBN-10 format.");

                    return;
                }

                sum += lastValue;

                if (sum % 11 != 0)
                {
                    ModelState.AddModelError(
                        nameof(Book.ISBN),
                        "Invalid ISBN-10 check digit.");

                    return;
                }
            }
            // ISBN-13
            else
            {
                if (!normalized.All(char.IsDigit))
                {
                    ModelState.AddModelError(
                        nameof(Book.ISBN),
                        "ISBN-13 must contain digits only.");

                    return;
                }

                int sum = 0;

                for (int i = 0; i < 12; i++)
                {
                    int digit = normalized[i] - '0';

                    sum += digit * (i % 2 == 0 ? 1 : 3);
                }

                int checkDigit = (10 - (sum % 10)) % 10;

                if (checkDigit != normalized[12] - '0')
                {
                    ModelState.AddModelError(
                        nameof(Book.ISBN),
                        "Invalid ISBN-13 check digit.");

                    return;
                }
            }
        }

        // COVER IMAGE URL VALIDATION
        private bool IsValidCoverImageUrl(string? coverImage)
        {
            if (string.IsNullOrWhiteSpace(coverImage))
                return true;

            return Uri.TryCreate(
                       coverImage,
                       UriKind.Absolute,
                       out Uri? uri)
                   && (uri.Scheme == Uri.UriSchemeHttp ||
                       uri.Scheme == Uri.UriSchemeHttps);
        }

        // DROPDOWNS
        private void LoadDropdowns()
        {
            ViewBag.Authors = _context.Authors
                .Where(a => a.IsActive)
                .OrderBy(a => a.Name)
                .ToList();

            ViewBag.Categories = _context.Categories
                .Where(c => c.IsActive)
                .OrderBy(c => c.CategoryName)
                .ToList();
        }
    }
}
