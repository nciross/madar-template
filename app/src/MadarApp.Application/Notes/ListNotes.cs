using MadarApp.Application.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace MadarApp.Application.Notes;

public sealed record ListNotesQuery : IQuery<IReadOnlyList<NoteDto>>;

public sealed class ListNotesHandler(IAppDbContext db, ICurrentUser user)
    : IQueryHandler<ListNotesQuery, IReadOnlyList<NoteDto>>
{
    private const int PageSize = 100;

    public async ValueTask<IReadOnlyList<NoteDto>> Handle(ListNotesQuery query, CancellationToken cancellationToken) =>
        await db.Notes
            .AsNoTracking()
            .Where(note => note.OwnerId == user.Id)
            .OrderByDescending(note => note.CreatedAt)
            .Take(PageSize)
            .Select(note => new NoteDto(note.Id, note.Text, note.CreatedAt))
            .ToListAsync(cancellationToken);
}
