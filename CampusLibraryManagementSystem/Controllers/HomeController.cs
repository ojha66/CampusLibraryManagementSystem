using CampusLibraryManagementSystem.Models;
using CampusLibraryManagementSystem.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace CampusLibraryManagementSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        [Authorize(Roles = "Librarian")]
        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;

            ViewBag.TotalBooks = await _context.Books
                .CountAsync();

            ViewBag.TotalCopies = await _context.Books
                .SumAsync(b => (int?)b.TotalCopies) ?? 0;

            ViewBag.AvailableCopies = await _context.Books
                .SumAsync(b => (int?)b.AvailableCopies) ?? 0;

            ViewBag.TotalMembers = await _context.Members
                .CountAsync();

            ViewBag.ActiveLoans = await _context.Loans
                .CountAsync(l => l.ReturnDate == null);

            ViewBag.OverdueLoans = await _context.Loans
                .CountAsync(l => l.ReturnDate == null &&
                                 l.DueDate < today);

            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ??
                            HttpContext.TraceIdentifier
            });
        }
    }
}