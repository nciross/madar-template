using MadarApp.Domain.Notes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MadarApp.Infrastructure.Persistence;

internal sealed class NoteConfiguration : IEntityTypeConfiguration<Note>
{
    public void Configure(EntityTypeBuilder<Note> builder)
    {
        builder.ToTable("notes");
        builder.HasKey(note => note.Id);
        builder.Property(note => note.Id).ValueGeneratedNever();
        builder.Property(note => note.OwnerId).HasMaxLength(64);
        builder.Property(note => note.Text).HasMaxLength(Note.MaxTextLength);
        builder.Property(note => note.CreatedAt);
        builder.HasIndex(note => new { note.OwnerId, note.CreatedAt });
    }
}
