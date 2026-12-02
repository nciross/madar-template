var builder = DistributedApplication.CreateBuilder(args);

// Local development only. Azure reads its connection string from Key Vault.
var database = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("appdb");

var api = builder.AddProject<Projects.MadarApp_Api>("api")
    .WithEnvironment("ApplyMigrations", "true")
    .WithReference(database)
    .WaitFor(database)
    .WithHttpHealthCheck("/health");

builder.AddViteApp("web", "../web")
    .WithBun()
    .WithReference(api)
    .WaitFor(api);

await builder.Build().RunAsync();
