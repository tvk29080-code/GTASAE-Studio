using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;

namespace GTASAE_Studio.Core;

public sealed class ImportedAsset
{
    public required string Id { get; init; }
    public required string DisplayName { get; init; }
    public required string RelativePath { get; init; }
    public required string Kind { get; init; }
}

public sealed class AssetManager
{
    public string ProjectRoot { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "GTASAE_Studio");

    public ObservableCollection<ImportedAsset> Items { get; } = new();

    public AssetManager()
    {
        Directory.CreateDirectory(ProjectRoot);
        foreach (string folder in new[] { "Audio", "Textures", "Models", "Other" })
            Directory.CreateDirectory(Path.Combine(ProjectRoot, folder));

        LoadExisting();
    }

    public ImportedAsset Import(string sourcePath)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
            throw new ArgumentException("A source file path is required.", nameof(sourcePath));
        if (!File.Exists(sourcePath))
            throw new FileNotFoundException("Source asset not found.", sourcePath);

        string extension = Path.GetExtension(sourcePath).ToLowerInvariant();

        (string Kind, string Prefix, string Folder) classification = extension switch
        {
            ".mp3" or ".wav" => ("Sound", "SND", "Audio"),
            ".png" or ".jpg" or ".jpeg" => ("Image", "IMG", "Textures"),
            ".dff" or ".txd" or ".col" => ("Model", "MDL", "Models"),
            _ => ("File", "AST", "Other")
        };

        int nextNumber = GetNextIdNumber(classification.Prefix);
        string id = $"{classification.Prefix}_{nextNumber}";
        string destinationFolder = Path.Combine(ProjectRoot, classification.Folder);
        Directory.CreateDirectory(destinationFolder);

        string fileName = $"{id}_{Path.GetFileName(sourcePath)}";
        string destination = Path.Combine(destinationFolder, fileName);
        File.Copy(sourcePath, destination, overwrite: false);

        var asset = new ImportedAsset
        {
            Id = id,
            DisplayName = Path.GetFileName(sourcePath),
            RelativePath = Path.GetRelativePath(ProjectRoot, destination),
            Kind = classification.Kind
        };

        Items.Add(asset);
        return asset;
    }

    private int GetNextIdNumber(string prefix)
    {
        int maximum = Items
            .Where(item => item.Id.StartsWith(prefix + "_", StringComparison.OrdinalIgnoreCase))
            .Select(item =>
            {
                string suffix = item.Id[(prefix.Length + 1)..];
                return int.TryParse(suffix, out int value) ? value : 0;
            })
            .DefaultIfEmpty(prefix switch { "SND" => 1000, "IMG" => 2000, "MDL" => 19000, _ => 0 })
            .Max();

        return maximum + 1;
    }

    private void LoadExisting()
    {
        foreach (string folder in Directory.GetDirectories(ProjectRoot))
        {
            foreach (string file in Directory.GetFiles(folder))
            {
                string fileName = Path.GetFileName(file);
                int separator = fileName.IndexOf('_');
                string id = separator > 0 ? fileName[..separator] : "AST_0000";

                Items.Add(new ImportedAsset
                {
                    Id = id,
                    DisplayName = fileName,
                    RelativePath = Path.GetRelativePath(ProjectRoot, file),
                    Kind = Path.GetFileName(folder)
                });
            }
        }
    }
}
