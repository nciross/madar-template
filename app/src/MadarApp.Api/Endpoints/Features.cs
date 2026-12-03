namespace MadarApp.Api.Endpoints;

internal static class Features
{
    /// <summary>Registers the endpoints of every feature. Add a line for each new one.</summary>
    public static void MapFeatures(this IEndpointRouteBuilder routes)
    {
        routes.MapNotes();
    }
}
