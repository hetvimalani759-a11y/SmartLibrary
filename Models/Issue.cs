using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartLibrary.Models
{
    public class Issue
    {
        [Key]
        public int IssueId { get; set; }

        [Required]
        public int BookId { get; set; }

        public Book? Book { get; set; }

        [Required]
        public int LibraryUserId { get; set; }

        public LibraryUser? LibraryUser { get; set; }

        [Required]
        public DateTime IssueDate { get; set; }

        [Required]
        public DateTime DueDate { get; set; }

        public DateTime? ReturnDate { get; set; }

        [StringLength(50)]
        public string Status { get; set; } = "Issued";

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal BorrowingCharge { get; set; } = 0m;

        [StringLength(20)]
        public string PaymentStatus { get; set; } = "Pending";

        [Required]
        public int RenewalCount { get; set; } = 0;

        
// Overdue Fine Details
[Required]
[Column(TypeName = "decimal(18,2)")]
public decimal OverdueFine { get; set; } = 0m;

        [Required]
        public int OverdueDays { get; set; } = 0;

        [StringLength(20)]
        public string FinePaymentStatus { get; set; } = "NotRequired";

        // Online or Library
        [StringLength(20)]
        public string? FinePaymentMethod { get; set; }

        // Separate Razorpay references for fine payments
        [StringLength(100)]
        public string? FineRazorpayOrderId { get; set; }

        [StringLength(100)]
        public string? FineRazorpayPaymentId { get; set; }

        public DateTime? ReturnRequestedAt { get; set; }

    }
}
