using System.Diagnostics;
using System.Security.Cryptography;

namespace Madar.Runner;

/// <summary>
/// The sandbox's own PostgreSQL, on the loopback only. Its password is made up at start and never leaves the sandbox.
/// </summary>
internal sealed class Database
{
    private const string Data = "/tmp/madar-runner/pg";
    private readonly string _password = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
    private readonly string _bin = Directory.GetDirectories("/usr/lib/postgresql").Select(version => Path.Combine(version, "bin"))
        .OrderDescending(StringComparer.Ordinal).FirstOrDefault() ?? "/usr/bin";

    public string ConnectionString =>
        $"Host=127.0.0.1;Port=5432;Database=preview;Username=postgres;Password={_password}";

    public async Task StartAsync(CancellationToken cancellation)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Data)!);
        var passwordFile = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        await File.WriteAllTextAsync(passwordFile, _password, cancellation);
        try
        {
            await RunAsync("initdb", ["-D", Data, "-U", "postgres", "--auth=scram-sha-256", "--pwfile", passwordFile], cancellation);
        }
        finally
        {
            File.Delete(passwordFile);
        }

        await RunAsync("pg_ctl", ["-D", Data, "-w", "-l", "/tmp/madar-runner/pg.log", "-o", "-c listen_addresses=127.0.0.1 -k /tmp", "start"], cancellation);
    }

    /// <summary>Each package starts on an empty database: nothing from the previous version survives.</summary>
    public async Task RecreateAsync(CancellationToken cancellation)
    {
        await RunAsync("dropdb", ["-h", "127.0.0.1", "-U", "postgres", "--if-exists", "--force", "preview"], cancellation);
        await RunAsync("createdb", ["-h", "127.0.0.1", "-U", "postgres", "preview"], cancellation);
    }

    private async Task RunAsync(string tool, string[] arguments, CancellationToken cancellation)
    {
        var start = new ProcessStartInfo(Path.Combine(_bin, tool)) { RedirectStandardError = true, RedirectStandardOutput = true };
        arguments.ToList().ForEach(start.ArgumentList.Add);
        start.Environment["PGPASSWORD"] = _password;
        using var process = Process.Start(start)!;
        var error = process.StandardError.ReadToEndAsync(cancellation);
        await process.StandardOutput.ReadToEndAsync(cancellation);
        await process.WaitForExitAsync(cancellation);
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"{tool} failed: {(await error).Trim()}");
        }
    }
}
