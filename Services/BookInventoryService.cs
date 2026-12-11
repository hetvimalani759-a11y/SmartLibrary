
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SmartLibrary.Data;
using SmartLibrary.Models;

namespace SmartLibrary.Services
{
    public class BookInventoryService
    {
        private readonly LibraryDbContext _context;
        private readonly IEmailService _emailService;

        public BookInventoryService(
            LibraryDbContext context,
            IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        public async Task<Issue> BorrowAsync(
            int userId,
            int bookId,
            int loanDays = 14)
        {
            if (userId <= 0)
                throw new ArgumentException("Invalid user ID.");

            if (bookId <= 0)
                throw new ArgumentException("Invalid book ID.");

            if (loanDays < 1)
                loanDays = 14;

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var book = await _context.Books
                    .FirstOrDefaultAsync(b =>
                        b.BookId == bookId && b.IsActive);

                if (book == null)
                    throw new InvalidOperationException(
                        "Book not found or inactive.");

                if (book.AvailableCopies <= 0)
                    throw new InvalidOperationException(
                        "This book is currently unavailable.");

                var alreadyIssued = await _context.Issues
                    .AnyAsync(i =>
                        i.LibraryUserId == userId &&
                        i.ReturnDate == null &&
                        i.Status == "Issued");

                if (alreadyIssued)
                    throw new InvalidOperationException(
                        "You must return your currently borrowed book before borrowing another.");

                if (book.AvailableCopies > book.TotalCopies)
                    throw new InvalidOperationException(
                        "Inventory data is inconsistent. Please contact the administrator.");

                book.AvailableCopies--;

                var now = DateTime.Now;

                var issue = new Issue
                {
                    BookId = bookId,
                    LibraryUserId = userId,
                    IssueDate = now,
                    DueDate = now.AddDays(loanDays),
                    Status = "Issued"
                };

                _context.Issues.Add(issue);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                await CreateNotificationSafelyAsync(
                    userId,
                    "Book Borrowed",
                    $"You have borrowed '{book.Title}' (Issue ID: {issue.IssueId}). Due on {issue.DueDate:d}.",
                    "Borrow",
                    issue.IssueId,
                    "SmartLibrary - Book Borrowed");

                return issue;
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync();

                throw new InvalidOperationException(
                    "The book was updated by another process. Please try again.");
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

     
public decimal CalculateOverdueFine(Issue issue, DateTime? asOfDate = null)
        {
            if (issue == null)
                throw new ArgumentNullException(nameof(issue));

            // Fine calculation માટે return date અથવા આજની તારીખ લો.
            var calculationDate = (issue.ReturnDate ?? asOfDate ?? DateTime.Now).Date;
            var dueDate = issue.DueDate.Date;

            // Due date સુધી કોઈ fine નહીં.
            if (calculationDate <= dueDate)
                return 0m;

            var overdueDays = (calculationDate - dueDate).Days;

            return overdueDays * 10m;
        }
        public int CalculateOverdueDays(Issue issue, DateTime? asOfDate = null) { if (issue == null) throw new ArgumentNullException(nameof(issue)); var calculationDate = (issue.ReturnDate ?? asOfDate ?? DateTime.Now).Date; var dueDate = issue.DueDate.Date; if (calculationDate <= dueDate) return 0; return (calculationDate - dueDate).Days; }

        public async Task ReturnAsync(
            int issueId,
            int userId,
            bool isAdmin = false)
        {
            if (issueId <= 0)
                throw new ArgumentException("Invalid issue ID.");

            if (!isAdmin && userId <= 0)
                throw new ArgumentException("Invalid user ID.");

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var issue = await _context.Issues
                    .Include(i => i.Book)
                    .FirstOrDefaultAsync(i => i.IssueId == issueId);

                if (issue == null)
                    throw new InvalidOperationException(
                        "Issue record not found.");

                if (!isAdmin && issue.LibraryUserId != userId)
                    throw new UnauthorizedAccessException(
                        "You are not authorized to return this issue.");

                if (issue.ReturnDate != null ||
                    issue.Status == "Returned")
                {
                    throw new InvalidOperationException(
                        "This book has already been returned.");
                }

                var book = issue.Book;

                if (book == null)
                    throw new InvalidOperationException(
                        "The book linked to this issue was not found.");

                if (book.AvailableCopies < 0 ||
                    book.AvailableCopies >= book.TotalCopies)
                {
                    throw new InvalidOperationException(
                        "Inventory data is inconsistent. Please contact the administrator.");
                }

                var returnDate = DateTime.Now;

                issue.OverdueDays = CalculateOverdueDays(issue, returnDate);
                issue.OverdueFine = CalculateOverdueFine(issue, returnDate);

                issue.FinePaymentStatus = issue.OverdueFine > 0
                    ? "Pending"
                    : "NotRequired";

                issue.ReturnDate = returnDate;
                issue.Status = "Returned";

                book.AvailableCopies++;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                await CreateNotificationSafelyAsync(
                    issue.LibraryUserId,
                    "Book Returned",
                    $"You have returned '{book.Title}' (Issue ID: {issue.IssueId}).",
                    "Return",
                    issue.IssueId,
                    "SmartLibrary - Book Returned");
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync();

                throw new InvalidOperationException(
                    "The book was changed by another process. Please try again.");
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private async Task CreateNotificationSafelyAsync(
            int userId,
            string title,
            string message,
            string type,
            int relatedId,
            string emailSubject)
        {
            try
            {
                var note = new Notification
                {
                    RecipientUserId = userId,
                    Title = title,
                    Message = message,
                    Type = type,
                    RelatedId = relatedId,
                    CreatedAt = DateTime.Now
                };

                _context.Notifications.Add(note);
                await _context.SaveChangesAsync();

                var email = await _context.LibraryUsers
                    .Where(u => u.Id == userId)
                    .Select(u => u.Email)
                    .FirstOrDefaultAsync();

                if (!string.IsNullOrWhiteSpace(email))
                {
                    await _emailService.SendNotificationEmailAsync(
                        email: email,
                        subject: emailSubject,
                        body: message);
                }
            }
            catch
            {
            }
        }
    }
}

