using System;

namespace SmartLibrary.Models
{
    public class PendingRegistration
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string Otp { get; set; } = string.Empty;
        public DateTime OtpExpiryUtc { get; set; }
        public DateTime LastSentUtc { get; set; }
        public int Attempts { get; set; }
        public int ResendCount { get; set; }
    }
}
