using System.ComponentModel.DataAnnotations;

namespace SmartLibrary.Models
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Please enter your full name.")]
        [RegularExpression(@"^[A-Za-z ]+$",
            ErrorMessage = "Name can contain only letters and spaces.")]
        [StringLength(100, MinimumLength = 2,
            ErrorMessage = "Name must be between 2 and 100 characters.")]
        public string FullName { get; set; } = string.Empty;


        [Required(ErrorMessage = "Please enter your email.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        public string Email { get; set; } = string.Empty;


        [Required(ErrorMessage = "Please enter your mobile number.")]
        [RegularExpression(@"^[0-9]{10}$",
            ErrorMessage = "Mobile number must be exactly 10 digits.")]
        public string Phone { get; set; } = string.Empty;


        [Required(ErrorMessage = "Please enter a username.")]
        [RegularExpression(@"^[a-zA-Z0-9_]+$",
            ErrorMessage = "Username can contain only letters, numbers and underscore.")]
        [StringLength(30, MinimumLength = 4,
            ErrorMessage = "Username must be between 4 and 30 characters.")]
        public string Username { get; set; } = string.Empty;


        [StringLength(100, MinimumLength = 8,
    ErrorMessage = "Password must be at least 8 characters.")]

        [RegularExpression(
    @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&]).+$",
    ErrorMessage = "Password must contain uppercase, lowercase, number and special character.")]
        public string Password { get; set; } = string.Empty;


        [Required(ErrorMessage = "Please confirm your password.")]
        [Compare("Password",
            ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;


        [Range(typeof(bool), "true", "true",
            ErrorMessage = "You must accept the Terms & Conditions.")]
        public bool AcceptTerms { get; set; }
    }
}