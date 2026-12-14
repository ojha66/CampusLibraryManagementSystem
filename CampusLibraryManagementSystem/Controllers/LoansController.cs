
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using CampusLibraryManagementSystem.Models;
using CampusLibraryManagementSystem.Data;

namespace CampusLibraryManagementSystem.Controllers
{
    [Authorize(Roles = "Librarian")]
    public class LoansController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LoansController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Display active loans and filter overdue books
        public async Task<IActionResult> Index(bool overdueOnly = false)
        {
            var today = DateTime.Today;

            var query = _context.Loans
                .Include(l => l.Book)
                .Include(l => l.Member)
                .Where(l => l.ReturnDate == null);

            if (overdueOnly)
            {
                query = query.Where(l => l.DueDate < today);
            }

            ViewBag.OverdueOnly = overdueOnly;

            var loans = await query
                .OrderByDescending(l => l.IssueDate)
                .ToListAsync();

            return View(loans);
        }

        // Display current and previous borrowing records
        public async Task<IActionResult> History()
        {
            var loans = await _context.Loans
                .Include(l => l.Book)
                .Include(l => l.Member)
                .OrderByDescending(l => l.IssueDate)
                .ToListAsync();

            return View(loans);
        }

        [HttpGet]
        public async Task<IActionResult> Issue()
        {
            await LoadDropdowns();

            var loan = new Loan
            {
                IssueDate = DateTime.Today,
                DueDate = DateTime.Today.AddDays(14)
            };

            return View(loan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Issue(
            int bookId, int memberId, DateTime dueDate)
        {
            var loan = new Loan
            {
                BookId = bookId,
                MemberId = memberId,
                IssueDate = DateTime.Today,
                DueDate = dueDate.Date,
                ReturnDate = null
            };

            if (bookId <= 0)
            {
                ModelState.AddModelError("BookId",
                    "Please select a book.");
            }

            var member = await _context.Members
                .FirstOrDefaultAsync(m => m.Id == memberId);

            if (member == null || !member.IsActive)
            {
                ModelState.AddModelError("MemberId",
                    "Please select an active member.");
            }

            if (loan.DueDate <= loan.IssueDate)
            {
                ModelState.AddModelError("DueDate",
                    "Due date must be after the issue date.");
            }

            if (!ModelState.IsValid)
            {
                await LoadDropdowns(bookId, memberId);
                return View(loan);
            }

            using (var transaction =
                await _context.Database.BeginTransactionAsync())
            {
                var updated = await _context.Books
                    .Where(b => b.Id == bookId &&
                                b.AvailableCopies > 0)
                    .ExecuteUpdateAsync(b => b.SetProperty(
                        x => x.AvailableCopies,
                        x => x.AvailableCopies - 1));

                if (updated == 0)
                {
                    await transaction.RollbackAsync();

                    ModelState.AddModelError("BookId",
                        "This book is no longer available.");
                }
                else
                {
                    _context.Loans.Add(loan);
                    await _context.SaveChangesAsync();

                    await transaction.CommitAsync();

                    return RedirectToAction(nameof(Index));
                }
            }

            await LoadDropdowns(bookId, memberId);
            return View(loan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReturnBook(int id)
        {
            var loan = await _context.Loans
                .AsNoTracking()
                .FirstOrDefaultAsync(l => l.Id == id);

            if (loan == null)
            {
                return NotFound();
            }

            if (loan.ReturnDate != null)
            {
                TempData["Error"] =
                    "This book has already been returned.";

                return RedirectToAction(nameof(Index));
            }

            using (var transaction =
                await _context.Database.BeginTransactionAsync())
            {
                // Record the return date
                var updated = await _context.Loans
                    .Where(l => l.Id == id &&
                                l.ReturnDate == null)
                    .ExecuteUpdateAsync(l => l.SetProperty(
                        x => x.ReturnDate,
                        (DateTime?)DateTime.Today));

                if (updated == 0)
                {
                    await transaction.RollbackAsync();

                    TempData["Error"] =
                        "This book has already been returned.";

                    return RedirectToAction(nameof(Index));
                }

                // Restore one available copy
                var stockUpdated = await _context.Books
                    .Where(b => b.Id == loan.BookId &&
                                b.AvailableCopies < b.TotalCopies)
                    .ExecuteUpdateAsync(b => b.SetProperty(
                        x => x.AvailableCopies,
                        x => x.AvailableCopies + 1));

                if (stockUpdated == 0)
                {
                    await transaction.RollbackAsync();

                    TempData["Error"] =
                        "Unable to update the available copies.";

                    return RedirectToAction(nameof(Index));
                }

                await transaction.CommitAsync();
            }

            TempData["Success"] =
                "Book returned successfully.";

            return RedirectToAction(nameof(Index));
        }

        private async Task LoadDropdowns(
            int bookId = 0, int memberId = 0)
        {
            var books = await _context.Books
                .Where(b => b.AvailableCopies > 0)
                .OrderBy(b => b.Title)
                .ToListAsync();

            var members = await _context.Members
                .Where(m => m.IsActive)
                .OrderBy(m => m.FullName)
                .ToListAsync();

            ViewBag.BookId = new SelectList(
                books, "Id", "Title", bookId);

            ViewBag.MemberId = new SelectList(
                members, "Id", "FullName", memberId);
        }
    }
}
