using Hospital.Application.Abstractions.Services;
using Hospital.Infrastructure.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Hospital.Tests;

public sealed class GmailSmtpEmailSenderTests
{
    [Fact]
    public void Configuration_RequiresProviderMatchingVerifiedMailboxAndAppPassword()
    {
        Assert.True(GmailSmtpEmailSettings.TryCreate(Configuration(ValidValues()), Environment("Production"), out var settings));
        Assert.Equal("medicore.sender@gmail.com", settings!.Username);
        Assert.Equal("abcdefghijklmnop", settings.AppPassword);
        Assert.Equal("https://hospital.example.test/", settings.PublicAppUrl.AbsoluteUri);

        Assert.False(GmailSmtpEmailSettings.TryCreate(Configuration(ValidValues(from: "spoofed@gmail.com")), Environment("Production"), out _));
        Assert.False(GmailSmtpEmailSettings.TryCreate(Configuration(ValidValues(appPassword: "short")), Environment("Production"), out _));
        Assert.False(GmailSmtpEmailSettings.TryCreate(Configuration(ValidValues(url: "http://hospital.example.test")), Environment("Production"), out _));
    }

    [Fact]
    public void Configuration_AllowsLoopbackHttpOnlyInDevelopment()
    {
        Assert.True(GmailSmtpEmailSettings.TryCreate(Configuration(ValidValues(url: "http://localhost:5173")), Environment("Development"), out _));
        Assert.False(GmailSmtpEmailSettings.TryCreate(Configuration(ValidValues(url: "http://example.test")), Environment("Development"), out _));
    }

    [Fact]
    public void Configuration_RejectsGmailAppPasswordWhenAnotherProviderIsSelected()
    {
        var values = ValidValues();
        values["Email:Provider"] = "Resend";
        Assert.False(GmailSmtpEmailSettings.TryCreate(Configuration(values), Environment("Production"), out _));
    }

    [Fact]
    public async Task Send_RejectsMalformedCodeBeforeOpeningSmtpConnection()
    {
        var sender = new GmailSmtpEmailSender(
            Configuration(ValidValues()), Environment("Production"), NullLogger<GmailSmtpEmailSender>.Instance);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            sender.SendVerificationCodeAsync("recipient@example.test", "12345x", "email-verification"));
    }

    [Fact]
    public async Task Send_WhenCredentialsAreMissingFailsSafely()
    {
        var sender = new GmailSmtpEmailSender(
            Configuration(new Dictionary<string, string?> { ["Email:Provider"] = "GmailSmtp" }),
            Environment("Production"), NullLogger<GmailSmtpEmailSender>.Instance);

        var exception = await Assert.ThrowsAsync<EmailProviderUnavailableException>(() =>
            sender.SendVerificationCodeAsync("recipient@example.test", "123456", "password-reset"));

        Assert.Equal("Email delivery is not configured for Gmail SMTP.", exception.Message);
    }

    private static Dictionary<string, string?> ValidValues(string url = "https://hospital.example.test", string from = "MediCore <medicore.sender@gmail.com>", string appPassword = "abcd efgh ijkl mnop") => new()
    {
        ["Email:Provider"] = "GmailSmtp",
        ["Email:Gmail:Username"] = "medicore.sender@gmail.com",
        ["Email:Gmail:AppPassword"] = appPassword,
        ["Email:From"] = from,
        ["Email:PublicAppUrl"] = url
    };

    private static IConfiguration Configuration(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    private static IHostEnvironment Environment(string name) => new TestHostEnvironment(name);

    private sealed class TestHostEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "Hospital.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
