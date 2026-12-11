using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SmartLibrary.Data;
using SmartLibrary.Models;
namespace SmartLibrary.Controllers
{
    public class ContactController : Controller
    {
        private readonly LibraryDbContext _context;
        private readonly ILogger<ContactController> _logger;

        public ContactController(
            LibraryDbContext context,
            ILogger<ContactController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ContactMessage model)
        {
            // The database column is NOT NULL. An omitted subject is therefore
            // stored as an empty string, which is valid and consistent with the
            // existing ContactMessages schema.
            model.Name = model.Name?.Trim() ?? string.Empty;
            model.Email = model.Email?.Trim() ?? string.Empty;
            model.Subject = model.Subject?.Trim() ?? string.Empty;
            model.Message = model.Message?.Trim() ?? string.Empty;

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please correct the highlighted fields and try again.";
                return View(model);
            }

            try
            {
                model.Id = 0;
                model.CreatedAt = DateTime.UtcNow;
                model.IsRead = false;

                _context.ContactMessages.Add(model);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Thank you! Your message has been sent successfully.";
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Failed to save a contact message from {Email}.", model.Email);
                TempData["Error"] = "Message could not be saved. Please try again later.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while saving a contact message.");
                TempData["Error"] = "Message could not be saved. Please try again later.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
