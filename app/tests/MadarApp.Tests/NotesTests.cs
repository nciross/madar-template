using FluentValidation;
using MadarApp.Application;
using MadarApp.Application.Common;
using MadarApp.Application.Notes;
using MadarApp.Domain.Notes;
using MadarApp.Infrastructure.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MadarApp.Tests;

public class NotesTests
{
    private readonly string _database = Guid.NewGuid().ToString();

    [Fact]
    public async Task A_user_sees_only_their_own_notes()
    {
        await SendAs("alice", new CreateNoteCommand("Alice's note"));
        await SendAs("bob", new CreateNoteCommand("Bob's note"));

        var notes = await SendAs("alice", new ListNotesQuery());

        Assert.Equal("Alice's note", Assert.Single(notes).Text);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Empty_text_is_rejected(string text) =>
        await Assert.ThrowsAsync<ValidationException>(() => SendAs("alice", new CreateNoteCommand(text)));

    [Fact]
    public async Task Text_over_the_limit_is_rejected() =>
        await Assert.ThrowsAsync<ValidationException>(() =>
            SendAs("alice", new CreateNoteCommand(new string('x', Note.MaxTextLength + 1))));

    private async Task<NoteDto> SendAs(string userId, CreateNoteCommand command) =>
        await Sender(userId).Send(command, TestContext.Current.CancellationToken);

    private async Task<IReadOnlyList<NoteDto>> SendAs(string userId, ListNotesQuery query) =>
        await Sender(userId).Send(query, TestContext.Current.CancellationToken);

    private ISender Sender(string userId) =>
        new ServiceCollection()
            .AddApplication()
            .AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(_database))
            .AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>())
            .AddSingleton<ICurrentUser>(new TestUser(userId))
            .BuildServiceProvider()
            .CreateScope()
            .ServiceProvider
            .GetRequiredService<ISender>();

    private sealed record TestUser(string Id) : ICurrentUser;
}
