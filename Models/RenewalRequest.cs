using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartLibrary.Models
{
    public class RenewalRequest
    {
        [Key]
        public int RenewalRequestId { get; set; }


    [Required]
        public int IssueId { get; set; }

        [Required]
        public int LibraryUserId { get; set; }

        [Required]
        public DateTime RequestDate { get; set; } = DateTime.Now;

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Pending";

        public DateTime? ReviewedDate { get; set; }

        public int? ReviewedBy { get; set; }

        [StringLength(500)]
        public string? AdminRemark { get; set; }

        [ForeignKey(nameof(IssueId))]
        public virtual Issue? Issue { get; set; }

        [ForeignKey(nameof(LibraryUserId))]
        public virtual LibraryUser? LibraryUser { get; set; }
    }
}