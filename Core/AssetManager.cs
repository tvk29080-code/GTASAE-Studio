using System.Collections.ObjectModel;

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
        foreach (var folder in new[] { "Audio", "Textures", "Models", "Other" })
            Directory.CreateDirectory(Path.Combine(ProjectRoot, folder));
        LoadExisting();
    }

    public ImportedAsset Import(string sourcePath)
    {
        if (!File.Exists(sourcePath)) throw new FileNotFoundException("Source asset not found.", sourcePath);
        var ext = Path.GetExtension(sourcePath).ToLowerInvariant();
        var (kind, prefix, folder) = ext switch
        {
            ".mp3" or ".wav" => ("Sound", "SND", "Audio"),
            ".png" or ".jpg" or ".jpeg" => ("Image", "IMG", "Textures"),
            ".dff" or ".txd" or ".col" => ("Model", "MDL", "Models"),
            _ => ("File", "AST", "Other")
        };
        int next = Items.Count(x => x.Id.StartsWith(prefix + "_", StringComparison.OrdinalIgnoreCase)) + 1001;
        string id = $"{prefix}_{next}";
        string fileName = $"{id}_{Path.GetFileName(sourcePath)}";
        string destination = Path.Combine(ProjectRoot, folder, fileName);
        File.Copy(sourcePath, destination, true);
        var item = new ImportedAsset { Id = id, DisplayName = Path.GetFileName(sourcePath), RelativePath = Path.GetRelativePath(ProjectRoot, destination), Kind = kind };
        Items.Add(item);
        return item;
    }

    private void LoadExisting()
    {
        foreach (var folder in Directory.GetDirectories(ProjectRoot))
        foreach (var file in Directory.GetFiles(folder))
        {
            var name = Path.GetFileName(file);
            var id = name.Contains('_') ? name[..name.IndexOf('_')] : "AST_0000";
            Items.Add(new ImportedAsset { Id = id, DisplayName = name, RelativePath = Path.GetRelativePath(ProjectRoot, file), Kind = Path.GetFileName(folder) });
        }
    }
}
