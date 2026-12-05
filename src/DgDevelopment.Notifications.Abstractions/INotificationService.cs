namespace DgDevelopment.Notifications.Abstractions;

public interface INotificationService
{
    Task SendEmailAsync(string recipient, string subject, string body, CancellationToken ct = default);
}
