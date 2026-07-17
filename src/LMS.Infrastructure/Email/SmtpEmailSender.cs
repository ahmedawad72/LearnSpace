using LMS.Application.Abstractions;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;
namespace LMS.Infrastructure.Email;

public sealed class SmtpEmailSender(IConfiguration config) : IEmailSender
{
    private readonly IConfiguration _config = config;
    public async Task SendEmailAsync(string email, string subject, string htmlBody, CancellationToken ct = default)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress("LMS Support", _config["Smtp:User"]));
        message.To.Add(new MailboxAddress("", email));
        message.Subject = subject;
        message.Body = new TextPart("html") { Text = htmlBody };

        using var client = new MailKit.Net.Smtp.SmtpClient(); // Connect to an SMTP server (e.g., smtp.gmail.com)
        await client.ConnectAsync(_config["Smtp:Host"], int.Parse(_config["Smtp:Port"]), SecureSocketOptions.StartTls, ct);

        // Authenticate using your email credentials
        await client.AuthenticateAsync(_config["Smtp:User"], _config["Smtp:Password"], ct);

        await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);
    }
}