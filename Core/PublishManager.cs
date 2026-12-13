using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace GTASAE_Studio.Core;

public sealed record ManifestFile(string Path, long Size, string Sha256);
public sealed record UpdateManifest(string Version, string Notes, DateTimeOffset CreatedUtc, IReadOnlyList<ManifestFile> Files);

public static class PublishManager
{
    public static UpdateManifest CreatePackage(string projectRoot, string zipPath, string version, string notes)
    {
        if (Directory.Exists(zipPath)) throw new IOException("The output path is a directory.");
        string fullZip = Path.GetFullPath(zipPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullZip)!);
        if (File.Exists(fullZip)) File.Delete(fullZip);

        var files = new List<ManifestFile>();
        using (var archive = ZipFile.Open(fullZip, ZipArchiveMode.Create))
        {
            foreach (var file in Directory.GetFiles(projectRoot, "*", SearchOption.AllDirectories))
            {
                if (string.Equals(Path.GetFullPath(file), fullZip, StringComparison.OrdinalIgnoreCase)) continue;
                var relative = Path.GetRelativePath(projectRoot, file).Replace('\\', '/');
                var entry = archive.CreateEntry(relative, CompressionLevel.Optimal);
                using var input = File.OpenRead(file);
                using var output = entry.Open();
                input.CopyTo(output);
                var info = new FileInfo(file);
                files.Add(new ManifestFile(relative, info.Length, Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))).ToLowerInvariant()));
            }
        }

        var manifest = new UpdateManifest(version, notes, DateTimeOffset.UtcNow, files);
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(fullZip)!, "manifest.json"),
            JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
        return manifest;
    }
}
