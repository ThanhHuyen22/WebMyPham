using System.Net;
using System.Net.Mail;

namespace WebMyPham.Services
{
    public class EmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            var fromEmail = _configuration["EmailSettings:Email"];
            var password = _configuration["EmailSettings:Password"];

            if (string.IsNullOrWhiteSpace(fromEmail))
                throw new Exception("Chưa cấu hình EmailSettings:Email trong appsettings.json");

            if (string.IsNullOrWhiteSpace(password))
                throw new Exception("Chưa cấu hình EmailSettings:Password trong appsettings.json");

            if (string.IsNullOrWhiteSpace(toEmail))
                throw new Exception("Email người nhận đang bị rỗng.");

            using var client = new SmtpClient("smtp.gmail.com", 587)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(fromEmail, password)
            };

            using var mail = new MailMessage();
            mail.From = new MailAddress(fromEmail, "Skince");
            mail.To.Add(toEmail);
            mail.Subject = subject;
            mail.Body = body;
            mail.IsBodyHtml = true;

            await client.SendMailAsync(mail);
        }
    }
}