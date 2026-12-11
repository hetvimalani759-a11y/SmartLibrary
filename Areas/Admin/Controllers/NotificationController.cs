
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;
using SmartLibrary.Filters;
using SmartLibrary.Models;

namespace SmartLibrary.Areas.Admin.Controllers
{
    [Area("Admin")]
    [ServiceFilter(typeof(AdminAuthorizeFilter))]
    public class NotificationController : Controller
    {
        private readonly LibraryDbContext _context;

        public NotificationController(LibraryDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var notes = await _context.Notifications
                .AsNoTracking()
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            return View(notes);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkRead(int id)
        {
            try
            {
                var note = await _context.Notifications
                    .FirstOrDefaultAsync(n => n.NotificationId == id);

                if (note == null)
                {
                    TempData["Error"] = $"Notification ID {id} not found.";
                    return RedirectToAction(nameof(Index));
                }

                if (note.ReadAt == null)
                {
                    note.ReadAt = DateTime.Now;

                    int changes = await _context.SaveChangesAsync();

                    TempData["Success"] = changes > 0
                        ? "Notification marked as read."
                        : "Database did not report any changes.";
                }
                else
                {
                    TempData["Success"] = "This notification is already read.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] =
                    "Unable to mark notification as read: " +
                    ex.GetBaseException().Message;
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
