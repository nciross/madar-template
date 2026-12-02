using System.Net;
using System.Net.Http.Json;
using MadarApp.Application.Notes;
using Xunit;

namespace MadarApp.Tests;

public sealed class NotesApiTests : IDisposable
{
    private readonly TestApp _app = new();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_signed_in_user_creates_and_lists_their_notes()
    {
        var alice = _app.ClientFor("alice");

        using var created = await alice.PostAsJsonAsync("/api/notes", new { text = "Hello" }, Cancellation);
        var mine = await alice.GetFromJsonAsync<List<NoteDto>>("/api/notes", Cancellation);
        var others = await _app.ClientFor("bob").GetFromJsonAsync<List<NoteDto>>("/api/notes", Cancellation);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal("Hello", Assert.Single(mine!).Text);
        Assert.Empty(others!);
    }

    [Fact]
    public async Task Invalid_input_is_a_bad_request()
    {
        using var response = await _app.ClientFor("alice").PostAsJsonAsync("/api/notes", new { text = "" }, Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    public void Dispose() => _app.Dispose();
}
