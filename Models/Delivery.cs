
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartLibrary.Models
{
    public class Delivery
    {
        [Key]
        public int DeliveryId { get; set; }

        [Required]
        public int BorrowRequestId { get; set; }

        [ForeignKey(nameof(BorrowRequestId))]
        public BorrowRequest? BorrowRequest { get; set; }

        public int? DeliveryPersonId { get; set; }

        [ForeignKey(nameof(DeliveryPersonId))]
        public DeliveryPerson? DeliveryPerson { get; set; }

        [Required]
        [StringLength(30)]
        public string DeliveryOption { get; set; } = "HomeDelivery";

        [StringLength(250)]
        public string? DeliveryAddress { get; set; }

        [StringLength(100)]
        public string? DeliveryArea { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal DeliveryCharge { get; set; } = 0m;

        [Required]
        [StringLength(30)]
        public string DeliveryStatus { get; set; } = "Pending";

        public DateTime? AssignedAt { get; set; }

        public DateTime? PickedUpAt { get; set; }

        public DateTime? DeliveredAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [StringLength(500)]
        public string? AdminRemark { get; set; }
    }
}
