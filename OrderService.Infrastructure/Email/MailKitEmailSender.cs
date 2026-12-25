using MailKit;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using OrderService.Application.Interfaces;
using SmtpClient = MailKit.Net.Smtp.SmtpClient;

namespace OrderService.Infrastructure.Email;

public class MailKitEmailSender : IEmailSender
{
    private readonly EmailSettings _settings;

    public MailKitEmailSender(IOptions<EmailSettings> options)
    {
        _settings = options.Value;
    }
    public async Task SendEmailAsync(string toEmail, string subject, string body)
    {
        var email = new MimeMessage();
        email.From.Add(new MailboxAddress(_settings.SenderName, _settings.SenderEmail));
        email.To.Add(MailboxAddress.Parse(toEmail));
        email.Subject = subject;
        email.Body = new BodyBuilder { HtmlBody = body }.ToMessageBody();

        var smtp = new SmtpClient();
        smtp.CheckCertificateRevocation = false;
        
        await smtp.ConnectAsync(_settings.Host, _settings.Port, SecureSocketOptions.StartTls);
        await smtp.AuthenticateAsync(_settings.Username, _settings.Password);
        await smtp.SendAsync(new SendRequest(email));
        await smtp.DisconnectAsync(true);
    }
}