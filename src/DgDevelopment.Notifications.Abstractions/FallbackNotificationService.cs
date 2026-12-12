using Microsoft.Extensions.Logging;

namespace DgDevelopment.Notifications.Abstractions;

// Generic - doesn't know or care what `primary`/`secondary` actually are. Kept provider-agnostic
// so a future second provider (a normal relay with a plain SMTP account as its fallback) can
// reuse this composition without any change here.
public sealed class FallbackNotificationService(
    INotificationService primary, INotificationService secondary, ILogger<FallbackNotificationService> logger)
    : INotificationService
{
    public async Task SendEmailAsync(string recipient, string subject, string body, CancellationToken ct = default)
    {
        try
        {
            await primary.SendEmailAsync(recipient, subject, body, ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Primary notification service failed for {Recipient}, falling back", recipient);
            await secondary.SendEmailAsync(recipient, subject, body, ct).ConfigureAwait(false);
        }
    }
}
