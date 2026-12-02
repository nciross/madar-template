using MadarApp.Domain.Notes;
using Microsoft.EntityFrameworkCore;

namespace MadarApp.Application.Common;

public interface IAppDbContext
{
    DbSet<Note> Notes { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
