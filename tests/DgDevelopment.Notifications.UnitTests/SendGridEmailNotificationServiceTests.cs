namespace DgDevelopment.Notifications.UnitTests;

using DgDevelopment.Notifications.SendGrid;
using Microsoft.Extensions.Configuration;
using Xunit;

// SendGridEmailNotificationService is [Obsolete] (not the chosen ACS replacement) - still tested
// deliberately, since the package stays published and working.
#pragma warning disable CS0618
public sealed class SendGridEmailNotificationServiceTests
{
    private static SendGridEmailNotificationService CreateService(Dictionary<string, string?>? settings = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings ?? [])
            .Build();
        return new SendGridEmailNotificationService(configuration);
    }

    [Fact]
    public async Task SendEmailAsyncThrowsWhenNoApiKeyIsConfigured()
    {
        var service = CreateService();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SendEmailAsync("someone@example.com", "subject", "body"));
        Assert.Contains("not configured", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SendEmailAsyncThrowsWhenTheApiKeyIsSetButTheSenderAddressIsNot()
    {
        var service = CreateService(new Dictionary<string, string?>
        {
            ["Email:SendGrid:ApiKey"] = "fake-key",
        });

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SendEmailAsync("someone@example.com", "subject", "body"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SendEmailAsyncThrowsForAnEmptyRecipientEvenWhenUnconfigured(string recipient)
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ArgumentException>(() => service.SendEmailAsync(recipient, "subject", "body"));
    }

    [Fact]
    public void ConstructorThrowsForANullConfiguration()
    {
        Assert.Throws<ArgumentNullException>(() => new SendGridEmailNotificationService(null!));
    }
}
#pragma warning restore CS0618
