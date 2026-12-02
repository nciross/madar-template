namespace MadarApp.Api.Endpoints;

internal static class ClientConfigEndpoint
{
    /// <summary>Public identifiers the browser needs to start sign-in. Never add a secret here.</summary>
    public static void MapClientConfig(this IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/config", (IConfiguration configuration) => TypedResults.Ok(new
        {
            TenantId = configuration["AzureAd:TenantId"],
            ClientId = configuration["AzureAd:ClientId"],
            Scope = configuration["AzureAd:Scope"],
        })).AllowAnonymous();
}
