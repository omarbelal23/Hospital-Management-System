using System.Net;
using System.Text.Json;
using Hospital.Infrastructure.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Hospital.Tests;

public sealed class ResendEmailSenderTests
{
    [Fact]
    public void Configuration_RequiresHttpsSenderAndApiKeyInProduction()
    {
        Assert.False(ResendEmailSettings.TryCreate(Configuration(new Dictionary<string, string?>
        {
            ["Email:Provider"] = "Resend",
            ["Email:From"] = "MediCore <verify@example.test>",
            ["Email:PublicAppUrl"] = "https://hospital.example.test"
        }), Environment("Production"), out _));

        Assert.False(ResendEmailSettings.TryCreate(Configuration(ValidValues(url: "http://hospital.example.test")), Environment("Production"), out _));
        Assert.False(ResendEmailSettings.TryCreate(Configuration(ValidValues(from: "bad\r\nBcc: victim@example.test")), Environment("Production"), out _));

        Assert.True(ResendEmailSettings.TryCreate(Configuration(ValidValues()), Environment("Production"), out var settings));
        Assert.Equal("https://hospital.example.test/", settings!.PublicAppUrl.AbsoluteUri);
    }

    [Fact]
    public void Development_AllowsLoopbackHttpForLocalFrontend()
    {
        Assert.True(ResendEmailSettings.TryCreate(Configuration(ValidValues(url: "http://localhost:5173")), Environment("Development"), out _));
        Assert.False(ResendEmailSettings.TryCreate(Configuration(ValidValues(url: "http://example.test")), Environment("Development"), out _));
    }

    [Theory]
    [InlineData("email-verification", "verify-email")]
    [InlineData("password-reset", "forgot-password")]
    [InlineData("doctor-invitation", "activate-doctor")]
    public void Template_IncludesCodeAndCorrectProductionRouteWithoutEmailOrClinicalData(string purpose, string route)
    {
        var (html, text) = ResendEmailSender.RenderTemplate(purpose, "123456", new Uri("https://hospital.example.test/"));

        Assert.Contains("123456", html);
        Assert.Contains("123456", text);
        Assert.Contains($"https://hospital.example.test/{route}", html);
        Assert.Contains($"https://hospital.example.test/{route}", text);
        Assert.Contains("MediCore", html);
        Assert.Contains(purpose == "doctor-invitation" ? "expires in 24 hours" : "expires in 10 minutes", text);
        Assert.DoesNotContain("patient@example", html + text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Send_UsesHttpsBearerAuthIdempotencyAndBrandedHtmlAndText()
    {
        HttpRequestMessage? received = null;
        string? bodyText = null;
        using var client = new HttpClient(new StubHandler(async request =>
        {
            received = request;
            bodyText = await request.Content!.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"id\":\"email_123\"}", System.Text.Encoding.UTF8, "application/json")
            };
        }));
        var sender = Sender(client, ValidValues());

        await sender.SendVerificationCodeAsync("test-recipient@example.test", "654321", "email-verification");

        Assert.Equal("https://api.resend.com/emails", received!.RequestUri!.AbsoluteUri);
        Assert.Equal("Bearer", received.Headers.Authorization!.Scheme);
        Assert.Equal("test-api-key-not-a-real-secret", received.Headers.Authorization.Parameter);
        Assert.Matches("^[a-f0-9]{32}$", Assert.Single(received.Headers.GetValues("Idempotency-Key")));
        using var json = JsonDocument.Parse(bodyText!);
        Assert.Equal("MediCore <verify@example.test>", json.RootElement.GetProperty("from").GetString());
        Assert.Equal("test-recipient@example.test", json.RootElement.GetProperty("to")[0].GetString());
        Assert.Contains("verify-email", json.RootElement.GetProperty("html").GetString());
        Assert.Contains("654321", json.RootElement.GetProperty("text").GetString());
        Assert.DoesNotContain("api-key", bodyText!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Send_RetriesTransientFailureWithSameIdempotencyKey()
    {
        var keys = new List<string>();
        var calls = 0;
        using var client = new HttpClient(new StubHandler(request =>
        {
            calls++;
            keys.Add(Assert.Single(request.Headers.GetValues("Idempotency-Key")));
            return Task.FromResult(calls == 1
                ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"id\":\"ok\"}", System.Text.Encoding.UTF8, "application/json") });
        }));
        var sender = Sender(client, ValidValues());

        await sender.SendVerificationCodeAsync("test-recipient@example.test", "654321", "password-reset");

        Assert.Equal(2, calls);
        Assert.Equal(keys[0], keys[1]);
    }

    [Fact]
    public async Task Send_ProviderFailureReturnsSafeErrorWithoutProviderBody()
    {
        using var client = new HttpClient(new StubHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized)
        {
            Content = new StringContent("sensitive provider diagnostic that must not reach clients")
        })));
        var sender = Sender(client, ValidValues());

        var error = await Assert.ThrowsAsync<Hospital.Application.Abstractions.Services.EmailProviderUnavailableException>(
            () => sender.SendVerificationCodeAsync("test-recipient@example.test", "654321", "email-verification"));

        Assert.Equal("Email delivery is temporarily unavailable.", error.Message);
        Assert.DoesNotContain("sensitive", error.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("12345x")]
    [InlineData("1234567")]
    public async Task Send_RejectsMalformedSecurityCodeBeforeNetworkCall(string code)
    {
        var calls = 0;
        using var client = new HttpClient(new StubHandler(_ =>
        {
            calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }));
        var sender = Sender(client, ValidValues());

        await Assert.ThrowsAsync<ArgumentException>(() => sender.SendVerificationCodeAsync("test-recipient@example.test", code, "email-verification"));
        Assert.Equal(0, calls);
    }

    private static ResendEmailSender Sender(HttpClient client, Dictionary<string, string?> values) =>
        new(client, Configuration(values), Environment("Production"), NullLogger<ResendEmailSender>.Instance);

    private static Dictionary<string, string?> ValidValues(string url = "https://hospital.example.test", string from = "MediCore <verify@example.test>") => new()
    {
        ["Email:Provider"] = "Resend",
        ["Email:Resend:ApiKey"] = "test-api-key-not-a-real-secret",
        ["Email:From"] = from,
        ["Email:PublicAppUrl"] = url
    };

    private static IConfiguration Configuration(Dictionary<string, string?> values) => new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    private static IHostEnvironment Environment(string name) => new TestHostEnvironment(name);

    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> callback) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => callback(request);
    }

    private sealed class TestHostEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "Hospital.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
