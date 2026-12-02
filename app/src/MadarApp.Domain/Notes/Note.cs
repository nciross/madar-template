namespace MadarApp.Domain.Notes;

public sealed class Note
{
    public const int MaxTextLength = 500;

    private Note(Guid id, string ownerId, string text, DateTimeOffset createdAt)
    {
        Id = id;
        OwnerId = ownerId;
        Text = text;
        CreatedAt = createdAt;
    }

    public Guid Id { get; }

    public string OwnerId { get; }

    public string Text { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    public static Note Create(string ownerId, string text, DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(text.Length, MaxTextLength);

        return new Note(Guid.CreateVersion7(createdAt), ownerId, text, createdAt);
    }
}
