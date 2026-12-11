using System.ComponentModel.DataAnnotations;

namespace SmartLibrary.Models
{
    public class LibraryUser
    {
        public int Id { get; set; }


        // =========================
        // FULL NAME
        // =========================

        [Required(ErrorMessage = "Please enter your full name.")]
        [StringLength(100, MinimumLength = 2,
            ErrorMessage = "Name must be between 2 and 100 characters.")]
        [RegularExpression(@"^[A-Za-z ]+$",
            ErrorMessage = "Name can contain only letters and spaces.")]
        public string FullName { get; set; } = string.Empty;


        // =========================
        // EMAIL
        // =========================

        [Required(ErrorMessage = "Please enter your email.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [StringLength(150)]
        public string Email { get; set; } = string.Empty;


        // =========================
        // MOBILE NUMBER
        // =========================

        [Required(ErrorMessage = "Please enter your mobile number.")]
        [RegularExpression(@"^[0-9]{10}$",
            ErrorMessage = "Mobile number must be exactly 10 digits.")]
        public string Phone { get; set; } = string.Empty;


        // =========================
        // USERNAME
        // =========================

        [Required(ErrorMessage = "Please enter a username.")]
        [StringLength(50, MinimumLength = 4,
            ErrorMessage = "Username must be between 4 and 50 characters.")]
        [RegularExpression(@"^[a-zA-Z0-9_]+$",
            ErrorMessage = "Username can contain only letters, numbers and underscore.")]
        public string Username { get; set; } = string.Empty;


        // =========================
        // PASSWORD
        // =========================

        [Required]
        public string PasswordHash { get; set; } = string.Empty;


        // =========================
        // CREATED DATE
        // =========================

        public DateTime CreatedAt { get; set; } = DateTime.Now;


        // =========================
        // ACTIVE USER
        // =========================

        public bool IsActive { get; set; } = true;
    }
}