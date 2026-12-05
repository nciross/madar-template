using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace MadarApp.PreviewHost;

/// <summary>
/// Replaces Microsoft Entra sign-in with one labelled preview person. Everything else in the API is unchanged:
/// the preview runs in Madar's sandbox, with its own database holding sample data only.
/// </summary>
public sealed class PreviewStartup : IHostingStartup
{
    public void Configure(IWebHostBuilder builder) => builder.ConfigureServices((context, services) =>
    {
        RefuseOutsidePreview(context.HostingEnvironment.EnvironmentName);
        services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, PreviewSignIn>(PreviewSignIn.SchemeName, null);
        // Post-configuration runs after the API's own AddAuthentication, whatever the order of registration.
        services.PostConfigure<AuthenticationOptions>(options =>
        {
            options.DefaultScheme = PreviewSignIn.SchemeName;
            options.DefaultAuthenticateScheme = PreviewSignIn.SchemeName;
            options.DefaultChallengeScheme = PreviewSignIn.SchemeName;
            options.DefaultForbidScheme = PreviewSignIn.SchemeName;
        });
    });

    /// <summary>The runner starts the preview as Development, the only environment without Key Vault.</summary>
    public static void RefuseOutsidePreview(string? environment)
    {
        if (!string.Equals(environment, Environments.Development, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The preview host runs only in Madar's preview sandbox (Development).");
        }
    }
}

public sealed class PreviewSignIn(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Preview";

    /// <summary>Owner of the sample data. Not a real person: no Entra object id has this form.</summary>
    public const string PersonId = "preview-person";

    public const string PersonName = "Preview person (sample data)";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var identity = new ClaimsIdentity(
            [
                new Claim("oid", PersonId),
                new Claim("http://schemas.microsoft.com/identity/claims/objectidentifier", PersonId),
                new Claim("name", PersonName),
            ],
            SchemeName);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}
