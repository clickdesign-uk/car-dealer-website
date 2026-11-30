using CarDealer.Web.Models;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace CarDealer.Web.Services;

/// <summary>Sends plain-text emails over SMTP. If SMTP isn't set up it logs and returns false.</summary>
public class EmailSender(IOptions<SmtpOptions> smtp, IOptions<DemoOptions> demo, ILogger<EmailSender> logger)
{
    public bool IsConfigured => smtp.Value.IsConfigured;

    public async Task<bool> TrySendAsync(string to, string subject, string body, string? replyTo = null, CancellationToken ct = default)
    {
        if (demo.Value.Enabled)
        {
            logger.LogInformation("Demo site: emails are switched off ({Subject})", subject);
            return false;
        }
        if (!IsConfigured)
        {
            logger.LogInformation("SMTP is not configured, so no email was sent ({Subject})", subject);
            return false;
        }

        var o = smtp.Value;
        try
        {
            var message = new MimeMessage();
            message.From.Add(MailboxAddress.Parse(o.From));
            message.To.Add(MailboxAddress.Parse(to));
            if (!string.IsNullOrWhiteSpace(replyTo))
                message.ReplyTo.Add(MailboxAddress.Parse(replyTo));
            message.Subject = subject;
            message.Body = new TextPart("plain") { Text = body };

            using var client = new SmtpClient { Timeout = 15_000 };
            var security = o.Port == 465 ? SecureSocketOptions.SslOnConnect
                : o.UseStartTls ? SecureSocketOptions.StartTls
                : SecureSocketOptions.None;
            await client.ConnectAsync(o.Host, o.Port, security, ct);
            if (!string.IsNullOrEmpty(o.Username))
                await client.AuthenticateAsync(o.Username, o.Password ?? "", ct);
            await client.SendAsync(message, ct);
            await client.DisconnectAsync(true, ct);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Sending email failed ({Subject})", subject);
            return false;
        }
    }
}
