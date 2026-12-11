using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartLibrary.Models
{
    public class Refund
    {
        [Key]
        public int RefundId { get; set; }


    [Required]
        public int BorrowRequestId { get; set; }

        [Required]
        [StringLength(100)]
        public string PaymentId { get; set; } = string.Empty;

        [StringLength(100)]
        public string? RazorpayRefundId { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Pending";

        [StringLength(500)]
        public string? Reason { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }

        // Navigation property
        [ForeignKey(nameof(BorrowRequestId))]
        public virtual BorrowRequest? BorrowRequest { get; set; }
    }


}
