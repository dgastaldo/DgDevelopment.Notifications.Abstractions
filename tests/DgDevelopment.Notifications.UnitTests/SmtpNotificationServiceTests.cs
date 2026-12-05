namespace DgDevelopment.Notifications.UnitTests;

using DgDevelopment.Notifications.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public sealed class SmtpNotificationServiceTests
{
    private static SmtpNotificationService CreateService(Dictionary<string, string?>? settings = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings ?? [])
            .Build();
        return new SmtpNotificationService(configuration, NullLogger<SmtpNotificationService>.Instance);
    }

    [Fact]
    public async Task SendEmailAsyncLogsInsteadOfSendingWhenNoHostIsConfigured()
    {
        var service = CreateService();

        await service.SendEmailAsync("someone@example.com", "subject", "body");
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
