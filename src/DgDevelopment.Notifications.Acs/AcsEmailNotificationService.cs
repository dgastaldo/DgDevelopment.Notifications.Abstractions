using Azure;
using Azure.Communication.Email;
using DgDevelopment.Notifications.Abstractions;
using Microsoft.Extensions.Configuration;

namespace DgDevelopment.Notifications.Acs;

// Reads Email:Acs:ConnectionString/SenderAddress. Deliberately throws rather than silently
// no-op'ing when unconfigured (unlike SmtpNotificationService's local-dev log fallback) - that's
// what lets FallbackNotificationService fall through to a secondary implementation (e.g. plain
// SMTP) instead of swallowing the failure.
[Obsolete("Azure Communication Services is being retired as a standalone offering on 2028-09-30, " +
    "with new ACS customers/resources already blocked since 2026-10-23 (Azure Message Center " +
    "AZ557117). Use DgDevelopment.Notifications.SendGrid.SendGridEmailNotificationService instead " +
    "for new integrations.")]
public sealed class AcsEmailNotificationService : INotificationService
{
    private readonly EmailClient? _client;
    private readonly string? _senderAddress;

    public AcsEmailNotificationService(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration["Email:Acs:ConnectionString"];
        _senderAddress = configuration["Email:Acs:SenderAddress"];
        _client = string.IsNullOrWhiteSpace(connectionString) ? null : new EmailClient(connectionString);
    }

    public async Task SendEmailAsync(string recipient, string subject, string body, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipient);

        if (_client is null || string.IsNullOrWhiteSpace(_senderAddress))
            throw new InvalidOperationException("Azure Communication Services email is not configured (Email:Acs:ConnectionString/Email:Acs:SenderAddress).");

        var message = new EmailMessage(_senderAddress, recipient, new EmailContent(subject) { PlainText = body });
        await _client.SendAsync(WaitUntil.Completed, message, ct).ConfigureAwait(false);
    }
}
