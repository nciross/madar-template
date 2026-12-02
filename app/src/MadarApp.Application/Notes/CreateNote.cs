using FluentValidation;
using MadarApp.Application.Common;
using MadarApp.Domain.Notes;
using Mediator;

namespace MadarApp.Application.Notes;

public sealed record CreateNoteCommand(string Text) : ICommand<NoteDto>;

public sealed class CreateNoteValidator : AbstractValidator<CreateNoteCommand>
{
    public CreateNoteValidator() =>
        RuleFor(command => command.Text).NotEmpty().MaximumLength(Note.MaxTextLength);
}

public sealed class CreateNoteHandler(IAppDbContext db, ICurrentUser user, TimeProvider clock)
    : ICommandHandler<CreateNoteCommand, NoteDto>
{
    public async ValueTask<NoteDto> Handle(CreateNoteCommand command, CancellationToken cancellationToken)
    {
        var note = Note.Create(user.Id, command.Text, clock.GetUtcNow());
        db.Notes.Add(note);
        await db.SaveChangesAsync(cancellationToken);
        return new NoteDto(note.Id, note.Text, note.CreatedAt);
    }
}
