using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using MadarApp.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace MadarApp.Tests;

/// <summary>The real API with real token validation; only the signing key and the database are replaced.</summary>
public sealed class TestApp : WebApplicationFactory<Program>
{
    private const string TenantId = "00000000-0000-0000-0000-000000000001";
    private const string ClientId = "00000000-0000-0000-0000-000000000002";
    private const string Issuer = $"https://login.microsoftonline.com/{TenantId}/v2.0";

    private readonly RsaSecurityKey _key = new(RSA.Create(2048));
    private readonly string _database = Guid.NewGuid().ToString();

    public HttpClient ClientFor(string userId, params string[] roles) =>
        ClientWithToken(Token(_key, ClientId, userId, roles));

    public HttpClient ClientWithWrongKey() =>
        ClientWithToken(Token(new RsaSecurityKey(RSA.Create(2048)), ClientId, "mallory", []));

    public HttpClient ClientWithWrongAudience() =>
        ClientWithToken(Token(_key, "another-app", "mallory", []));

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder
        .UseEnvironment("Development")
        .UseSetting("AzureAd:TenantId", TenantId)
        .UseSetting("AzureAd:ClientId", ClientId)
        .UseSetting("ConnectionStrings:appdb", "Host=unused")
        .ConfigureServices(services =>
        {
            services.RemoveAllOptions();
            services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(_database));
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(
                    new OpenIdConnectConfiguration { Issuer = Issuer });
                options.TokenValidationParameters.IssuerSigningKey = _key;
                options.TokenValidationParameters.IssuerValidator = null;
                options.TokenValidationParameters.ValidIssuer = Issuer;
            });
        });

    private static string Token(SecurityKey key, string audience, string userId, string[] roles) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = audience,
            Expires = DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256),
            Subject = new ClaimsIdentity(
                roles.Select(role => new Claim("roles", role))
                    .Append(new Claim("oid", userId))
                    .Append(new Claim("tid", TenantId))
                    .Append(new Claim("ver", "2.0"))
                    .Append(new Claim("scp", "access_as_user"))),
        });

    private HttpClient ClientWithToken(string token)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}

internal static class TestServices
{
    public static void RemoveAllOptions(this IServiceCollection services)
    {
        var registered = services.Where(service =>
            service.ServiceType == typeof(DbContextOptions<AppDbContext>) ||
            service.ServiceType == typeof(IDbContextOptionsConfiguration<AppDbContext>)).ToList();
        registered.ForEach(service => services.Remove(service));
    }
}
