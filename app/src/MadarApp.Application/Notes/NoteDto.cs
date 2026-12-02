namespace MadarApp.Application.Notes;

public sealed record NoteDto(Guid Id, string Text, DateTimeOffset CreatedAt);
