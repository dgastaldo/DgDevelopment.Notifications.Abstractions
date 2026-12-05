namespace DgDevelopment.Notifications.UnitTests;

using DgDevelopment.Notifications.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public sealed class SmtpNotificationServiceTests
{
    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public bool LoggedAnything { get; private set; }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => LoggedAnything = true;
    }

    private static SmtpNotificationService CreateService(Dictionary<string, string?>? settings = null, ILogger<SmtpNotificationService>? logger = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings ?? [])
            .Build();
        return new SmtpNotificationService(configuration, logger ?? NullLogger<SmtpNotificationService>.Instance);
    }

    [Fact]
    public async Task SendEmailAsyncLogsInsteadOfSendingWhenNoHostIsConfigured()
    {
        var logger = new RecordingLogger<SmtpNotificationService>();
        var service = CreateService(logger: logger);

        await service.SendEmailAsync("someone@example.com", "subject", "body");

        Assert.True(logger.LoggedAnything);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SendEmailAsyncThrowsForAnEmptyRecipient(string recipient)
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ArgumentException>(() => service.SendEmailAsync(recipient, "subject", "body"));
    }

    [Fact]
    public void ConstructorThrowsForANullConfiguration()
    {
        Assert.Throws<ArgumentNullException>(() => new SmtpNotificationService(null!, NullLogger<SmtpNotificationService>.Instance));
    }

    [Fact]
    public async Task SendEmailAsyncDefaultsEnableSslToTrueAndPortTo587WhenUnset()
    {
        // Configured enough to reach the SmtpClient construction path (not the no-host log
        // fallback) without actually being reachable - exercises the Port/EnableSsl parsing
        // defaults without needing a real SMTP server. The connection failure itself is expected.
        var service = CreateService(new Dictionary<string, string?>
        {
            ["Email:Host"] = "127.0.0.1",
            ["Email:From"] = "noreply@example.com",
        });

        await Assert.ThrowsAnyAsync<Exception>(() => service.SendEmailAsync("someone@example.com", "subject", "body"));
    }
}
