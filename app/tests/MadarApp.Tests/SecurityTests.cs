using System.Net;
using MadarApp.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MadarApp.Tests;

public class SecurityTests
{
    private static readonly string[] AnonymousRoutes = ["/health", "/alive", "/api/config", "{*path:nonfile}"];

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task Notes_require_sign_in(string method)
    {
        await using var app = new TestApp();
        using var request = new HttpRequestMessage(new HttpMethod(method), "/api/notes");

        using var response = await app.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Tokens_signed_by_another_key_are_rejected()
    {
        await using var app = new TestApp();
        using var response = await app.ClientWithWrongKey().GetAsync("/api/notes", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Tokens_for_another_application_are_rejected()
    {
        await using var app = new TestApp();
        using var response = await app.ClientWithWrongAudience().GetAsync("/api/notes", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Only_listed_routes_are_anonymous()
    {
        await using var app = new TestApp();

        var anonymous = app.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(endpoint => endpoint.RoutePattern.RawText);

        Assert.Equal(AnonymousRoutes.Order(), anonymous.Order());
    }

    [Fact]
    public async Task Responses_carry_security_headers()
    {
        await using var app = new TestApp();

        using var response = await app.CreateClient().GetAsync("/api/config", TestContext.Current.CancellationToken);

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("frame-ancestors 'none'", response.Headers.GetValues("Content-Security-Policy").Single(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Startup_fails_outside_development_without_key_vault()
    {
        await using var app = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(host => host.UseEnvironment("Production"));

        var exception = Assert.ThrowsAny<Exception>(app.CreateClient);

        Assert.Contains("KeyVault:Uri", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_database_password_is_refused_outside_development()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new("ConnectionStrings:appdb", "Host=db;Username=app;Password=secret")])
            .Build();

        Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddInfrastructure(configuration, allowDatabasePassword: false));
    }
}
