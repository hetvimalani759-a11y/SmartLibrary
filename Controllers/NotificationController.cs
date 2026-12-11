using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using SmartLibrary.Data;
using SmartLibrary.Models;

namespace SmartLibrary.Controllers
{
    public class NotificationController : Controller
    {
        private readonly LibraryDbContext _context;

        public NotificationController(LibraryDbContext context)
        {
            _context = context;
        }

        // GET: /Notification
        public async Task<IActionResult> Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            var notes = await _context.Notifications
                .Where(n => n.RecipientUserId == userId.Value)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            return View(notes);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkRead(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            var note = await _context.Notifications.FirstOrDefaultAsync(n => n.NotificationId == id && n.RecipientUserId == userId.Value);
            if (note == null) return NotFound();

            note.ReadAt = DateTime.Now;
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllRead()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            var notes = await _context.Notifications.Where(n => n.RecipientUserId == userId.Value && n.ReadAt == null).ToListAsync();
            foreach (var n in notes) n.ReadAt = DateTime.Now;
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }
    }
}
