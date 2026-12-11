namespace SmartLibrary.Services
{
    public interface IEmailService
    {
        Task SendOtpEmailAsync(string email, string otp);
        Task SendNotificationEmailAsync(string email, string subject, string body);
    }
}