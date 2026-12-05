using Madar.Runner;

// Madar's preview session runner. Madar reaches it only through the session pool's management endpoint; the
// generated app it starts runs inside the same sandbox, with its own PostgreSQL and no way out (egress disabled).
var builder = WebApplication.CreateSlimBuilder(args);
builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = Package.MaxBytes);
builder.Services.AddSingleton<Database>();
builder.Services.AddSingleton<AppProcess>();
builder.Services.AddHttpClient(nameof(AppProcess), client => client.Timeout = TimeSpan.FromSeconds(30))
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false });

var app = builder.Build();

app.MapPut("/package", async (HttpRequest request, AppProcess process, CancellationToken cancellation) =>
{
    var error = await process.ReplaceAsync(request.Body, cancellation);
    return error is null ? Results.Accepted("/health") : Results.Text(error, statusCode: StatusCodes.Status400BadRequest);
});

app.MapGet("/health", (AppProcess process) => Results.Json(process.Health));

app.Map("/app/{**path}", (HttpContext context, string? path, AppProcess process) =>
    process.RelayAsync(context, "/" + path));

await app.Services.GetRequiredService<Database>().StartAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();
