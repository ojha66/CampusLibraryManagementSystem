using System;

namespace CampusLibraryManagementSystem.Models
{
    public class Loan
    {
        public int Id { get; set; }

        public int BookId { get; set; }

        public int MemberId { get; set; }

        public DateTime IssueDate { get; set; }

        public DateTime DueDate { get; set; }

        public DateTime? ReturnDate { get; set; }

        public Book Book { get; set; } = null!;

        public Member Member { get; set; } = null!;
    }
}