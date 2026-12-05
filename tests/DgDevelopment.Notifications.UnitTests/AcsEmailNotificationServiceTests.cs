namespace DgDevelopment.Notifications.UnitTests;

using DgDevelopment.Notifications.Acs;
using Microsoft.Extensions.Configuration;
using Xunit;

// AcsEmailNotificationService is [Obsolete] (ACS is being retired 2028-09-30) - still tested
// deliberately, since the package stays published and working until then.
#pragma warning disable CS0618
public sealed class AcsEmailNotificationServiceTests
{
    private static AcsEmailNotificationService CreateService(Dictionary<string, string?>? settings = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings ?? [])
            .Build();
        return new AcsEmailNotificationService(configuration);
    }

    [Fact]
    public async Task SendEmailAsyncThrowsWhenNoConnectionStringIsConfigured()
    {
        var service = CreateService();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SendEmailAsync("someone@example.com", "subject", "body"));
        Assert.Contains("not configured", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SendEmailAsyncThrowsWhenTheConnectionStringIsSetButTheSenderAddressIsNot()
    {
        var service = CreateService(new Dictionary<string, string?>
        {
            ["Email:Acs:ConnectionString"] = "endpoint=https://example.communication.azure.com/;accesskey=fake",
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
        Assert.Throws<ArgumentNullException>(() => new AcsEmailNotificationService(null!));
    }
}
#pragma warning restore CS0618
