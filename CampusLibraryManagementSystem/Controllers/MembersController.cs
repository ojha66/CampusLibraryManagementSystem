using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using CampusLibraryManagementSystem.Models;
using CampusLibraryManagementSystem.Data;

namespace CampusLibraryManagementSystem.Controllers
{
    [Authorize(Roles = "Librarian")]
    public class MembersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MembersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Display and search members
        public async Task<IActionResult> Index(string? searchString)
        {
            ViewBag.SearchString = searchString;

            var members = _context.Members.AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                members = members.Where(m =>
                    m.FullName.Contains(searchString) ||
                    m.StudentId.Contains(searchString) ||
                    m.Email.Contains(searchString));
            }

            return View(await members.OrderBy(m => m.FullName).ToListAsync());
        }

        // View member details
        public async Task<IActionResult> Details(int id)
        {
            var member = await _context.Members.FindAsync(id);

            if (member == null)
            {
                return NotFound();
            }

            return View(member);
        }

        // Display registration form
        public IActionResult Create()
        {
            return View(new Member());
        }

        // Save new member
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Member member)
        {
            bool exists = await _context.Members.AnyAsync(m =>
                m.StudentId == member.StudentId);

            if (exists)
            {
                ModelState.AddModelError("StudentId",
                    "This student ID is already registered.");
            }

            if (ModelState.IsValid)
            {
                member.Id = 0;
                member.RegistrationDate = DateTime.Today;
                member.IsActive = true;

                _context.Members.Add(member);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(member);
        }

        // Display edit form
        public async Task<IActionResult> Edit(int id)
        {
            var member = await _context.Members.FindAsync(id);

            if (member == null)
            {
                return NotFound();
            }

            return View(member);
        }

        // Save updated member details
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Member member)
        {
            if (id != member.Id)
            {
                return NotFound();
            }

            var existingMember = await _context.Members.FindAsync(id);

            if (existingMember == null)
            {
                return NotFound();
            }

            bool exists = await _context.Members.AnyAsync(m =>
                m.StudentId == member.StudentId && m.Id != id);

            if (exists)
            {
                ModelState.AddModelError("StudentId",
                    "This student ID is already registered.");
            }

            if (ModelState.IsValid)
            {
                existingMember.FullName = member.FullName;
                existingMember.StudentId = member.StudentId;
                existingMember.Email = member.Email;
                existingMember.PhoneNumber = member.PhoneNumber;
                existingMember.Department = member.Department;
                existingMember.IsActive = member.IsActive;

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(member);
        }

        // Display delete confirmation
        public async Task<IActionResult> Delete(int id)
        {
            var member = await _context.Members.FindAsync(id);

            if (member == null)
            {
                return NotFound();
            }

            return View(member);
        }

        // Delete member
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var member = await _context.Members.FindAsync(id);

            if (member == null)
            {
                return NotFound();
            }

            bool hasActiveLoans = await _context.Loans
    .AnyAsync(l => l.MemberId == id &&
                   l.ReturnDate == null);

            if (hasActiveLoans)
            {
                ModelState.AddModelError(string.Empty,
                    "Cannot delete a member with active loans.");

                return View("Delete", member);
            }

            bool hasBorrowingHistory = await _context.Loans
                .AnyAsync(l => l.MemberId == id);

            if (hasBorrowingHistory)
            {
                ModelState.AddModelError(string.Empty,
                    "Cannot delete this member because they have borrowing history.");

                return View("Delete", member);
            }

            _context.Members.Remove(member);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}