using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AttendanceMonitoring.Tests;

/// <summary>
/// Starts the real API against the real PostgreSQL database, but replaces Keycloak tokens with a test scheme:
/// "Authorization: Test {userId}" signs in as that seeded user; no header (or a malformed one) is unauthenticated.
/// </summary>
public sealed class PocApiFactory : WebApplicationFactory<Program>
{
    public static class Users
    {
        public static readonly Guid Amira = new("00000000-0000-0000-0000-000000000101");
        public static readonly Guid Ben = new("00000000-0000-0000-0000-000000000102");
        public static readonly Guid Chloe = new("00000000-0000-0000-0000-000000000103"); // Learning Contract, 2 extra steps
        public static readonly Guid TutorSam = new("00000000-0000-0000-0000-000000000201"); // teaches every seeded session
        public static readonly Guid TutorLee = new("00000000-0000-0000-0000-000000000202"); // teaches nothing
        public static readonly Guid Unknown = new("99999999-9999-9999-9999-999999999999");
    }

    public static readonly Guid SeededModule = new("00000000-0000-0000-0000-000000000401");
    public static readonly Guid OpenSession = new("00000000-0000-0000-0000-000000000506");

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder) =>
        builder.ConfigureServices(services =>
        {
            services.AddAuthentication(TestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
            services.PostConfigure<AuthenticationOptions>(options =>
            {
                options.DefaultScheme = TestAuthHandler.SchemeName;
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
            });
        });

    public HttpClient ClientFor(Guid? userId)
    {
        var client = CreateClient();
        if (userId is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TestAuthHandler.SchemeName, userId.ToString());
        }
        return client;
    }
}

internal sealed class TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Test";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (string.IsNullOrEmpty(header))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }
        if (!header.StartsWith($"{SchemeName} ") || !Guid.TryParse(header[(SchemeName.Length + 1)..], out var userId))
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid test token"));
        }
        var identity = new ClaimsIdentity([new Claim("sub", userId.ToString())], SchemeName);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}
