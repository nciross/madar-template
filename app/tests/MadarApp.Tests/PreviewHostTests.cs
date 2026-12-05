using System.Net;
using System.Net.Http.Json;
using MadarApp.Application.Notes;
using MadarApp.Domain.Notes;
using MadarApp.Infrastructure.Persistence;
using MadarApp.PreviewHost;
using MadarApp.PreviewHost.SampleData;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MadarApp.Tests;

public sealed class PreviewHostTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    [InlineData(null)]
    public void The_preview_host_refuses_to_run_outside_the_preview(string? environment) =>
        Assert.Throws<InvalidOperationException>(() => PreviewStartup.RefuseOutsidePreview(environment));

    [Fact]
    public void The_api_never_references_the_preview_host() =>
        Assert.DoesNotContain(
            typeof(Program).Assembly.GetReferencedAssemblies(),
            assembly => assembly.Name == typeof(PreviewStartup).Assembly.GetName().Name);

    [Fact]
    public async Task Sample_data_follows_the_domain_rules_and_belongs_to_the_preview_person()
    {
        await using var db = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        Samples.Add(db, DateTimeOffset.UtcNow);
        await db.SaveChangesAsync(Cancellation);

        var notes = await db.Notes.ToListAsync(Cancellation);
        Assert.NotEmpty(notes);
        Assert.All(notes, note => Assert.Equal(PreviewSignIn.PersonId, note.OwnerId));
        Assert.All(notes, note => Assert.InRange(note.Text.Length, 1, Note.MaxTextLength));
    }

    [Fact]
    public async Task Without_a_token_the_api_answers_as_the_preview_person()
    {
        await using var preview = new PreviewApp();
        var client = preview.CreateClient();

        using var created = await client.PostAsJsonAsync("/api/notes", new { text = "From the preview" }, Cancellation);
        var notes = await client.GetFromJsonAsync<List<NoteDto>>("/api/notes", Cancellation);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal("From the preview", Assert.Single(notes!).Text);
    }

    /// <summary>The real API, started the way the preview runner starts it.</summary>
    private sealed class PreviewApp : WebApplicationFactory<Program>
    {
        private readonly string _database = Guid.NewGuid().ToString();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder
                .UseEnvironment("Development")
                .UseSetting("ConnectionStrings:appdb", "Host=unused")
                .ConfigureServices(services =>
                {
                    services.RemoveAllOptions();
                    services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(_database));
                });
            new PreviewStartup().Configure(builder);
        }
    }
}
