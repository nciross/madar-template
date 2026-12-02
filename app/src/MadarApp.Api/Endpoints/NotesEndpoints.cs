using MadarApp.Application.Notes;
using Mediator;

namespace MadarApp.Api.Endpoints;

internal static class NotesEndpoints
{
    public static void MapNotes(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/notes");

        group.MapGet("/", async (ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new ListNotesQuery(), cancellationToken)));

        group.MapPost("/", async (CreateNoteCommand command, ISender sender, CancellationToken cancellationToken) =>
        {
            var note = await sender.Send(command, cancellationToken);
            return TypedResults.Created($"/api/notes/{note.Id}", note);
        });
    }
}
