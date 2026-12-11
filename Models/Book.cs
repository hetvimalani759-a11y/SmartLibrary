
using System;
using System.ComponentModel.DataAnnotations;

namespace SmartLibrary.Models
{
    public class Book
    {
        [Key]
        public int BookId { get; set; }

        [Required(ErrorMessage = "Please enter book title.")]
        [StringLength(200, MinimumLength = 2,
            ErrorMessage = "Book title must be between 2 and 200 characters.")]
        public string Title { get; set; } = string.Empty;

        [StringLength(100,
            ErrorMessage = "ISBN cannot exceed 100 characters.")]
        public string? ISBN { get; set; }

        [StringLength(100,
            ErrorMessage = "Publisher cannot exceed 100 characters.")]
        public string? Publisher { get; set; }

        [Range(1000, 2100,
            ErrorMessage = "Please enter a valid publication year.")]
        public int PublicationYear { get; set; }

        [StringLength(100,
            ErrorMessage = "Language cannot exceed 100 characters.")]
        public string? Language { get; set; }

        [Range(1, 10000,
            ErrorMessage = "Total copies must be between 1 and 10000.")]
        public int TotalCopies { get; set; } = 1;

        [Range(0, 10000,
            ErrorMessage = "Available copies must be between 0 and 10000.")]
        public int AvailableCopies { get; set; } = 1;

        [StringLength(1000,
            ErrorMessage = "Description cannot exceed 1000 characters.")]
        public string? Description { get; set; }

        [StringLength(500,
            ErrorMessage = "Cover image URL cannot exceed 500 characters.")]
        [Url(ErrorMessage = "Please enter a valid cover image URL.")]
        public string? CoverImage { get; set; }

        public bool IsActive { get; set; } = true;

        [Timestamp]
        public byte[]? RowVersion { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Please select a category.")]
        public int CategoryId { get; set; }

        public Category? Category { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Please select an author.")]
        public int AuthorId { get; set; }

        public Author? Author { get; set; }
    }
}
