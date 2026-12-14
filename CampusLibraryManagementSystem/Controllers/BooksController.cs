using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using CampusLibraryManagementSystem.Models;
using CampusLibraryManagementSystem.Data;

namespace CampusLibraryManagementSystem.Controllers
{
    [Authorize(Roles = "Librarian")]
    public class BooksController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BooksController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Display and search books
        public async Task<IActionResult> Index(string? searchString)
        {
            var books = _context.Books.AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                books = books.Where(b =>
                    b.Title.Contains(searchString) ||
                    b.Author.Contains(searchString) ||
                    b.ISBN.Contains(searchString));
            }

            ViewData["CurrentFilter"] = searchString;

            return View(await books.OrderBy(b => b.Title).ToListAsync());
        }

        // Display book details
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = await _context.Books.FindAsync(id);

            if (book == null)
            {
                return NotFound();
            }

            return View(book);
        }

        // Display add book form
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Book book)
        {
            book.AvailableCopies = book.TotalCopies;

            ModelState.Remove(nameof(Book.AvailableCopies));

            // Check if the ISBN already exists
            if (!string.IsNullOrWhiteSpace(book.ISBN))
            {
                book.ISBN = book.ISBN.Trim();

                bool isbnExists = await _context.Books
                    .AnyAsync(b => b.ISBN == book.ISBN);

                if (isbnExists)
                {
                    ModelState.AddModelError("ISBN",
                        "A book with this ISBN already exists.");
                }
            }

            if (ModelState.IsValid)
            {
                _context.Books.Add(book);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(book);
        }

        // Display edit book form
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = await _context.Books.FindAsync(id);

            if (book == null)
            {
                return NotFound();
            }

            return View(book);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Book book)
        {
            if (id != book.Id)
            {
                return NotFound();
            }

            var existingBook = await _context.Books.FindAsync(id);

            if (existingBook == null)
            {
                return NotFound();
            }

            int borrowedCopies = existingBook.TotalCopies -
                                 existingBook.AvailableCopies;

            ModelState.Remove(nameof(Book.AvailableCopies));

            // Check ISBN against other book records
            if (!string.IsNullOrWhiteSpace(book.ISBN))
            {
                book.ISBN = book.ISBN.Trim();

                bool isbnExists = await _context.Books
                    .AnyAsync(b => b.ISBN == book.ISBN && b.Id != id);

                if (isbnExists)
                {
                    ModelState.AddModelError("ISBN",
                        "A book with this ISBN already exists.");
                }
            }

            if (book.TotalCopies < borrowedCopies)
            {
                ModelState.AddModelError("TotalCopies",
                    "Total copies cannot be less than borrowed copies.");
            }

            if (ModelState.IsValid)
            {
                existingBook.Title = book.Title;
                existingBook.Author = book.Author;
                existingBook.ISBN = book.ISBN;
                existingBook.Category = book.Category;
                existingBook.TotalCopies = book.TotalCopies;
                existingBook.AvailableCopies =
                    book.TotalCopies - borrowedCopies;

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(book);
        }

        // Display delete confirmation
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = await _context.Books.FindAsync(id);

            if (book == null)
            {
                return NotFound();
            }

            return View(book);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var book = await _context.Books.FindAsync(id);

            if (book == null)
            {
                return NotFound();
            }

            // Check whether the book has any active loans
            bool hasActiveLoans = await _context.Loans
                .AnyAsync(l => l.BookId == id &&
                               l.ReturnDate == null);

            if (hasActiveLoans ||
                book.AvailableCopies < book.TotalCopies)
            {
                ModelState.AddModelError(string.Empty,
                    "Cannot delete a book while copies are borrowed.");

                return View("Delete", book);
            }

            // Keep books that have borrowing history
            bool hasLoanHistory = await _context.Loans
                .AnyAsync(l => l.BookId == id);

            if (hasLoanHistory)
            {
                ModelState.AddModelError(string.Empty,
                    "Cannot delete this book because it has borrowing history.");

                return View("Delete", book);
            }

            try
            {
                _context.Books.Remove(book);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sqlError &&
                      sqlError.Number == 547)
            {
                ModelState.AddModelError(string.Empty,
                    "Cannot delete this book because it is linked to other records.");

                return View("Delete", book);
            }

            return RedirectToAction(nameof(Index));
        }
    }
}