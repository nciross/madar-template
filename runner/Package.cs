using System.IO.Compression;

namespace Madar.Runner;

/// <summary>An app's server package: the published PreviewHost and API, as built by the app's own pipeline.</summary>
internal static class Package
{
    public const long MaxBytes = 100L * 1024 * 1024;
    private const long MaxUnpackedBytes = 400L * 1024 * 1024;
    private const int MaxEntries = 5_000;

    /// <summary>Unpacks into an empty folder and returns the PreviewHost assembly, or an error in plain words.</summary>
    public static (string? Entry, string? Error) Unpack(Stream zip, string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }

        Directory.CreateDirectory(folder);
        using var archive = new ZipArchive(zip, ZipArchiveMode.Read);
        if (archive.Entries.Count > MaxEntries || archive.Entries.Sum(entry => entry.Length) > MaxUnpackedBytes)
        {
            return (null, "The server package is too large once unpacked.");
        }

        // Refuses any entry that would land outside the folder.
        archive.ExtractToDirectory(folder);
        var entries = Directory.GetFiles(folder, "*.PreviewHost.dll", SearchOption.TopDirectoryOnly);
        return entries.Length == 1 && File.Exists(Path.ChangeExtension(entries[0], ".runtimeconfig.json"))
            ? (entries[0], null)
            : (null, "The server package has no preview host. Generate the app from template 0.6.0 or later.");
    }
}
