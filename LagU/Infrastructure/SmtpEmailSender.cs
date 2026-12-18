using System.Net;
using System.Net.Mail;
using LagU.Services.Abstractions;
using Microsoft.Extensions.Options;

namespace LagU.Infrastructure;

public class SmtpEmailSender : IEmailSender
{
    private readonly EmailSettings _settings;

    public SmtpEmailSender(IOptions<EmailSettings> settings) => _settings = settings.Value;

    public async Task SendAsync(string toEmail, string toName, string subject, string htmlBody)
    {
        // Fail with a clear message if a setting didn't load
        if (string.IsNullOrWhiteSpace(_settings.Username) || _settings.Username.Contains("your.lagu"))
            throw new InvalidOperationException("Email:Username is missing or still the placeholder.");
        if (string.IsNullOrWhiteSpace(_settings.Password))
            throw new InvalidOperationException("Email:Password was not loaded. Check user secrets and restart.");
        if (string.IsNullOrWhiteSpace(_settings.FromAddress) || _settings.FromAddress.Contains("your.lagu"))
            throw new InvalidOperationException("Email:FromAddress is missing or still the placeholder.");

        using var message = new MailMessage
        {
            From = new MailAddress(_settings.FromAddress, _settings.FromName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };
        message.To.Add(new MailAddress(toEmail, toName));

        using var client = new SmtpClient(_settings.Host, _settings.Port)
        {
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false,
            EnableSsl = true,
            Timeout = 20000
        };
        client.Credentials = new NetworkCredential(_settings.Username, _settings.Password);

        try
        {
            await client.SendMailAsync(message);
        }
        catch (SmtpException ex)
        {
            throw new InvalidOperationException(
                $"Gmail send failed (status {ex.StatusCode}): {ex.InnerException?.Message ?? ex.Message}", ex);
        }
    }
}