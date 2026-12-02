using Azure.Identity;

namespace MadarApp.Api.Security;

internal static class KeyVaultConfiguration
{
    /// <summary>
    /// Key Vault is the only source of secrets outside Development, and the application refuses to start without it.
    /// It is added last, so a vault secret overrides the same key from any other source.
    /// </summary>
    public static void AddKeyVaultSecrets(this WebApplicationBuilder builder)
    {
        var uri = builder.Configuration["KeyVault:Uri"];
        if (!string.IsNullOrWhiteSpace(uri))
        {
            builder.Configuration.AddAzureKeyVault(new Uri(uri), new DefaultAzureCredential());
        }
        else if (!builder.Environment.IsDevelopment())
        {
            throw new InvalidOperationException("KeyVault:Uri is required outside Development.");
        }
    }
}
