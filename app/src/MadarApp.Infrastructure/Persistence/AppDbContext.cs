using MadarApp.Application.Common;
using MadarApp.Domain.Notes;
using Microsoft.EntityFrameworkCore;

namespace MadarApp.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    /// <summary>The only schema this application may use in the shared database.</summary>
    public const string Schema = "madar_app_schema";

    public DbSet<Note> Notes => Set<Note>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
