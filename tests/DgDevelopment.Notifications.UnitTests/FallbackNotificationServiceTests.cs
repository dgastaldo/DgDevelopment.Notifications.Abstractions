namespace DgDevelopment.Notifications.UnitTests;

using DgDevelopment.Notifications.Abstractions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public sealed class FallbackNotificationServiceTests
{
    private sealed class RecordingNotificationService(bool throwOnSend) : INotificationService
    {
        public int CallCount { get; private set; }
        public string? LastRecipient { get; private set; }

        public Task SendEmailAsync(string recipient, string subject, string body, CancellationToken ct = default)
        {
            CallCount++;
            LastRecipient = recipient;
            if (throwOnSend)
                throw new InvalidOperationException("primary failed");

            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task SendEmailAsyncUsesOnlyThePrimaryWhenItSucceeds()
    {
        var primary = new RecordingNotificationService(throwOnSend: false);
        var secondary = new RecordingNotificationService(throwOnSend: false);
        var service = new FallbackNotificationService(primary, secondary, NullLogger<FallbackNotificationService>.Instance);

        await service.SendEmailAsync("someone@example.com", "subject", "body");

        Assert.Equal(1, primary.CallCount);
        Assert.Equal(0, secondary.CallCount);
    }

    [Fact]
    public async Task SendEmailAsyncFallsBackToTheSecondaryWhenThePrimaryThrows()
    {
        var primary = new RecordingNotificationService(throwOnSend: true);
        var secondary = new RecordingNotificationService(throwOnSend: false);
        var service = new FallbackNotificationService(primary, secondary, NullLogger<FallbackNotificationService>.Instance);

        await service.SendEmailAsync("someone@example.com", "subject", "body");

        Assert.Equal(1, primary.CallCount);
        Assert.Equal(1, secondary.CallCount);
        Assert.Equal("someone@example.com", secondary.LastRecipient);
    }

    [Fact]
    public async Task SendEmailAsyncPropagatesTheSecondarysFailureWhenBothFail()
    {
        var primary = new RecordingNotificationService(throwOnSend: true);
        var secondary = new RecordingNotificationService(throwOnSend: true);
        var service = new FallbackNotificationService(primary, secondary, NullLogger<FallbackNotificationService>.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SendEmailAsync("someone@example.com", "subject", "body"));
    }
}
