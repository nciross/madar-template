using System.Reflection;
using System.Runtime.ExceptionServices;
using MadarApp.Infrastructure;
using MadarApp.Infrastructure.Persistence;
using MadarApp.PreviewHost;
using MadarApp.PreviewHost.SampleData;
using Microsoft.EntityFrameworkCore;

[assembly: HostingStartup(typeof(PreviewStartup))]

namespace MadarApp.PreviewHost;

/// <summary>
/// "prepare" migrates the fresh preview database and adds the sample data; with no argument, the API runs with the
/// preview sign-in. Madar's session runner calls both, in that order, inside its sandbox.
/// </summary>
public static class PreviewEntry
{
    public static async Task<int> Main(string[] args)
    {
        PreviewStartup.RefuseOutsidePreview(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"));

        if (args is ["prepare"])
        {
            await PrepareAsync();
            return 0;
        }

        Environment.SetEnvironmentVariable(
            "ASPNETCORE_HOSTINGSTARTUPASSEMBLIES", typeof(PreviewEntry).Assembly.GetName().Name);
        try
        {
            // The API's own entry point, exactly as in production, so the preview runs the same code.
            var run = typeof(Program).Assembly.EntryPoint!.Invoke(null, [args]);
            if (run is Task task)
            {
                await task;
            }
        }
        catch (TargetInvocationException error) when (error.InnerException is not null)
        {
            ExceptionDispatchInfo.Throw(error.InnerException);
        }

        return 0;
    }

    private static async Task PrepareAsync()
    {
        var configuration = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        var services = new ServiceCollection()
            .AddInfrastructure(configuration, allowDatabasePassword: true)
            .BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        Samples.Add(db, DateTimeOffset.UtcNow);
        await db.SaveChangesAsync();
    }
}
