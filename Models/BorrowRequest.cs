using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartLibrary.Models
{
    public class BorrowRequest
    {
        [Key]
        public int BorrowRequestId { get; set; }


    // Book Information
    [Required]
        public int BookId { get; set; }

        [ForeignKey(nameof(BookId))]
        public Book? Book { get; set; }

        // Library User Information
        [Required]
        public int LibraryUserId { get; set; }

        [ForeignKey(nameof(LibraryUserId))]
        public LibraryUser? LibraryUser { get; set; }

        // Request Information
        [Required]
        public DateTime RequestDate { get; set; } = DateTime.Now;

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Pending";

        // Borrowing Charge
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal BorrowingCharge { get; set; } = 0m;

        // Payment Information
        [Required]
        [StringLength(20)]
        public string PaymentStatus { get; set; } = "NotRequired";

        [StringLength(100)]
        public string? PaymentReference { get; set; }

        // Admin Review Information
        public DateTime? ReviewedDate { get; set; }

        public int? ReviewedBy { get; set; }

        [StringLength(500)]
        public string? AdminRemark { get; set; }

        // Delivery Option: HomeDelivery or LibraryPickup
        [Required]
        [StringLength(30)]
        public string DeliveryOption { get; set; } = "LibraryPickup";

        // Home Delivery Address
        [StringLength(250)]
        public string? DeliveryAddress { get; set; }

        // Selected Delivery Area
        public int? DeliveryAreaId { get; set; }

        [ForeignKey(nameof(DeliveryAreaId))]
        public DeliveryArea? DeliveryArea { get; set; }

        // Delivery Charge
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal DeliveryCharge { get; set; } = 0m;

        // Total amount before payment
        [NotMapped]
        public decimal TotalCharge => BorrowingCharge + DeliveryCharge;
    }

}
