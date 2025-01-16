namespace LPSC.Services;
// EmailService.cs
using System.Net.Mail;
using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using LPSC.Models;

public interface IEmailService
{
    Task<bool> SendEmailAsync(EmailRequest request);
}

public class EmailService : IEmailService
{
    private readonly string _smtpServer;
    private readonly string _smtpUsername;
    private readonly string _smtpPassword;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
    {
        _smtpServer = configuration["Email:SmtpServer"]??"smtp.gmail.com";  // Gmail SMTP server
        _smtpUsername = configuration["Email:Username"];
        _smtpPassword = configuration["Email:Password"]; // Use App Password for Gmail
        _logger = logger;
    }

    public async Task<bool> SendEmailAsync(EmailRequest request)
    {
        try
        {
            using var smtpClient = new SmtpClient(_smtpServer)
            {
                Port = 587,
                Credentials = new NetworkCredential(_smtpUsername, _smtpPassword),
                EnableSsl = true,
            };

            var mailMessage = new MailMessage
            {
                From = new MailAddress(_smtpUsername),
                Subject = request.Subject,
                Body = request.Body,
                IsBodyHtml = true,
            };

            mailMessage.To.Add(request.To);

            await smtpClient.SendMailAsync(mailMessage);
            _logger.LogInformation("Email sent successfully to {recipient}", request.To);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {recipient}", request.To);
            return false;
        }
    }
}