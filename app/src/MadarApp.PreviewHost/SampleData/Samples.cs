using MadarApp.Domain.Notes;
using MadarApp.Infrastructure.Persistence;

namespace MadarApp.PreviewHost.SampleData;

/// <summary>
/// Made-up data for Madar's preview, added to an empty database each time a preview starts. Never real data, and
/// never used outside the preview. Keep it in step with the domain: a few believable rows per feature, owned by
/// <see cref="PreviewSignIn.PersonId"/>, created through the entities' own factories so every rule still holds.
/// </summary>
public static class Samples
{
    public static void Add(AppDbContext db, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(db);
        db.Notes.AddRange(
            Note.Create(PreviewSignIn.PersonId, "Sample note: this preview runs with made-up data.", now.AddMinutes(-30)),
            Note.Create(PreviewSignIn.PersonId, "Sample note: changes here disappear when the preview restarts.", now));
    }
}
