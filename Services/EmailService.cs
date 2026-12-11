using System.Net;
using System.Net.Mail;

namespace SmartLibrary.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendNotificationEmailAsync(string email, string subject, string body)
        {
            // If SMTP settings are missing, skip sending email (do not throw)
            string senderEmail = _configuration["EmailSettings:SenderEmail"] ?? string.Empty;
            string appPassword = _configuration["EmailSettings:AppPassword"] ?? string.Empty;
            string senderName = _configuration["EmailSettings:SenderName"] ?? "SmartLibrary";

            if (string.IsNullOrWhiteSpace(senderEmail) || string.IsNullOrWhiteSpace(appPassword))
            {
                // SMTP not configured; skip sending
                return;
            }

            using var message = new MailMessage();

            message.From = new MailAddress(senderEmail, senderName);
            message.To.Add(email);
            message.Subject = subject;
            message.Body = body;
            message.IsBodyHtml = false;

            using var smtp = new SmtpClient("smtp.gmail.com", 587)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(
                    senderEmail,
                    appPassword)
            };

            await smtp.SendMailAsync(message);
        }

        public async Task SendOtpEmailAsync(string email, string otp)
        {
            string senderEmail =
                _configuration["EmailSettings:SenderEmail"]
                ?? throw new InvalidOperationException(
                    "Sender email is not configured.");

            string appPassword =
                _configuration["EmailSettings:AppPassword"]
                ?? throw new InvalidOperationException(
                    "Email App Password is not configured.");

            string senderName =
                _configuration["EmailSettings:SenderName"]
                ?? "SmartLibrary";

            using var message = new MailMessage();

            message.From = new MailAddress(senderEmail, senderName);
            message.To.Add(email);
            message.Subject = "SmartLibrary - Email Verification OTP";

            message.Body = $"""
                Hello,

                Thank you for registering with SmartLibrary.

                Your email verification OTP is: {otp}

                This OTP is valid for 5 minutes.

                If you did not request this OTP, please ignore this email.

                Regards,
                SmartLibrary Team
                """;

            message.IsBodyHtml = false;

            using var smtp = new SmtpClient("smtp.gmail.com", 587)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(
                    senderEmail,
                    appPassword)
            };

            await smtp.SendMailAsync(message);
        }
    }
}