using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartLibrary.Models
{
    public class SavedBook
    {
        [Key]
        public int SavedBookId { get; set; }

        [Required]
        public int BookId { get; set; }

        [ForeignKey("BookId")]
        public Book? Book { get; set; }

        [Required]
        public int LibraryUserId { get; set; }

        [ForeignKey("LibraryUserId")]
        public LibraryUser? LibraryUser { get; set; }

        public DateTime SavedAt { get; set; } = DateTime.Now;
    }
}