using System.Diagnostics;

namespace Madar.Runner;

internal sealed record Health(string State, string? Error = null);

/// <summary>The generated app: one at a time, replaced by each new package, started on a fresh database.</summary>
internal sealed partial class AppProcess(Database database, IHttpClientFactory clients, ILogger<AppProcess> logger) : IDisposable
{
    private const string Folder = "/tmp/madar-runner/app";
    private const string Origin = "http://127.0.0.1:5001";
    private static readonly TimeSpan StartLimit = TimeSpan.FromSeconds(120);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private CancellationTokenSource _starting = new();
    private Launched? _app;

    public Health Health { get; private set; } = new("Empty");

    /// <summary>Stops the running app, unpacks the new package and starts it in the background.</summary>
    public async Task<string?> ReplaceAsync(Stream body, CancellationToken cancellation)
    {
        var zip = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            await using (var file = File.Create(zip))
            {
                await body.CopyToAsync(file, cancellation);
            }

            await _gate.WaitAsync(cancellation);
            try
            {
                await _starting.CancelAsync();
                _starting.Dispose();
                _starting = new CancellationTokenSource();
                Stop();
                await using var package = File.OpenRead(zip);
                var (entry, error) = Package.Unpack(package, Folder);
                if (entry is null)
                {
                    Health = new("Failed", error);
                    return error;
                }

                Health = new("Starting");
                var starting = _starting.Token;
                _ = Task.Run(() => StartAsync(entry, starting), CancellationToken.None);
                return null;
            }
            finally
            {
                _gate.Release();
            }
        }
        catch (InvalidDataException)
        {
            Health = new("Failed", "The server package is not a zip file.");
            return Health.Error;
        }
        finally
        {
            File.Delete(zip);
        }
    }

    public async Task RelayAsync(HttpContext context, string path)
    {
        if (Health.State != "Ready")
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsync(Health.Error ?? "The app is starting.", context.RequestAborted);
            return;
        }

        using var request = new HttpRequestMessage(new HttpMethod(context.Request.Method), Origin + path + context.Request.QueryString);
        if (context.Request.ContentLength > 0 || context.Request.Headers.TransferEncoding.Count > 0)
        {
            request.Content = new StreamContent(context.Request.Body);
            if (context.Request.ContentType is { } type)
            {
                request.Content.Headers.TryAddWithoutValidation("Content-Type", type);
            }
        }

        if (context.Request.Headers.Accept.Count > 0)
        {
            request.Headers.TryAddWithoutValidation("Accept", context.Request.Headers.Accept.ToString());
        }

        using var response = await clients.CreateClient(nameof(AppProcess))
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, context.RequestAborted);
        context.Response.StatusCode = (int)response.StatusCode;
        if (response.Content.Headers.ContentType is { } contentType)
        {
            context.Response.ContentType = contentType.ToString();
        }

        await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
    }

    private async Task StartAsync(string entry, CancellationToken cancellation)
    {
        try
        {
            await database.RecreateAsync(cancellation);
            using (var prepare = Launch(entry, "prepare"))
            {
                await prepare.Process.WaitForExitAsync(cancellation).WaitAsync(StartLimit, cancellation);
                if (prepare.Process.ExitCode != 0)
                {
                    Health = new("Failed", prepare.Explain("The sample data could not be prepared"));
                    return;
                }
            }

            var app = Launch(entry);
            _app = app;
            var client = clients.CreateClient(nameof(AppProcess));
            var deadline = DateTimeOffset.UtcNow + StartLimit;
            while (DateTimeOffset.UtcNow < deadline)
            {
                cancellation.ThrowIfCancellationRequested();
                if (app.Process.HasExited)
                {
                    Health = new("Failed", app.Explain("The app stopped while starting"));
                    return;
                }

                try
                {
                    using var alive = await client.GetAsync(Origin + "/alive", cancellation);
                    if (alive.IsSuccessStatusCode)
                    {
                        Health = new("Ready");
                        return;
                    }
                }
                catch (HttpRequestException)
                {
                    // Not listening yet.
                }

                await Task.Delay(500, cancellation);
            }

            Health = new("Failed", "The app did not start within two minutes.");
        }
        catch (OperationCanceledException)
        {
            // A newer package replaced this one.
        }
        catch (TimeoutException)
        {
            Health = new("Failed", "Preparing the sample data took more than two minutes.");
        }
        catch (InvalidOperationException error)
        {
            NotStarted(logger, error);
            Health = new("Failed", "The preview database could not be prepared.");
        }
    }

    private Launched Launch(string entry, params string[] arguments)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = Folder,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        };
        start.ArgumentList.Add(entry);
        arguments.ToList().ForEach(start.ArgumentList.Add);
        // Only what the app needs: nothing of the runner's own environment.
        start.Environment.Clear();
        start.Environment["PATH"] = "/usr/local/bin:/usr/bin:/bin";
        start.Environment["HOME"] = "/tmp/madar-runner/home";
        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        start.Environment["ASPNETCORE_URLS"] = Origin;
        start.Environment["ConnectionStrings__appdb"] = database.ConnectionString;
        start.Environment["AzureAd__TenantId"] = "00000000-0000-0000-0000-000000000000";
        start.Environment["AzureAd__ClientId"] = "00000000-0000-0000-0000-000000000000";
        start.Environment["Logging__LogLevel__Default"] = "Warning";
        return new Launched(Process.Start(start)!);
    }

    private void Stop()
    {
        if (_app is { Process.HasExited: false } app)
        {
            app.Process.Kill(entireProcessTree: true);
            app.Process.WaitForExit(10_000);
        }

        _app?.Dispose();
        _app = null;
        Health = new("Empty");
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The preview could not start")]
    private static partial void NotStarted(ILogger logger, Exception error);

    public void Dispose()
    {
        Stop();
        _starting.Dispose();
        _gate.Dispose();
    }
}

/// <summary>A started process and the last lines it wrote to its error output, to explain a failure.</summary>
internal sealed class Launched : IDisposable
{
    private readonly Queue<string> _errors = new();

    public Launched(Process process)
    {
        Process = process;
        process.OutputDataReceived += (_, _) => { };
        process.ErrorDataReceived += (_, line) =>
        {
            if (line.Data is not { Length: > 0 } text)
            {
                return;
            }

            lock (_errors)
            {
                _errors.Enqueue(text);
                while (_errors.Count > 5)
                {
                    _errors.Dequeue();
                }
            }
        };
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
    }

    public Process Process { get; }

    public string Explain(string what)
    {
        if (Process.ExitCode == 137)
        {
            return $"{what}: it used too much memory.";
        }

        string errors;
        lock (_errors)
        {
            errors = string.Join(" ", _errors);
        }

        var text = string.IsNullOrWhiteSpace(errors) ? $"{what} (exit code {Process.ExitCode})." : $"{what}: {errors}";
        return text.Length <= 500 ? text : text[..497] + "...";
    }

    public void Dispose() => Process.Dispose();
}
