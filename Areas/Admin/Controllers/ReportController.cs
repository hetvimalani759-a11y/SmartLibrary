using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SmartLibrary.Data;
using SmartLibrary.Filters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SmartLibrary.Areas.Admin.Controllers
{
    [Area("Admin")]
    [ServiceFilter(typeof(AdminAuthorizeFilter))]
    public class ReportController : Controller
    {
        private readonly LibraryDbContext _context;

        public ReportController(LibraryDbContext context)
        {
            _context = context;
        }

        // ============================================
        // REPORT TYPES
        // ============================================

        private List<string> GetReportTypes()
        {
            return new List<string>
            {
                "All",
                "Issued Books",
                "Returned Books",
                "Overdue Books",
                "Book-wise Borrowing",
                "Member-wise Borrowing",
                "Category-wise Borrowing",
                "Authors",
                "Books",
                "Members"
            };
        }

        // ============================================
        // REPORT INDEX - GET
        // ============================================

        [HttpGet]
        public IActionResult Index()
        {
            var fromDate = DateTime.Today.AddDays(-30);
            var toDate = DateTime.Today;

            LoadReportData(fromDate, toDate, "All");

            return View(new
            {
                From = fromDate,
                To = toDate,
                ReportType = "All"
            });
        }

        // ============================================
        // REPORT INDEX - POST
        // ============================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(
            DateTime from,
            DateTime to,
            string reportType)
        {
            var fromDate = from.Date;
            var toDate = to.Date;

            if (fromDate > toDate)
            {
                ModelState.AddModelError(
                    "from",
                    "From date cannot be after To date.");

                LoadReportData(
                    DateTime.Today.AddDays(-30),
                    DateTime.Today,
                    "All");

                return View(new
                {
                    From = fromDate,
                    To = toDate,
                    ReportType = reportType
                });
            }

            if (string.IsNullOrWhiteSpace(reportType) ||
                !GetReportTypes().Contains(reportType))
            {
                reportType = "All";
            }

            LoadReportData(fromDate, toDate, reportType);

            return View(new
            {
                From = fromDate,
                To = toDate,
                ReportType = reportType
            });
        }

        // ============================================
        // LOAD REPORT DATA
        // ============================================

        private void LoadReportData(
            DateTime fromDate,
            DateTime toDate,
            string reportType)
        {
            var toExclusive = toDate.Date.AddDays(1);

            ViewBag.ReportTypes = GetReportTypes();
            ViewBag.From = fromDate.ToString("yyyy-MM-dd");
            ViewBag.To = toDate.ToString("yyyy-MM-dd");
            ViewBag.ReportType = reportType;

            ViewBag.TotalIssued = _context.Issues.Count(i =>
                i.IssueDate >= fromDate &&
                i.IssueDate < toExclusive);

            ViewBag.TotalReturned = _context.Issues.Count(i =>
                i.ReturnDate != null &&
                i.ReturnDate >= fromDate &&
                i.ReturnDate < toExclusive);

            ViewBag.ActiveIssued = _context.Issues.Count(i =>
                i.ReturnDate == null);

            var issuedSeries = _context.Issues
                .AsNoTracking()
                .Where(i =>
                    i.IssueDate >= fromDate &&
                    i.IssueDate < toExclusive)
                .AsEnumerable()
                .GroupBy(i => i.IssueDate.Date)
                .OrderBy(g => g.Key)
                .Select(g => new
                {
                    Date = g.Key.ToString("yyyy-MM-dd"),
                    Count = g.Count()
                })
                .ToList();

            ViewBag.IssuedSeriesJson =
                System.Text.Json.JsonSerializer.Serialize(issuedSeries);

            var returnedSeries = _context.Issues
                .AsNoTracking()
                .Where(i =>
                    i.ReturnDate != null &&
                    i.ReturnDate >= fromDate &&
                    i.ReturnDate < toExclusive)
                .AsEnumerable()
                .GroupBy(i => i.ReturnDate!.Value.Date)
                .OrderBy(g => g.Key)
                .Select(g => new
                {
                    Date = g.Key.ToString("yyyy-MM-dd"),
                    Count = g.Count()
                })
                .ToList();

            ViewBag.ReturnedSeriesJson =
                System.Text.Json.JsonSerializer.Serialize(returnedSeries);

            var bookBorrow = _context.Issues
                .AsNoTracking()
                .Where(i =>
                    i.IssueDate >= fromDate &&
                    i.IssueDate < toExclusive)
                .Include(i => i.Book)
                .AsEnumerable()
                .GroupBy(i => new
                {
                    i.BookId,
                    Title = i.Book?.Title ?? "Unknown"
                })
                .Select(g => new
                {
                    Title = g.Key.Title,
                    Count = g.Count()
                })
                .OrderByDescending(x => x.Count)
                .Take(10)
                .ToList();

            ViewBag.BookBorrowJson =
                System.Text.Json.JsonSerializer.Serialize(bookBorrow);

            var memberBorrow = _context.Issues
                .AsNoTracking()
                .Where(i =>
                    i.IssueDate >= fromDate &&
                    i.IssueDate < toExclusive)
                .Include(i => i.LibraryUser)
                .AsEnumerable()
                .GroupBy(i => new
                {
                    i.LibraryUserId,
                    Name = i.LibraryUser?.FullName ?? "Unknown"
                })
                .Select(g => new
                {
                    Name = g.Key.Name,
                    Count = g.Count()
                })
                .OrderByDescending(x => x.Count)
                .Take(10)
                .ToList();

            ViewBag.MemberBorrowJson =
                System.Text.Json.JsonSerializer.Serialize(memberBorrow);

            var categoryBorrow = _context.Issues
                .AsNoTracking()
                .Where(i =>
                    i.IssueDate >= fromDate &&
                    i.IssueDate < toExclusive)
                .Include(i => i.Book)
                .ThenInclude(b => b.Category)
                .AsEnumerable()
                .GroupBy(i =>
                    i.Book?.Category?.CategoryName ?? "Uncategorized")
                .Select(g => new
                {
                    Category = g.Key,
                    Count = g.Count()
                })
                .OrderByDescending(x => x.Count)
                .ToList();

            ViewBag.CategoryBorrowJson =
                System.Text.Json.JsonSerializer.Serialize(categoryBorrow);

            object tableData;

            switch (reportType)
            {
                case "Issued Books":

                    tableData = _context.Issues
                        .AsNoTracking()
                        .Where(i =>
                            i.ReturnDate == null &&
                            i.IssueDate >= fromDate &&
                            i.IssueDate < toExclusive)
                        .Include(i => i.Book)
                        .Include(i => i.LibraryUser)
                        .OrderByDescending(i => i.IssueDate)
                        .ToList();

                    break;

                case "Returned Books":

                    tableData = _context.Issues
                        .AsNoTracking()
                        .Where(i =>
                            i.ReturnDate != null &&
                            i.ReturnDate >= fromDate &&
                            i.ReturnDate < toExclusive)
                        .Include(i => i.Book)
                        .Include(i => i.LibraryUser)
                        .OrderByDescending(i => i.ReturnDate)
                        .ToList();

                    break;

                case "Overdue Books":

                    tableData = _context.Issues
                        .AsNoTracking()
                        .Where(i =>
                            i.ReturnDate == null &&
                            i.DueDate < DateTime.Today)
                        .Include(i => i.Book)
                        .Include(i => i.LibraryUser)
                        .OrderBy(i => i.DueDate)
                        .ToList();

                    break;

                case "Book-wise Borrowing":

                    tableData = bookBorrow;
                    break;

                case "Member-wise Borrowing":

                    tableData = memberBorrow;
                    break;

                case "Category-wise Borrowing":

                    tableData = categoryBorrow;
                    break;

                case "Authors":

                    tableData = _context.Authors
                        .AsNoTracking()
                        .Where(a => a.IsActive)
                        .OrderBy(a => a.Name)
                        .ToList();

                    break;

                case "Books":

                    tableData = _context.Books
                        .AsNoTracking()
                        .Where(b => b.IsActive)
                        .Include(b => b.Author)
                        .Include(b => b.Category)
                        .OrderBy(b => b.Title)
                        .ToList();

                    break;

                case "Members":

                    tableData = _context.LibraryUsers
                        .AsNoTracking()
                        .Where(u => u.IsActive)
                        .OrderBy(u => u.FullName)
                        .ToList();

                    break;

                default:

                    tableData = _context.Issues
                        .AsNoTracking()
                        .Where(i =>
                            i.IssueDate >= fromDate &&
                            i.IssueDate < toExclusive)
                        .Include(i => i.Book)
                        .Include(i => i.LibraryUser)
                        .OrderByDescending(i => i.IssueDate)
                        .ToList();

                    break;
            }

            ViewBag.TableData = tableData;
        }

        // ============================================
        // EXPORT CSV
        // ============================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ExportCsv(
            DateTime from,
            DateTime to,
            string reportType)
        {
            var fromDate = from.Date;
            var toDate = to.Date;
            var toExclusive = toDate.AddDays(1);

            if (fromDate > toDate)
            {
                return BadRequest("Invalid date range.");
            }

            if (string.IsNullOrWhiteSpace(reportType) ||
                !GetReportTypes().Contains(reportType))
            {
                reportType = "All";
            }

            var sb = new StringBuilder();

            if (reportType == "Books")
            {
                sb.AppendLine(
                    "BookId,Title,Author,Category,TotalCopies,AvailableCopies,IsActive");

                var books = _context.Books
                    .AsNoTracking()
                    .Include(b => b.Author)
                    .Include(b => b.Category)
                    .OrderBy(b => b.Title)
                    .ToList();

                foreach (var b in books)
                {
                    sb.AppendLine(string.Join(",",
                        Csv(b.BookId),
                        Csv(b.Title),
                        Csv(b.Author?.Name),
                        Csv(b.Category?.CategoryName),
                        Csv(b.TotalCopies),
                        Csv(b.AvailableCopies),
                        Csv(b.IsActive)));
                }
            }
            else if (reportType == "Members")
            {
                sb.AppendLine(
                    "Id,FullName,Email,Phone,Username,IsActive,CreatedAt");

                var users = _context.LibraryUsers
                    .AsNoTracking()
                    .OrderBy(u => u.FullName)
                    .ToList();

                foreach (var u in users)
                {
                    sb.AppendLine(string.Join(",",
                        Csv(u.Id),
                        Csv(u.FullName),
                        Csv(u.Email),
                        Csv(u.Phone),
                        Csv(u.Username),
                        Csv(u.IsActive),
                        Csv(u.CreatedAt.ToString("yyyy-MM-dd"))));
                }
            }
            else if (reportType == "Authors")
            {
                sb.AppendLine(
                    "AuthorId,Name,Biography,IsActive,CreatedAt");

                var authors = _context.Authors
                    .AsNoTracking()
                    .OrderBy(a => a.Name)
                    .ToList();

                foreach (var a in authors)
                {
                    sb.AppendLine(string.Join(",",
                        Csv(a.AuthorId),
                        Csv(a.Name),
                        Csv(a.Biography),
                        Csv(a.IsActive),
                        Csv(a.CreatedAt.ToString("yyyy-MM-dd"))));
                }
            }
            else if (reportType == "Book-wise Borrowing")
            {
                sb.AppendLine("Book,Borrowings");

                var data = _context.Issues
                    .AsNoTracking()
                    .Where(i =>
                        i.IssueDate >= fromDate &&
                        i.IssueDate < toExclusive)
                    .Include(i => i.Book)
                    .AsEnumerable()
                    .GroupBy(i => i.Book?.Title ?? "Unknown")
                    .Select(g => new
                    {
                        Book = g.Key,
                        Count = g.Count()
                    })
                    .OrderByDescending(x => x.Count)
                    .ToList();

                foreach (var item in data)
                {
                    sb.AppendLine(
                        $"{Csv(item.Book)},{Csv(item.Count)}");
                }
            }
            else if (reportType == "Member-wise Borrowing")
            {
                sb.AppendLine("Member,Borrowings");

                var data = _context.Issues
                    .AsNoTracking()
                    .Where(i =>
                        i.IssueDate >= fromDate &&
                        i.IssueDate < toExclusive)
                    .Include(i => i.LibraryUser)
                    .AsEnumerable()
                    .GroupBy(i => i.LibraryUser?.FullName ?? "Unknown")
                    .Select(g => new
                    {
                        Member = g.Key,
                        Count = g.Count()
                    })
                    .OrderByDescending(x => x.Count)
                    .ToList();

                foreach (var item in data)
                {
                    sb.AppendLine(
                        $"{Csv(item.Member)},{Csv(item.Count)}");
                }
            }
            else if (reportType == "Category-wise Borrowing")
            {
                sb.AppendLine("Category,Borrowings");

                var data = _context.Issues
                    .AsNoTracking()
                    .Where(i =>
                        i.IssueDate >= fromDate &&
                        i.IssueDate < toExclusive)
                    .Include(i => i.Book)
                    .ThenInclude(b => b.Category)
                    .AsEnumerable()
                    .GroupBy(i =>
                        i.Book?.Category?.CategoryName ?? "Uncategorized")
                    .Select(g => new
                    {
                        Category = g.Key,
                        Count = g.Count()
                    })
                    .OrderByDescending(x => x.Count)
                    .ToList();

                foreach (var item in data)
                {
                    sb.AppendLine(
                        $"{Csv(item.Category)},{Csv(item.Count)}");
                }
            }
            else
            {
                sb.AppendLine(
                    "IssueId,Book,Member,IssueDate,DueDate,ReturnDate,Status");

                var issuesQuery = _context.Issues
                    .AsNoTracking()
                    .Include(i => i.Book)
                    .Include(i => i.LibraryUser)
                    .AsQueryable();

                if (reportType == "Returned Books")
                {
                    issuesQuery = issuesQuery.Where(i =>
                        i.ReturnDate.HasValue &&
                        i.ReturnDate.Value >= fromDate &&
                        i.ReturnDate.Value < toExclusive);
                }
                else if (reportType == "Overdue Books")
                {
                    issuesQuery = issuesQuery.Where(i =>
                        i.ReturnDate == null &&
                        i.DueDate < DateTime.Today);
                }
                else if (reportType == "Issued Books")
                {
                    issuesQuery = issuesQuery.Where(i =>
                        i.ReturnDate == null &&
                        i.IssueDate >= fromDate &&
                        i.IssueDate < toExclusive);
                }
                else
                {
                    issuesQuery = issuesQuery.Where(i =>
                        i.IssueDate >= fromDate &&
                        i.IssueDate < toExclusive);
                }

                var issues = issuesQuery
                    .OrderByDescending(i => i.IssueDate)
                    .ToList();

                foreach (var item in issues)
                {
                    var status = item.ReturnDate.HasValue
                        ? "Returned"
                        : item.DueDate.Date < DateTime.Today
                            ? "Overdue"
                            : "Issued";

                    sb.AppendLine(string.Join(",",
                        Csv(item.IssueId),
                        Csv(item.Book?.Title),
                        Csv(item.LibraryUser?.FullName),
                        Csv(item.IssueDate.ToString("yyyy-MM-dd")),
                        Csv(item.DueDate.ToString("yyyy-MM-dd")),
                        Csv(item.ReturnDate?.ToString("yyyy-MM-dd") ?? ""),
                        Csv(status)));
                }
            }

            var bytes = Encoding.UTF8.GetPreamble()
                .Concat(Encoding.UTF8.GetBytes(sb.ToString()))
                .ToArray();

            var safeType = SafeFileName(reportType);

            return File(
                bytes,
                "text/csv; charset=utf-8",
                $"SmartLibrary_{safeType}_{fromDate:yyyyMMdd}_{toDate:yyyyMMdd}.csv");
        }

        // ============================================
        // EXPORT PDF
        // ============================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ExportPdf(
            DateTime from,
            DateTime to,
            string reportType,
            string periodType = "custom")
        {
            try
            {
                var fromDate = from.Date;
                var toDate = to.Date;
                var toExclusive = toDate.AddDays(1);

                if (fromDate > toDate)
                {
                    return BadRequest("Invalid report date range.");
                }

                if (string.IsNullOrWhiteSpace(reportType) ||
                    !GetReportTypes().Contains(reportType))
                {
                    reportType = "All";
                }

                var totalIssued = _context.Issues.Count(i =>
                    i.IssueDate >= fromDate &&
                    i.IssueDate < toExclusive);

                var totalReturned = _context.Issues.Count(i =>
                    i.ReturnDate.HasValue &&
                    i.ReturnDate.Value >= fromDate &&
                    i.ReturnDate.Value < toExclusive);

                var activeIssued = _context.Issues.Count(i =>
                    !i.ReturnDate.HasValue);

                var overdueCount = _context.Issues.Count(i =>
                    !i.ReturnDate.HasValue &&
                    i.DueDate < DateTime.Today);

                var document = Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4.Landscape());
                        page.Margin(30);

                        page.DefaultTextStyle(x =>
                            x.FontFamily("Lato")
                             .FontSize(9)
                             .FontColor("#243B5A"));

                        // HEADER
                        page.Header().Column(header =>
                        {
                            header.Item()
                                .Background("#092957")
                                .Padding(18)
                                .Row(row =>
                                {
                                    row.RelativeItem().Column(col =>
                                    {
                                        col.Item()
                                            .Text("SMARTLIBRARY")
                                            .FontSize(23)
                                            .Bold()
                                            .FontColor("#FFFFFF");

                                        col.Item()
                                            .PaddingTop(4)
                                            .Text("LIBRARY MANAGEMENT SYSTEM")
                                            .FontSize(9)
                                            .FontColor("#D9E8FF");
                                    });

                                    row.ConstantItem(210)
                                        .AlignRight()
                                        .AlignMiddle()
                                        .Text("OFFICIAL REPORT")
                                        .FontSize(12)
                                        .Bold()
                                        .FontColor("#FFFFFF");
                                });

                            header.Item().PaddingTop(16).Row(row =>
                            {
                                row.RelativeItem().Column(col =>
                                {
                                    col.Item()
                                        .Text(reportType.ToUpperInvariant())
                                        .FontSize(17)
                                        .Bold()
                                        .FontColor("#123B75");

                                    col.Item()
                                        .PaddingTop(4)
                                        .Text(
                                            $"Reporting Period: {fromDate:dd MMM yyyy} - {toDate:dd MMM yyyy}")
                                        .FontSize(9)
                                        .FontColor("#647A98");
                                });

                                row.ConstantItem(180)
                                    .AlignRight()
                                    .AlignMiddle()
                                    .Text($"Generated: {DateTime.Now:dd MMM yyyy}")
                                    .FontSize(9)
                                    .FontColor("#647A98");
                            });

                            header.Item()
                                .PaddingTop(12)
                                .LineHorizontal(1)
                                .LineColor("#DCE7F5");
                        });

                        // CONTENT
                        page.Content().PaddingVertical(18).Column(content =>
                        {
                            content.Spacing(16);

                            content.Item().Row(row =>
                            {
                                AddSummaryCard(row, "TOTAL ISSUED",
                                    totalIssued.ToString(), "#1769FF");

                                AddSummaryCard(row, "TOTAL RETURNED",
                                    totalReturned.ToString(), "#10A982");

                                AddSummaryCard(row, "CURRENTLY ISSUED",
                                    activeIssued.ToString(), "#7758F5");

                                AddSummaryCard(row, "OVERDUE BOOKS",
                                    overdueCount.ToString(), "#F04465");
                            });

                            content.Item()
                                .Text("REPORT DETAILS")
                                .FontSize(12)
                                .Bold()
                                .FontColor("#123B75");

                            switch (reportType)
                            {
                                case "Members":
                                    {
                                        var members = _context.LibraryUsers
                                            .AsNoTracking()
                                            .Where(u => u.IsActive)
                                            .OrderBy(u => u.FullName)
                                            .ToList();

                                        content.Item().Table(table =>
                                        {
                                            table.ColumnsDefinition(columns =>
                                            {
                                                columns.ConstantColumn(45);
                                                columns.RelativeColumn(2);
                                                columns.RelativeColumn(2);
                                                columns.RelativeColumn(1.3f);
                                                columns.RelativeColumn(1.5f);
                                                columns.RelativeColumn(1);
                                            });

                                            table.Header(header =>
                                            {
                                                PdfTableCell(header.Cell(), "ID", true);
                                                PdfTableCell(header.Cell(), "FULL NAME", true);
                                                PdfTableCell(header.Cell(), "EMAIL", true);
                                                PdfTableCell(header.Cell(), "PHONE", true);
                                                PdfTableCell(header.Cell(), "USERNAME", true);
                                                PdfTableCell(header.Cell(), "STATUS", true);
                                            });

                                            foreach (var member in members)
                                            {
                                                PdfTableCell(table.Cell(),
                                                    member.Id.ToString());

                                                PdfTableCell(table.Cell(),
                                                    member.FullName ?? "-");

                                                PdfTableCell(table.Cell(),
                                                    member.Email ?? "-");

                                                PdfTableCell(table.Cell(),
                                                    member.Phone ?? "-");

                                                PdfTableCell(table.Cell(),
                                                    member.Username ?? "-");

                                                PdfTableCell(table.Cell(),
                                                    member.IsActive ? "Active" : "Inactive");
                                            }
                                        });

                                        if (members.Count == 0)
                                        {
                                            content.Item().Text("No members found.");
                                        }

                                        break;
                                    }

                                case "Books":
                                    {
                                        var books = _context.Books
                                            .AsNoTracking()
                                            .Include(b => b.Author)
                                            .Include(b => b.Category)
                                            .Where(b => b.IsActive)
                                            .OrderBy(b => b.Title)
                                            .ToList();

                                        content.Item().Table(table =>
                                        {
                                            table.ColumnsDefinition(columns =>
                                            {
                                                columns.ConstantColumn(45);
                                                columns.RelativeColumn(2);
                                                columns.RelativeColumn(1.5f);
                                                columns.RelativeColumn(1.5f);
                                                columns.ConstantColumn(75);
                                                columns.ConstantColumn(75);
                                            });

                                            table.Header(header =>
                                            {
                                                PdfTableCell(header.Cell(), "ID", true);
                                                PdfTableCell(header.Cell(), "BOOK TITLE", true);
                                                PdfTableCell(header.Cell(), "AUTHOR", true);
                                                PdfTableCell(header.Cell(), "CATEGORY", true);
                                                PdfTableCell(header.Cell(), "TOTAL", true);
                                                PdfTableCell(header.Cell(), "AVAILABLE", true);
                                            });

                                            foreach (var book in books)
                                            {
                                                PdfTableCell(table.Cell(),
                                                    book.BookId.ToString());

                                                PdfTableCell(table.Cell(),
                                                    book.Title ?? "-");

                                                PdfTableCell(table.Cell(),
                                                    book.Author?.Name ?? "-");

                                                PdfTableCell(table.Cell(),
                                                    book.Category?.CategoryName ?? "-");

                                                PdfTableCell(table.Cell(),
                                                    book.TotalCopies.ToString());

                                                PdfTableCell(table.Cell(),
                                                    book.AvailableCopies.ToString());
                                            }
                                        });

                                        if (books.Count == 0)
                                        {
                                            content.Item().Text("No books found.");
                                        }

                                        break;
                                    }

                                case "Authors":
                                    {
                                        var authors = _context.Authors
                                            .AsNoTracking()
                                            .Where(a => a.IsActive)
                                            .OrderBy(a => a.Name)
                                            .ToList();

                                        content.Item().Table(table =>
                                        {
                                            table.ColumnsDefinition(columns =>
                                            {
                                                columns.ConstantColumn(55);
                                                columns.RelativeColumn(2);
                                                columns.RelativeColumn(4);
                                                columns.ConstantColumn(90);
                                            });

                                            table.Header(header =>
                                            {
                                                PdfTableCell(header.Cell(), "ID", true);
                                                PdfTableCell(header.Cell(), "AUTHOR NAME", true);
                                                PdfTableCell(header.Cell(), "BIOGRAPHY", true);
                                                PdfTableCell(header.Cell(), "STATUS", true);
                                            });

                                            foreach (var author in authors)
                                            {
                                                PdfTableCell(table.Cell(),
                                                    author.AuthorId.ToString());

                                                PdfTableCell(table.Cell(),
                                                    author.Name ?? "-");

                                                PdfTableCell(table.Cell(),
                                                    author.Biography ?? "-");

                                                PdfTableCell(table.Cell(),
                                                    author.IsActive ? "Active" : "Inactive");
                                            }
                                        });

                                        if (authors.Count == 0)
                                        {
                                            content.Item().Text("No authors found.");
                                        }

                                        break;
                                    }

                                case "Book-wise Borrowing":
                                    {
                                        var data = _context.Issues
                                            .AsNoTracking()
                                            .Where(i =>
                                                i.IssueDate >= fromDate &&
                                                i.IssueDate < toExclusive)
                                            .Include(i => i.Book)
                                            .AsEnumerable()
                                            .GroupBy(i => i.Book?.Title ?? "Unknown")
                                            .Select(g => new
                                            {
                                                Name = g.Key,
                                                Count = g.Count()
                                            })
                                            .OrderByDescending(x => x.Count)
                                            .ToList();

                                        RenderSummaryTable(
                                            content,
                                            "BOOK TITLE",
                                            "BORROWINGS",
                                            data.Select(x =>
                                                (x.Name, x.Count.ToString())).ToList());

                                        break;
                                    }

                                case "Member-wise Borrowing":
                                    {
                                        var data = _context.Issues
                                            .AsNoTracking()
                                            .Where(i =>
                                                i.IssueDate >= fromDate &&
                                                i.IssueDate < toExclusive)
                                            .Include(i => i.LibraryUser)
                                            .AsEnumerable()
                                            .GroupBy(i =>
                                                i.LibraryUser?.FullName ?? "Unknown")
                                            .Select(g => new
                                            {
                                                Name = g.Key,
                                                Count = g.Count()
                                            })
                                            .OrderByDescending(x => x.Count)
                                            .ToList();

                                        RenderSummaryTable(
                                            content,
                                            "MEMBER NAME",
                                            "BORROWINGS",
                                            data.Select(x =>
                                                (x.Name, x.Count.ToString())).ToList());

                                        break;
                                    }

                                case "Category-wise Borrowing":
                                    {
                                        var data = _context.Issues
                                            .AsNoTracking()
                                            .Where(i =>
                                                i.IssueDate >= fromDate &&
                                                i.IssueDate < toExclusive)
                                            .Include(i => i.Book)
                                            .ThenInclude(b => b.Category)
                                            .AsEnumerable()
                                            .GroupBy(i =>
                                                i.Book?.Category?.CategoryName
                                                ?? "Uncategorized")
                                            .Select(g => new
                                            {
                                                Name = g.Key,
                                                Count = g.Count()
                                            })
                                            .OrderByDescending(x => x.Count)
                                            .ToList();

                                        RenderSummaryTable(
                                            content,
                                            "CATEGORY",
                                            "BORROWINGS",
                                            data.Select(x =>
                                                (x.Name, x.Count.ToString())).ToList());

                                        break;
                                    }

                                default:
                                    {
                                        var issuesQuery = _context.Issues
                                            .AsNoTracking()
                                            .Include(i => i.Book)
                                            .Include(i => i.LibraryUser)
                                            .AsQueryable();

                                        if (reportType == "Returned Books")
                                        {
                                            issuesQuery = issuesQuery.Where(i =>
                                                i.ReturnDate.HasValue &&
                                                i.ReturnDate.Value >= fromDate &&
                                                i.ReturnDate.Value < toExclusive);
                                        }
                                        else if (reportType == "Overdue Books")
                                        {
                                            issuesQuery = issuesQuery.Where(i =>
                                                !i.ReturnDate.HasValue &&
                                                i.DueDate < DateTime.Today);
                                        }
                                        else if (reportType == "Issued Books")
                                        {
                                            issuesQuery = issuesQuery.Where(i =>
                                                !i.ReturnDate.HasValue &&
                                                i.IssueDate >= fromDate &&
                                                i.IssueDate < toExclusive);
                                        }
                                        else
                                        {
                                            issuesQuery = issuesQuery.Where(i =>
                                                i.IssueDate >= fromDate &&
                                                i.IssueDate < toExclusive);
                                        }

                                        var issues = issuesQuery
                                            .OrderByDescending(i => i.IssueDate)
                                            .ToList();

                                        content.Item().Table(table =>
                                        {
                                            table.ColumnsDefinition(columns =>
                                            {
                                                columns.ConstantColumn(45);
                                                columns.RelativeColumn(1.5f);
                                                columns.RelativeColumn(2);
                                                columns.RelativeColumn(1.1f);
                                                columns.RelativeColumn(1.1f);
                                                columns.RelativeColumn(1.1f);
                                                columns.RelativeColumn(1);
                                            });

                                            table.Header(header =>
                                            {
                                                PdfTableCell(header.Cell(), "ISSUE ID", true);
                                                PdfTableCell(header.Cell(), "MEMBER NAME", true);
                                                PdfTableCell(header.Cell(), "BOOK TITLE", true);
                                                PdfTableCell(header.Cell(), "ISSUE DATE", true);
                                                PdfTableCell(header.Cell(), "DUE DATE", true);
                                                PdfTableCell(header.Cell(), "RETURN DATE", true);
                                                PdfTableCell(header.Cell(), "STATUS", true);
                                            });

                                            foreach (var issue in issues)
                                            {
                                                var status = issue.ReturnDate.HasValue
                                                    ? "Returned"
                                                    : issue.DueDate.Date < DateTime.Today
                                                        ? "Overdue"
                                                        : "Issued";

                                                PdfTableCell(table.Cell(),
                                                    issue.IssueId.ToString());

                                                PdfTableCell(table.Cell(),
                                                    issue.LibraryUser?.FullName ?? "-");

                                                PdfTableCell(table.Cell(),
                                                    issue.Book?.Title ?? "-");

                                                PdfTableCell(table.Cell(),
                                                    issue.IssueDate.ToString("dd-MM-yyyy"));

                                                PdfTableCell(table.Cell(),
                                                    issue.DueDate.ToString("dd-MM-yyyy"));

                                                PdfTableCell(table.Cell(),
                                                    issue.ReturnDate.HasValue
                                                        ? issue.ReturnDate.Value.ToString("dd-MM-yyyy")
                                                        : "-");

                                                PdfTableCell(table.Cell(), status);
                                            }
                                        });

                                        if (issues.Count == 0)
                                        {
                                            content.Item()
                                                .Padding(12)
                                                .Background("#F1F6FC")
                                                .Text("No records found for the selected report.")
                                                .FontColor("#647A98");
                                        }

                                        break;
                                    }
                            }
                        });

                        // FOOTER
                        page.Footer().PaddingTop(10).Column(footer =>
                        {
                            footer.Item()
                                .LineHorizontal(1)
                                .LineColor("#DCE7F5");

                            footer.Item().PaddingTop(8).Row(row =>
                            {
                                row.RelativeItem()
                                    .Text("SmartLibrary | Confidential")
                                    .FontSize(8)
                                    .FontColor("#647A98");

                                row.RelativeItem().AlignRight().Text(text =>
                                {
                                    text.Span("Page ");
                                    text.CurrentPageNumber();
                                    text.Span(" of ");
                                    text.TotalPages();
                                });
                            });
                        });
                    });
                });

                byte[] pdfBytes = document.GeneratePdf();

                if (pdfBytes.Length == 0)
                {
                    return StatusCode(
                        500,
                        "PDF generation returned an empty file.");
                }

                var safeType = SafeFileName(reportType);

                return File(
                    pdfBytes,
                    "application/pdf",
                    $"SmartLibrary_{safeType}_{fromDate:yyyyMMdd}_{toDate:yyyyMMdd}.pdf");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);

                return Problem(
                    title: "PDF Generation Failed",
                    detail: ex.Message,
                    statusCode: 500);
            }
        }

        // ============================================
        // HELPER: SUMMARY TABLE
        // ============================================

        private static void RenderSummaryTable(
            ColumnDescriptor content,
            string firstHeader,
            string secondHeader,
            List<(string Name, string Count)> rows)
        {
            content.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(1);
                });

                table.Header(header =>
                {
                    PdfTableCell(header.Cell(), firstHeader, true);
                    PdfTableCell(header.Cell(), secondHeader, true);
                });

                foreach (var row in rows)
                {
                    PdfTableCell(table.Cell(), row.Name);
                    PdfTableCell(table.Cell(), row.Count);
                }
            });

            if (rows.Count == 0)
            {
                content.Item()
                    .Padding(12)
                    .Background("#F1F6FC")
                    .Text("No records found for the selected report.")
                    .FontColor("#647A98");
            }
        }

        // ============================================
        // SUMMARY CARD
        // ============================================

        private static void AddSummaryCard(
            RowDescriptor row,
            string title,
            string value,
            string color)
        {
            row.RelativeItem()
                .PaddingRight(8)
                .Border(1)
                .BorderColor("#E1EAF5")
                .Background("#F8FAFE")
                .Padding(12)
                .Column(col =>
                {
                    col.Item()
                        .Text(title)
                        .FontSize(8)
                        .Bold()
                        .FontColor("#647A98");

                    col.Item()
                        .PaddingTop(6)
                        .Text(value)
                        .FontSize(19)
                        .Bold()
                        .FontColor(color);
                });
        }

        // ============================================
        // PDF TABLE CELL
        // ============================================

        private static void PdfTableCell(
            IContainer container,
            string value,
            bool isHeader = false)
        {
            var cell = container
                .BorderBottom(1)
                .BorderColor("#E4ECF5")
                .PaddingVertical(7)
                .PaddingHorizontal(6);

            if (isHeader)
            {
                cell.Background("#123B75")
                    .Text(value)
                    .FontSize(8)
                    .Bold()
                    .FontColor("#FFFFFF");
            }
            else
            {
                cell.Text(value)
                    .FontSize(8)
                    .FontColor("#243B5A");
            }
        }

        // ============================================
        // SAFE FILE NAME
        // ============================================

        private static string SafeFileName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "All";
            }

            var invalidChars =
                System.IO.Path.GetInvalidFileNameChars();

            var safe = new string(
                value.Where(ch => !invalidChars.Contains(ch)).ToArray());

            return safe.Replace(' ', '_');
        }

        // ============================================
        // CSV HELPER
        // ============================================

        private static string Csv(object? value)
        {
            var text = value?.ToString() ?? "";

            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }
    }
}