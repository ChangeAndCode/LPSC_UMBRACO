namespace LPSC.Services;
using LPSC.Models;
using System.Net.Mail;
using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

public interface IEmailService
{
    Task<bool> SendEmailAsync(EmailRequest request);
}


public class EmailService : IEmailService
{
    private readonly string _smtpServer;
    private readonly string? _smtpUsername;
    private readonly string? _smtpPassword;
    private readonly ILogger<EmailService> _logger;
    private readonly IEmailTemplateFactory _templateFactory;

    public EmailService(
        IConfiguration configuration,
        ILogger<EmailService> logger,
        IEmailTemplateFactory templateFactory)
    {
        _smtpServer = configuration["Email:SmtpServer"] ?? "smtp.gmail.com";
        _smtpUsername = configuration["Email:Username"];
        _smtpPassword = configuration["Email:Password"];
        _logger = logger;
        _templateFactory = templateFactory;
    }

    public async Task<bool> SendEmailAsync(EmailRequest request)
    {
        try
        {
            var template = _templateFactory.CreateTemplate(request.TemplateName, request.TemplateData);
            
            if (string.IsNullOrEmpty(_smtpUsername) || string.IsNullOrEmpty(_smtpPassword))
            {
                _logger.LogError("SMTP credentials are not configured");
                return false;
            }

            using var smtpClient = new SmtpClient(_smtpServer)
            {
                Port = 587,
                Credentials = new NetworkCredential(_smtpUsername, _smtpPassword),
                EnableSsl = true,
            };

            var mailMessage = new MailMessage
            {
                From = new MailAddress(_smtpUsername),
                Subject = template.GenerateSubject(),
                Body = template.GenerateBody(),
                IsBodyHtml = true,
            };

            mailMessage.To.Add(request.To);

            await smtpClient.SendMailAsync(mailMessage);
            _logger.LogInformation("Email sent successfully using template {template} to {recipient}", 
                template.GetTemplateName(), request.To);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {recipient}", request.To);
            return false;
        }
    }
}