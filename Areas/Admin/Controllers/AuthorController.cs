using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;
using SmartLibrary.Filters;
using SmartLibrary.Models;

namespace SmartLibrary.Areas.Admin.Controllers
{
    [Area("Admin")]
    [ServiceFilter(typeof(AdminAuthorizeFilter))]
    public class AuthorController : Controller
    {
        private readonly LibraryDbContext _context;
        private readonly ILogger<AuthorController> _logger;

        public AuthorController(
            LibraryDbContext context,
            ILogger<AuthorController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // =========================
        // AUTHOR LIST
        // =========================
        [HttpGet]
        public IActionResult Index()
        {
            try
            {
                var authors = _context.Authors
                    .AsNoTracking()
                    .OrderBy(a => a.Name)
                    .ToList();

                return View(authors);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading authors.");

                TempData["Error"] =
                    "Unable to load authors. Please try again.";

                return View(new List<Author>());
            }
        }

        // =========================
        // CREATE - GET
        // =========================
        [HttpGet]
        public IActionResult Create()
        {
            return View(new Author
            {
                IsActive = true,
                CreatedAt = DateTime.Now
            });
        }

        // =========================
        // CREATE - POST
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Author author)
        {
            try
            {
                // Clean input
                author.Name = author.Name?.Trim() ?? string.Empty;
                author.Biography = author.Biography?.Trim();

                // AUTHOR NAME VALIDATION
                if (string.IsNullOrWhiteSpace(author.Name))
                {
                    ModelState.AddModelError(
                        nameof(author.Name),
                        "Author name is required.");
                }
                else
                {
                    if (author.Name.Length < 2 ||
                        author.Name.Length > 150)
                    {
                        ModelState.AddModelError(
                            nameof(author.Name),
                            "Author name must contain 2–150 characters.");
                    }

                    if (!author.Name.Any(char.IsLetter))
                    {
                        ModelState.AddModelError(
                            nameof(author.Name),
                            "Author name must contain at least one letter.");
                    }
                }

                // BIOGRAPHY VALIDATION
                if (author.Biography?.Length > 1000)
                {
                    ModelState.AddModelError(
                        nameof(author.Biography),
                        "Biography cannot exceed 1000 characters.");
                }

                // STOP IF VALIDATION FAILS
                if (!ModelState.IsValid)
                {
                    return View(author);
                }

                // CHECK DUPLICATE AUTHOR
                var existingAuthor = _context.Authors
                    .FirstOrDefault(a =>
                        a.Name != null &&
                        a.Name.ToLower() == author.Name.ToLower());

                if (existingAuthor != null)
                {
                    // REACTIVATE PREVIOUSLY INACTIVE AUTHOR
                    if (!existingAuthor.IsActive)
                    {
                        existingAuthor.IsActive = true;

                        if (!string.IsNullOrWhiteSpace(author.Biography))
                        {
                            existingAuthor.Biography =
                                author.Biography;
                        }

                        _context.SaveChanges();

                        TempData["Success"] =
                            existingAuthor.Name +
                            " was reactivated successfully.";

                        return RedirectToAction(nameof(Index));
                    }

                    ModelState.AddModelError(
                        nameof(author.Name),
                        "An author with this name already exists.");

                    return View(author);
                }

                // SAVE NEW AUTHOR
                author.AuthorId = 0;
                author.IsActive = true;
                author.CreatedAt = DateTime.Now;

                _context.Authors.Add(author);
                _context.SaveChanges();

                TempData["Success"] =
                    "Author added successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Database error while adding author.");

                ModelState.AddModelError(
                    string.Empty,
                    "Database could not save the author. " +
                    "Check the database error in Visual Studio Output.");

                return View(author);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AUTHOR CREATE FAILED");

                ModelState.AddModelError(
                    string.Empty,
                    "AUTHOR ERROR: " + ex.GetBaseException().Message);

                return View(author);
            }
        }

        // =========================
        // EDIT - GET
        // =========================
        [HttpGet]
        public IActionResult Edit(int id)
        {
            try
            {
                var author = _context.Authors
                    .AsNoTracking()
                    .FirstOrDefault(a => a.AuthorId == id);

                if (author == null)
                {
                    TempData["Error"] = "Author not found.";

                    return RedirectToAction(nameof(Index));
                }

                return View(author);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading author {AuthorId}.", id);

                TempData["Error"] =
                    "Unable to load author details.";

                return RedirectToAction(nameof(Index));
            }
        }

        // =========================
        // EDIT - POST
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(
            int AuthorId,
            string? Name,
            string? Biography)
        {
            Name = Name?.Trim() ?? string.Empty;
            Biography = Biography?.Trim();

            try
            {
                if (AuthorId <= 0)
                {
                    TempData["Error"] = "Invalid Author ID.";

                    return RedirectToAction(nameof(Index));
                }

                var existingAuthor = _context.Authors
                    .FirstOrDefault(a => a.AuthorId == AuthorId);

                if (existingAuthor == null)
                {
                    TempData["Error"] = "Author not found.";

                    return RedirectToAction(nameof(Index));
                }

                // AUTHOR NAME VALIDATION
                if (string.IsNullOrWhiteSpace(Name))
                {
                    ModelState.AddModelError(
                        nameof(Name),
                        "Author name is required.");
                }
                else
                {
                    if (Name.Length < 2 || Name.Length > 150)
                    {
                        ModelState.AddModelError(
                            nameof(Name),
                            "Author name must contain 2–150 characters.");
                    }

                    if (!Name.Any(char.IsLetter))
                    {
                        ModelState.AddModelError(
                            nameof(Name),
                            "Author name must contain at least one letter.");
                    }
                }

                // BIOGRAPHY VALIDATION
                if (Biography?.Length > 1000)
                {
                    ModelState.AddModelError(
                        nameof(Biography),
                        "Biography cannot exceed 1000 characters.");
                }

                // DUPLICATE AUTHOR CHECK
                if (!string.IsNullOrWhiteSpace(Name))
                {
                    bool duplicateExists = _context.Authors
                        .Any(a =>
                            a.AuthorId != AuthorId &&
                            a.Name != null &&
                            a.Name.ToLower() == Name.ToLower());

                    if (duplicateExists)
                    {
                        ModelState.AddModelError(
                            nameof(Name),
                            "Another author with this name already exists.");
                    }
                }

                // RETURN IF VALIDATION FAILS
                if (!ModelState.IsValid)
                {
                    var model = new Author
                    {
                        AuthorId = AuthorId,
                        Name = Name,
                        Biography = Biography,
                        IsActive = existingAuthor.IsActive,
                        CreatedAt = existingAuthor.CreatedAt
                    };

                    return View(model);
                }

                // UPDATE AUTHOR
                existingAuthor.Name = Name;
                existingAuthor.Biography = Biography;

                _context.SaveChanges();

                TempData["Success"] =
                    "Author updated successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "Database error updating author {AuthorId}.",
                    AuthorId);

                ModelState.AddModelError(
                    string.Empty,
                    "Database could not update this author.");

                return View(new Author
                {
                    AuthorId = AuthorId,
                    Name = Name ?? string.Empty,
                    Biography = Biography
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error updating author {AuthorId}.",
                    AuthorId);

                ModelState.AddModelError(
                    string.Empty,
                    "Unable to update author. Please try again.");

                return View(new Author
                {
                    AuthorId = AuthorId,
                    Name = Name ?? string.Empty,
                    Biography = Biography
                });
            }
        }

        // =========================
        // DETAILS
        // =========================
        [HttpGet]
        public IActionResult Details(int id)
        {
            try
            {
                var author = _context.Authors
                    .AsNoTracking()
                    .FirstOrDefault(a => a.AuthorId == id);

                if (author == null)
                {
                    TempData["Error"] = "Author not found.";

                    return RedirectToAction(nameof(Index));
                }

                return View(author);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading author details.");

                TempData["Error"] =
                    "Unable to load author details.";

                return RedirectToAction(nameof(Index));
            }
        }

        // =========================
        // DELETE - PERMANENT DELETE
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            try
            {
                var author = _context.Authors
                    .FirstOrDefault(a => a.AuthorId == id);

                if (author == null)
                {
                    TempData["Error"] = "Author not found.";

                    return RedirectToAction(nameof(Index));
                }

                // CHECK ALL BOOKS, INCLUDING INACTIVE BOOKS
                bool hasBooks = _context.Books
                    .Any(b => b.AuthorId == id);

                if (hasBooks)
                {
                    TempData["Error"] =
                        "This author cannot be deleted because books are linked to this author.";

                    return RedirectToAction(nameof(Index));
                }

                // PERMANENT DELETE
                _context.Authors.Remove(author);
                _context.SaveChanges();

                TempData["Success"] =
                    "Author deleted permanently from the database.";
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "Database error deleting author {AuthorId}.",
                    id);

                TempData["Error"] =
                    "Unable to delete author because a database relationship prevents deletion.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error deleting author {AuthorId}.",
                    id);

                TempData["Error"] =
                    "Unable to delete author. Please try again.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
