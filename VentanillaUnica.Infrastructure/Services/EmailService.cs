using System.Net.Mail;
using System.Net;
using Microsoft.Extensions.Configuration;
using VentanillaUnica.Application.Interfaces;

namespace VentanillaUnica.Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly string _host;
    private readonly int _port;
    private readonly bool _useSsl;
    private readonly string _from;
    private readonly string _password; // In production use Secrets

    public EmailService(IConfiguration configuration)
    {
        var section = configuration.GetSection("Email");
        _host = section["SmtpHost"] ?? "smtp.example.com";
        _port = int.Parse(section["SmtpPort"] ?? "587");
        _useSsl = bool.Parse(section["UseSsl"] ?? "true");
        _from = section["FromEmail"] ?? "noreply@ventanilla.gov.co";
        _password = Environment.GetEnvironmentVariable("SMTP_PASSWORD") ?? "dummy";
    }

    public async Task SendEmailAsync(string to, string subject, string body)
    {
        try {
            using var client = new SmtpClient(_host, _port)
            {
                EnableSsl = _useSsl,
                Credentials = new NetworkCredential(_from, _password)
            };

            var mailMessage = new MailMessage(_from, to, subject, body)
            {
                IsBodyHtml = true
            };

            await client.SendMailAsync(mailMessage);
        } catch (Exception) {
            // Log error, don't throw to avoid breaking main flow
        }
    }
}
