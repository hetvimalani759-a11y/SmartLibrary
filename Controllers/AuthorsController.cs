using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;

namespace SmartLibrary.Controllers
{
    public class AuthorsController : Controller
    {
        private readonly LibraryDbContext _context;

        public AuthorsController(LibraryDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var allAuthors = await _context.Authors
                .AsNoTracking()
                .Select(a => new
                {
                    a.AuthorId,
                    a.Name,
                    a.IsActive
                })
                .ToListAsync();

            Console.WriteLine($"Total Authors: {allAuthors.Count}");

            foreach (var author in allAuthors)
            {
                Console.WriteLine(
                    $"ID: {author.AuthorId}, Name: {author.Name}, Active: {author.IsActive}");
            }

            var authors = await _context.Authors
                .AsNoTracking()
                .Where(a => a.IsActive)
                .OrderBy(a => a.Name)
                .Select(a => new
                {
                    a.AuthorId,
                    a.Name,
                    a.Biography,
                    BookCount = _context.Books.Count(b =>
                        b.AuthorId == a.AuthorId && b.IsActive)
                })
                .ToListAsync();

            Console.WriteLine($"Active Authors: {authors.Count}");

            return View(authors);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (id <= 0)
            {
                return BadRequest();
            }

            var author = await _context.Authors
                .AsNoTracking()
                .FirstOrDefaultAsync(a =>
                    a.AuthorId == id &&
                    a.IsActive);

            if (author == null)
            {
                return NotFound();
            }

            return RedirectToAction(
                "Index",
                "Book",
                new { authorId = author.AuthorId });
        }
    }
}