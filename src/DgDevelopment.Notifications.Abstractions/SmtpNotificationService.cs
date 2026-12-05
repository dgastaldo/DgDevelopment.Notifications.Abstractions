using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DgDevelopment.Notifications.Abstractions;

// Shared by every consumer of this package instead of duplicated per app - each one configures it
// independently via its own IConfiguration (own "Email:*" host/credentials), but the sending logic
// itself (and its local-dev no-SMTP-configured fallback) only needs fixing/improving in one place.
public sealed partial class SmtpNotificationService : INotificationService
{
    private readonly string? _host;
    private readonly int _port;
    private readonly string? _from;
    private readonly string? _username;
    private readonly string? _password;
    private readonly bool _enableSsl;
    private readonly ILogger<SmtpNotificationService> _logger;

    public SmtpNotificationService(IConfiguration configuration, ILogger<SmtpNotificationService> logger)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        _logger = logger;

        _host = configuration["Email:Host"];
        _port = int.TryParse(configuration["Email:Port"], out var port) ? port : 587;
        _from = configuration["Email:From"];
        _username = configuration["Email:Username"];
        _password = configuration["Email:Password"];
        _enableSsl = !bool.TryParse(configuration["Email:EnableSsl"], out var enableSslConfigured) || enableSslConfigured;
    }

    public async Task SendEmailAsync(string recipient, string subject, string body, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipient);

        // No SMTP host configured (the local dev/test default) - log instead of sending, so
        // callers work out of the box without a real mail server.
        if (string.IsNullOrWhiteSpace(_host) || string.IsNullOrWhiteSpace(_from))
        {
            LogEmail(recipient, subject, body);
            return;
        }

        // EnableSsl is configurable and defaults to true; it only becomes false if an operator
        // explicitly sets Email:EnableSsl=false, e.g. talking to an internal mail relay over a
        // trusted network with no TLS support - never something attacker-controlled input reaches.
        using var client = new SmtpClient(_host, _port) { EnableSsl = _enableSsl };
        if (!string.IsNullOrWhiteSpace(_username))
            client.Credentials = new NetworkCredential(_username, _password);

        using var message = new MailMessage(_from, recipient, subject, body);
        await client.SendMailAsync(message, ct).ConfigureAwait(false);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Email (no SMTP host configured) to {To} - {Subject}: {Body}")]
    private partial void LogEmail(string to, string subject, string body);
}
