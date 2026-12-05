using Microsoft.Extensions.Configuration;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace DgDevelopment.Notifications.SendGrid;

// Reads Email:SendGrid:ApiKey/SenderAddress/SenderName. Deliberately throws rather than silently
// no-op'ing when unconfigured (unlike SmtpNotificationService's local-dev log fallback) - that's
// what lets FallbackNotificationService fall through to a secondary implementation (e.g. plain
// SMTP) instead of swallowing the failure. Also throws on a non-success response from SendGrid
// itself, for the same reason - a silently-swallowed send failure defeats the point of a fallback.
[Obsolete("SendGrid is not the chosen replacement for the deprecated Azure Communication Services " +
    "path - for now, use SmtpNotificationService (e.g. with an Aruba mailbox) until a replacement " +
    "provider is chosen.")]
public sealed class SendGridEmailNotificationService : Abstractions.INotificationService
{
    private readonly ISendGridClient? _client;
    private readonly string? _senderAddress;
    private readonly string? _senderName;

    public SendGridEmailNotificationService(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var apiKey = configuration["Email:SendGrid:ApiKey"];
        _senderAddress = configuration["Email:SendGrid:SenderAddress"];
        _senderName = configuration["Email:SendGrid:SenderName"];
        _client = string.IsNullOrWhiteSpace(apiKey) ? null : new SendGridClient(apiKey);
    }

    public async Task SendEmailAsync(string recipient, string subject, string body, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipient);

        if (_client is null || string.IsNullOrWhiteSpace(_senderAddress))
            throw new InvalidOperationException("SendGrid email is not configured (Email:SendGrid:ApiKey/SenderAddress).");

        var message = MailHelper.CreateSingleEmail(
            new EmailAddress(_senderAddress, _senderName),
            new EmailAddress(recipient),
            subject,
            body,
            htmlContent: null);

        var response = await _client.SendEmailAsync(message, ct).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            var responseBody = await response.Body.ReadAsStringAsync(ct).ConfigureAwait(false);
            throw new InvalidOperationException($"SendGrid answered {(int)response.StatusCode}: {responseBody}");
        }
    }
}
